using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Debris
{
    // Draws every chip of the level with one mesh and one material; no GameObject per fragment.
    // The mesh is a prism whose outline comes from per-instance corners (see Obstacle.shader), so chips cut
    // along a curve batch together with plain boxes.
    public sealed class FragmentRenderer
    {
        // Safe batch size on every graphics API (GLES/Vulkan constant buffer limit).
        private const int MaxInstancesPerCall = 1023;
        // A chip just outside the view can still drop its shadow into it.
        private const float ViewMargin = 2f;

        private readonly Mesh _prism = CreatePrism();
        private readonly Material _material;
        private readonly List<Part> _parts = new();
        private readonly List<Batch> _batches = new();

        public FragmentRenderer(Material material) => _material = material;

        // A chip has one part, or a few when its outline isn't convex.
        public void AddPart(int fragment, in ChipOutline outline, float depth, Color color)
        {
            _parts.Add(new Part { Fragment = fragment, Outline = outline, Depth = depth, Color = color.linear });
            if (_parts.Count > _batches.Count * MaxInstancesPerCall)
                _batches.Add(new Batch(_material));
        }

        public void Clear() => _parts.Clear();

        public void Render(DebrisSystem debris, Vector2 viewCenter, Vector2 viewHalfSize)
        {
            Vector2 reach = viewHalfSize + Vector2.one * ViewMargin;
            var bounds = new Bounds(viewCenter, new Vector3(2f * reach.x, 2f * reach.y, 4f));
            ReadOnlySpan<Fragment> fragments = debris.Fragments;
            int batchIndex = 0;
            int count = 0;
            for (int i = 0; i < _parts.Count; i++)
            {
                Part part = _parts[i];
                ref readonly Fragment f = ref fragments[part.Fragment];
                if (f.State == FragmentState.Dead)
                    continue;
                // Intact obstacles draw their seamless whole mesh instead of pieces.
                if (f.State == FragmentState.Attached && !debris.IsObstacleBroken(f.ObstacleIndex))
                    continue;
                if (Mathf.Abs(f.Position.x - viewCenter.x) > reach.x || Mathf.Abs(f.Position.y - viewCenter.y) > reach.y)
                    continue;

                Quaternion rotation = Quaternion.Euler(0f, 0f, f.Rotation);
                if (f.TumbleAngle != 0f)
                    rotation *= Quaternion.AngleAxis(f.TumbleAngle, new Vector3(f.TumbleAxis.x, f.TumbleAxis.y, 0f));

                Batch batch = _batches[batchIndex];
                batch.Matrices[count] = Matrix4x4.TRS(f.Position, rotation, new Vector3(f.Scale, f.Scale, f.Scale * part.Depth));
                batch.Corners01[count] = part.Outline.Corners01;
                batch.Corners23[count] = part.Outline.Corners23;
                batch.Corners45[count] = part.Outline.Corners45;
                batch.Corners67[count] = part.Outline.Corners67;
                batch.Colors[count] = part.Color;
                if (++count < MaxInstancesPerCall)
                    continue;
                batch.Draw(_prism, count, bounds);
                batchIndex++;
                count = 0;
            }

            if (count > 0)
                _batches[batchIndex].Draw(_prism, count, bounds);
        }

        // Positions hold (corner index, 0, depth), normals the corner indices of the side's edge (0, 0 = front cap).
        // No back cap: neither the camera nor the sun ever sees it.
        private static Mesh CreatePrism()
        {
            const int Corners = ChipOutline.MaxCorners;
            var vertices = new List<Vector3>();
            var edges = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < Corners; i++)
            {
                vertices.Add(new Vector3(i, 0f, -0.5f));
                edges.Add(Vector3.zero);
            }

            for (int i = 1; i < Corners - 1; i++)
                triangles.AddRange(new[] { 0, i + 1, i });

            for (int a = 0; a < Corners; a++)
            {
                int b = (a + 1) % Corners;
                int start = vertices.Count;
                vertices.AddRange(new Vector3[] { new(a, 0f, -0.5f), new(b, 0f, -0.5f), new(b, 0f, 0.5f), new(a, 0f, 0.5f) });
                var edge = new Vector3(a, b, 0f);
                edges.AddRange(new[] { edge, edge, edge, edge });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = "Chip Prism" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(edges);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private struct Part
        {
            public int Fragment;
            public ChipOutline Outline;
            public float Depth;
            public Vector4 Color;
        }

        private sealed class Batch
        {
            private static readonly int Corners01Id = Shader.PropertyToID("_Corners01");
            private static readonly int Corners23Id = Shader.PropertyToID("_Corners23");
            private static readonly int Corners45Id = Shader.PropertyToID("_Corners45");
            private static readonly int Corners67Id = Shader.PropertyToID("_Corners67");
            private static readonly int ColorId = Shader.PropertyToID("_ChipColor");

            public readonly Matrix4x4[] Matrices = new Matrix4x4[MaxInstancesPerCall];
            public readonly Vector4[] Corners01 = new Vector4[MaxInstancesPerCall];
            public readonly Vector4[] Corners23 = new Vector4[MaxInstancesPerCall];
            public readonly Vector4[] Corners45 = new Vector4[MaxInstancesPerCall];
            public readonly Vector4[] Corners67 = new Vector4[MaxInstancesPerCall];
            public readonly Vector4[] Colors = new Vector4[MaxInstancesPerCall];
            private RenderParams _renderParams;

            public Batch(Material material) => _renderParams = new RenderParams(material)
            {
                matProps = new MaterialPropertyBlock(),
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = false,
            };

            public void Draw(Mesh mesh, int count, Bounds bounds)
            {
                MaterialPropertyBlock properties = _renderParams.matProps;
                properties.SetVectorArray(Corners01Id, Corners01);
                properties.SetVectorArray(Corners23Id, Corners23);
                properties.SetVectorArray(Corners45Id, Corners45);
                properties.SetVectorArray(Corners67Id, Corners67);
                properties.SetVectorArray(ColorId, Colors);
                _renderParams.worldBounds = bounds;
                Graphics.RenderMeshInstanced(_renderParams, mesh, 0, Matrices, count);
            }
        }
    }
}
