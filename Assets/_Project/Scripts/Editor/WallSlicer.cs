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

        public static void Slice(FragmentedObstacle obstacle)
        {
            Vector3 size = obstacle.Size;
            Layout layout = ComputeLayout(size, obstacle.TargetCellSize);
            Vector3 chipSize = new(layout.CellSize.x, layout.CellSize.y, size.z);

            Mesh chip = LoadOrCreateBox("Chip", chipSize);
            Mesh whole = LoadOrCreateBox("Whole", size);
            MeshRenderer wholeRenderer = EnsureWholeRenderer(obstacle.transform, whole);

            Undo.RecordObject(obstacle, "Slice Wall");
            obstacle.ApplyBake(wholeRenderer, chip, 0.5f * Mathf.Max(chipSize.x, chipSize.y), CellCenters(size, layout));
            EditorUtility.SetDirty(obstacle);
            Debug.Log($"[WallSlicer] {obstacle.name}: {layout.Columns}×{layout.Rows} chips of {chipSize}.", obstacle);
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
