using System;
using System.Collections.Generic;
using System.Globalization;
using Radial.Debris;
using Radial.Obstacles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Editor
{
    // Cuts an obstacle's exact shape with an X×Y grid into chips that keep the full thickness. Inner chips are
    // equal boxes, chips on the edge follow the outline, so the silhouette stays clean while it is being eaten.
    // The intact obstacle is one mesh with the same outline: the switch to pieces is invisible.
    public static class WallSlicer
    {
        private const string MeshFolder = "Assets/_Project/Art/Meshes";
        private const string DefaultMaterialPath = "Assets/_Project/Art/Materials/Fragment.mat";
        private const string WholeChildName = "Whole";
        private const float MinChipArea = 0.35f; // of a full cell; smaller slivers join a neighbour
        private const float Epsilon = 1e-4f;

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

        public static void Slice(FragmentedObstacle obstacle)
        {
            SlicedShape sliced = Bake(obstacle.Shape, obstacle.Size, obstacle.TargetCellSize, out Mesh whole);
            MeshRenderer wholeRenderer = EnsureWholeRenderer(obstacle.transform, whole);

            Undo.RecordObject(obstacle, "Slice Wall");
            obstacle.ApplyBake(wholeRenderer, sliced);
            EditorUtility.SetDirty(obstacle);
            Debug.Log($"[WallSlicer] {obstacle.name}: {obstacle.Shape}, {sliced.Chips.Length} chips.", obstacle);
        }

        // Each chip is a list of convex polygons.
        public static List<List<Vector2[]>> Cut(List<Vector2[]> shape, Vector2 size, Layout layout)
        {
            var cells = new List<Vector2[]>[layout.Columns * layout.Rows];
            for (int y = 0; y < layout.Rows; y++)
            for (int x = 0; x < layout.Columns; x++)
            {
                Vector2 min = -0.5f * size + Vector2.Scale(new Vector2(x, y), layout.CellSize);
                cells[y * layout.Columns + x] = ClipToRect(shape, min, min + layout.CellSize);
            }

            var owner = new int[cells.Length];
            var slivers = new List<int>();
            float minArea = MinChipArea * layout.CellSize.x * layout.CellSize.y;
            for (int i = 0; i < cells.Length; i++)
            {
                owner[i] = i;
                if (cells[i].Count > 0 && Area(cells[i]) < minArea)
                    slivers.Add(i);
            }

            slivers.Sort((a, b) => Area(cells[a]).CompareTo(Area(cells[b])));
            foreach (int sliver in slivers)
                owner[sliver] = Owner(WidestNeighbour(cells, layout, size, sliver));

            var chips = new List<List<Vector2[]>>();
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Count == 0 || Owner(i) != i)
                    continue;
                var chip = new List<Vector2[]>();
                for (int j = 0; j < cells.Length; j++)
                    if (Owner(j) == i)
                        chip.AddRange(cells[j]);
                chips.Add(chip);
            }

            return chips;

            int Owner(int cell)
            {
                while (owner[cell] != cell)
                    cell = owner[cell];
                return cell;
            }
        }

        public static float Area(List<Vector2[]> polygons)
        {
            float area = 0f;
            foreach (Vector2[] polygon in polygons)
                area += Area(polygon, out _);
            return area;
        }

        // The uncut shape: front caps plus side walls along the outline only. No back: neither the camera nor
        // the sun ever sees it.
        public static void FillWholeMesh(Mesh mesh, List<Vector2[]> shape, float depth)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            float front = -0.5f * depth;
            float back = 0.5f * depth;

            foreach (Vector2[] polygon in shape)
            {
                int start = vertices.Count;
                foreach (Vector2 p in polygon)
                {
                    vertices.Add(new Vector3(p.x, p.y, front));
                    normals.Add(Vector3.back);
                }

                for (int i = 1; i < polygon.Length - 1; i++)
                    triangles.AddRange(new[] { start, start + i + 1, start + i });

                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 a = polygon[i];
                    Vector2 b = polygon[(i + 1) % polygon.Length];
                    if (HasTwin(shape, a, b))
                        continue;
                    int side = vertices.Count;
                    vertices.AddRange(new Vector3[] { new(a.x, a.y, front), new(b.x, b.y, front), new(b.x, b.y, back), new(a.x, a.y, back) });
                    Vector3 normal = new Vector3(b.y - a.y, a.x - b.x, 0f).normalized;
                    normals.AddRange(new[] { normal, normal, normal, normal });
                    triangles.AddRange(new[] { side, side + 1, side + 2, side, side + 2, side + 3 });
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        // Always rewrites the shared asset in place, so slicing one obstacle refreshes all of the same shape and size.
        private static SlicedShape Bake(ObstacleShape shape, Vector3 size, float cellSize, out Mesh whole)
        {
            string name = string.Format(CultureInfo.InvariantCulture, "{0}_{1:0.###}x{2:0.###}x{3:0.###}", shape, size.x, size.y, size.z);
            string path = $"{MeshFolder}/{name}.asset";
            var sliced = AssetDatabase.LoadAssetAtPath<SlicedShape>(path);
            whole = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (sliced == null)
            {
                sliced = ScriptableObject.CreateInstance<SlicedShape>();
                AssetDatabase.CreateAsset(sliced, path);
                whole = new Mesh { name = "Whole" };
                AssetDatabase.AddObjectToAsset(whole, sliced);
            }

            List<Vector2[]> polygons = ShapeGeometry.Build(shape, size);
            FillWholeMesh(whole, polygons, size.z);

            var chips = new List<SlicedShape.Chip>();
            var parts = new List<ChipOutline>();
            foreach (List<Vector2[]> chip in Cut(polygons, size, ComputeLayout(size, cellSize)))
            {
                Vector2 center = Vector2.zero;
                foreach (Vector2[] polygon in chip)
                    center += Area(polygon, out Vector2 centroid) * centroid;
                float area = Area(chip);
                center /= area;
                foreach (Vector2[] polygon in chip)
                    parts.Add(new ChipOutline(polygon, center));
                chips.Add(new SlicedShape.Chip { Center = center, Radius = 0.5f * Mathf.Sqrt(area), PartCount = chip.Count });
            }

            sliced.ApplyBake(size.z, chips.ToArray(), parts.ToArray());
            EditorUtility.SetDirty(whole);
            EditorUtility.SetDirty(sliced);
            AssetDatabase.SaveAssetIfDirty(sliced);
            return sliced;
        }

        private static List<Vector2[]> ClipToRect(List<Vector2[]> shape, Vector2 min, Vector2 max)
        {
            var result = new List<Vector2[]>();
            foreach (Vector2[] polygon in shape)
            {
                List<Vector2> clipped = new(polygon);
                clipped = ClipHalfPlane(clipped, Vector2.left, -min.x);
                clipped = ClipHalfPlane(clipped, Vector2.right, max.x);
                clipped = ClipHalfPlane(clipped, Vector2.down, -min.y);
                clipped = ClipHalfPlane(clipped, Vector2.up, max.y);
                Vector2[] piece = clipped.ToArray();
                if (piece.Length >= 3 && Area(piece, out _) > Epsilon * Epsilon)
                    result.Add(piece);
            }

            return result;
        }

        // Sutherland-Hodgman: keeps the side where dot(p, normal) <= limit.
        private static List<Vector2> ClipHalfPlane(List<Vector2> polygon, Vector2 normal, float limit)
        {
            var result = new List<Vector2>();
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Count];
                float da = Vector2.Dot(a, normal) - limit;
                float db = Vector2.Dot(b, normal) - limit;
                if (da <= 0f)
                    Add(a);
                if (da * db < 0f)
                    Add(Vector2.Lerp(a, b, da / (da - db)));
            }

            if (result.Count > 1 && Same(result[0], result[^1]))
                result.RemoveAt(result.Count - 1);
            return result;

            void Add(Vector2 p)
            {
                if (result.Count == 0 || !Same(result[^1], p))
                    result.Add(p);
            }
        }

        private static int WidestNeighbour(List<Vector2[]>[] cells, Layout layout, Vector2 size, int cell)
        {
            int x = cell % layout.Columns;
            int y = cell / layout.Columns;
            Vector2 min = -0.5f * size + Vector2.Scale(new Vector2(x, y), layout.CellSize);
            Vector2 max = min + layout.CellSize;

            int best = cell;
            float widest = Epsilon;
            if (x > 0)
                Consider(cell - 1, 0, min.x);
            if (x < layout.Columns - 1)
                Consider(cell + 1, 0, max.x);
            if (y > 0)
                Consider(cell - layout.Columns, 1, min.y);
            if (y < layout.Rows - 1)
                Consider(cell + layout.Columns, 1, max.y);
            return best;

            // The shape continues across a cell border exactly as wide as it touches that border.
            void Consider(int neighbour, int axis, float line)
            {
                float width = 0f;
                foreach (Vector2[] polygon in cells[cell])
                {
                    for (int i = 0; i < polygon.Length; i++)
                    {
                        Vector2 a = polygon[i];
                        Vector2 b = polygon[(i + 1) % polygon.Length];
                        if (Mathf.Abs(a[axis] - line) < Epsilon && Mathf.Abs(b[axis] - line) < Epsilon)
                            width += (b - a).magnitude;
                    }
                }

                if (width <= widest || cells[neighbour].Count == 0)
                    return;
                widest = width;
                best = neighbour;
            }
        }

        private static float Area(Vector2[] polygon, out Vector2 centroid)
        {
            float doubled = 0f;
            Vector2 sum = Vector2.zero;
            Vector2 origin = polygon[0];
            for (int i = 1; i < polygon.Length - 1; i++)
            {
                Vector2 a = polygon[i] - origin;
                Vector2 b = polygon[i + 1] - origin;
                float cross = a.x * b.y - a.y * b.x;
                doubled += cross;
                sum += cross * (a + b) / 3f;
            }

            centroid = doubled > 0f ? origin + sum / doubled : origin;
            return 0.5f * doubled;
        }

        private static bool HasTwin(List<Vector2[]> shape, Vector2 a, Vector2 b)
        {
            foreach (Vector2[] polygon in shape)
                for (int i = 0; i < polygon.Length; i++)
                    if (Same(polygon[i], b) && Same(polygon[(i + 1) % polygon.Length], a))
                        return true;
            return false;
        }

        private static bool Same(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < Epsilon * Epsilon;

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
            Undo.RecordObjects(new UnityEngine.Object[] { filter, renderer }, "Slice Wall");
            filter.sharedMesh = mesh;
            if (renderer.sharedMaterial == null)
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(DefaultMaterialPath);
            // Must match FragmentRenderer, otherwise the swap to pieces pops.
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
