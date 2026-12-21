using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Debris
{
    // One instanced draw per (shared fragment mesh, material) batch; no GameObject per fragment.
    public sealed class FragmentRenderer
    {
        // Safe batch size on every graphics API (GLES/Vulkan constant buffer limit).
        private const int MaxInstancesPerCall = 1023;

        private readonly List<Mesh> _meshes = new();
        private readonly List<RenderParams> _renderParams = new();
        private readonly List<Matrix4x4[]> _matrices = new();
        private readonly List<int> _counts = new();
        private readonly int _capacity;

        public FragmentRenderer(int capacity) => _capacity = capacity;

        // Returns the batch id stored in Fragment.MeshId.
        public byte RegisterBatch(Mesh mesh, Material material)
        {
            for (int i = 0; i < _meshes.Count; i++)
                if (_meshes[i] == mesh && _renderParams[i].material == material)
                    return (byte)i;

            if (_meshes.Count == byte.MaxValue)
                throw new InvalidOperationException("Too many fragment batches.");
            _meshes.Add(mesh);
            _renderParams.Add(new RenderParams(material)
            {
                // Fragments cover the whole level; per-batch culling isn't worth computing tight bounds.
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            });
            _matrices.Add(new Matrix4x4[_capacity]);
            _counts.Add(0);
            return (byte)(_meshes.Count - 1);
        }

        public void Clear()
        {
            _meshes.Clear();
            _renderParams.Clear();
            _matrices.Clear();
            _counts.Clear();
        }

        public void Render(DebrisSystem debris)
        {
            for (int m = 0; m < _counts.Count; m++)
                _counts[m] = 0;

            ReadOnlySpan<Fragment> fragments = debris.Fragments;
            for (int i = 0; i < fragments.Length; i++)
            {
                ref readonly Fragment f = ref fragments[i];
                if (f.State == FragmentState.Dead)
                    continue;
                // Intact obstacles draw their seamless whole mesh instead of pieces.
                if (f.State == FragmentState.Attached && !debris.IsObstacleBroken(f.ObstacleIndex))
                    continue;

                Quaternion rotation = Quaternion.Euler(0f, 0f, f.Rotation);
                if (f.TumbleAngle != 0f)
                    rotation *= Quaternion.AngleAxis(f.TumbleAngle, new Vector3(f.TumbleAxis.x, f.TumbleAxis.y, 0f));

                int count = _counts[f.MeshId];
                _matrices[f.MeshId][count] = Matrix4x4.TRS(
                    new Vector3(f.Position.x, f.Position.y, f.Depth),
                    rotation,
                    new Vector3(f.Scale, f.Scale, f.Scale));
                _counts[f.MeshId] = count + 1;
            }

            for (int m = 0; m < _meshes.Count; m++)
            {
                int total = _counts[m];
                for (int start = 0; start < total; start += MaxInstancesPerCall)
                {
                    Graphics.RenderMeshInstanced(_renderParams[m], _meshes[m], 0, _matrices[m],
                        Mathf.Min(MaxInstancesPerCall, total - start), start);
                }
            }
        }
    }
}
