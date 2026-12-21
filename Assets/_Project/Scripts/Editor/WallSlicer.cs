using System.Globalization;
using Radial.Obstacles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Editor
{
    // Slices a box wall into an X×Y grid of equal chips that keep the full wall thickness.
    // Equal chips share one mesh asset; the intact wall is one box mesh with the same outline, so the
    // switch from whole mesh to pieces is invisible.
    public static class WallSlicer
    {
        private const string MeshFolder = "Assets/_Project/Art/Meshes";
        private const string DefaultMaterialPath = "Assets/_Project/Art/Materials/Fragment.mat";
        private const string WholeChildName = "Whole";

        public readonly struct Layout
        {
            public readonly int Columns;
            public readonly int Rows;
            public readonly Vector2 CellSize;

            public Layout(int columns, int rows, Vector2 cellSize)
            {
                Columns = columns;
                Rows = rows;
                CellSize = cellSize;
            }
        }

        // Cells are stretched slightly so the grid fills the wall exactly with identical pieces.
        public static Layout ComputeLayout(Vector2 size, float targetCellSize)
        {
            int columns = Mathf.Max(1, Mathf.RoundToInt(size.x / targetCellSize));
            int rows = Mathf.Max(1, Mathf.RoundToInt(size.y / targetCellSize));
            return new Layout(columns, rows, new Vector2(size.x / columns, size.y / rows));
        }

        public static Vector2[] CellCenters(Vector2 size, Layout layout)
        {
            var centers = new Vector2[layout.Columns * layout.Rows];
            Vector2 origin = -0.5f * size + 0.5f * layout.CellSize;
            for (int y = 0; y < layout.Rows; y++)
            for (int x = 0; x < layout.Columns; x++)
                centers[y * layout.Columns + x] = origin + Vector2.Scale(new Vector2(x, y), layout.CellSize);
            return centers;
        }

        // Grid cells whose centre lies inside the shape, as (column, row) flags.
        public static bool[] ShapeCells(Vector2 size, Layout layout, ObstacleShape shape)
        {
            Vector2[] centers = CellCenters(size, layout);
            var kept = new bool[centers.Length];
            for (int i = 0; i < centers.Length; i++)
                kept[i] = ShapeMask.Contains(shape, centers[i], 0.5f * size);
            return kept;
        }

        public static void Slice(FragmentedObstacle obstacle)
        {
            Vector3 size = obstacle.Size;
            Layout layout = ComputeLayout(size, obstacle.TargetCellSize);
            Vector3 chipSize = new(layout.CellSize.x, layout.CellSize.y, size.z);
            bool[] kept = ShapeCells(size, layout, obstacle.Shape);
            Vector2[] centers = CellCenters(size, layout);
            var positions = new System.Collections.Generic.List<Vector2>(centers.Length);
            for (int i = 0; i < centers.Length; i++)
                if (kept[i])
                    positions.Add(centers[i]);

            Mesh chip = LoadOrCreateBox("Chip", chipSize);
            Mesh whole = positions.Count == centers.Length
                ? LoadOrCreateBox("Whole", size)
                : LoadOrCreateCells(obstacle.Shape, size, layout, kept);
            MeshRenderer wholeRenderer = EnsureWholeRenderer(obstacle.transform, whole);

            Undo.RecordObject(obstacle, "Slice Wall");
            obstacle.ApplyBake(wholeRenderer, chip, 0.5f * Mathf.Max(chipSize.x, chipSize.y), positions.ToArray());
            EditorUtility.SetDirty(obstacle);
            Debug.Log($"[WallSlicer] {obstacle.name}: {obstacle.Shape}, {positions.Count} chips of {chipSize}.", obstacle);
        }

        // Union of the kept cells as one mesh with only outer side faces, so the intact shape is seamless.
        public static Mesh CreateCellsMesh(Vector2 size, Layout layout, bool[] kept, float depth, string name)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            Vector2 origin = -0.5f * size;
            float zf = -0.5f * depth;
            float zb = 0.5f * depth;

            bool Has(int cx, int cy) => cx >= 0 && cy >= 0 && cx < layout.Columns && cy < layout.Rows && kept[cy * layout.Columns + cx];

            // Corners listed clockwise as seen from outside along the normal (Unity front faces).
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                for (int k = 0; k < 4; k++)
                    normals.Add(n);
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            for (int cy = 0; cy < layout.Rows; cy++)
            for (int cx = 0; cx < layout.Columns; cx++)
            {
                if (!Has(cx, cy))
                    continue;
                float x0 = origin.x + cx * layout.CellSize.x, x1 = x0 + layout.CellSize.x;
                float y0 = origin.y + cy * layout.CellSize.y, y1 = y0 + layout.CellSize.y;
                Quad(new(x0, y0, zf), new(x0, y1, zf), new(x1, y1, zf), new(x1, y0, zf), Vector3.back);
                Quad(new(x1, y0, zb), new(x1, y1, zb), new(x0, y1, zb), new(x0, y0, zb), Vector3.forward);
                if (!Has(cx - 1, cy))
                    Quad(new(x0, y0, zb), new(x0, y1, zb), new(x0, y1, zf), new(x0, y0, zf), Vector3.left);
                if (!Has(cx + 1, cy))
                    Quad(new(x1, y0, zf), new(x1, y1, zf), new(x1, y1, zb), new(x1, y0, zb), Vector3.right);
                if (!Has(cx, cy - 1))
                    Quad(new(x0, y0, zb), new(x0, y0, zf), new(x1, y0, zf), new(x1, y0, zb), Vector3.down);
                if (!Has(cx, cy + 1))
                    Quad(new(x0, y1, zf), new(x0, y1, zb), new(x1, y1, zb), new(x1, y1, zf), Vector3.up);
            }

            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh LoadOrCreateCells(ObstacleShape shape, Vector3 size, Layout layout, bool[] kept)
        {
            string name = string.Format(CultureInfo.InvariantCulture, "Whole_{0}_{1:0.###}x{2:0.###}x{3:0.###}",
                shape, size.x, size.y, size.z);
            string path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            mesh = CreateCellsMesh(size, layout, kept, size.z, name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh LoadOrCreateBox(string prefix, Vector3 size)
        {
            string name = string.Format(CultureInfo.InvariantCulture, "{0}_{1:0.###}x{2:0.###}x{3:0.###}",
                prefix, size.x, size.y, size.z);
            string path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            mesh = BoxMesh.Create(size, name);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static MeshRenderer EnsureWholeRenderer(Transform root, Mesh mesh)
        {
            Transform child = root.Find(WholeChildName);
            if (child == null)
            {
                child = new GameObject(WholeChildName).transform;
                Undo.RegisterCreatedObjectUndo(child.gameObject, "Slice Wall");
                child.SetParent(root, false);
            }

            // No '??': in the Editor a missing component is a fake-null object.
            if (!child.TryGetComponent(out MeshFilter filter))
                filter = Undo.AddComponent<MeshFilter>(child.gameObject);
            if (!child.TryGetComponent(out MeshRenderer renderer))
                renderer = Undo.AddComponent<MeshRenderer>(child.gameObject);
            Undo.RecordObjects(new Object[] { filter, renderer }, "Slice Wall");
            filter.sharedMesh = mesh;
            if (renderer.sharedMaterial == null)
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(DefaultMaterialPath);
            // Must match FragmentRenderer, otherwise the swap to pieces pops.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
