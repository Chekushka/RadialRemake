using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Levels
{
    // Marks the level finish with a crisp dashed line, a "FINISH" label, and a cluster of colourful
    // decorative hot-air balloons gently bobbing beyond the line.
    public sealed class FinishLine : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Serializable]
        private struct DecorBalloon
        {
            public Vector3 Offset;
            public float Scale;
            public Color Color;
            public float Phase;
        }

        [Header("Dashed line")]
        [SerializeField, Min(1f)] private float _lineWidth = 9.2f;
        [SerializeField, Min(0.05f)] private float _dashLength = 0.44f;
        [SerializeField, Min(0.05f)] private float _dashGap = 0.26f;
        [SerializeField, Min(0.02f)] private float _dashThickness = 0.11f;
        [SerializeField] private float _lineDepth = 0.15f;
        [SerializeField] private Material _dashMaterial;

        [Header("Label")]
        [SerializeField] private TextMeshPro _label;

        [Header("Finish balloons")]
        [SerializeField] private Mesh _balloonMesh;
        [SerializeField] private Material[] _balloonBaseMaterials = Array.Empty<Material>();
        [Tooltip("Submesh material index of the primary coloured envelope stripes.")]
        [SerializeField, Min(0)] private int _primaryMaterialIndex = 1;
        [SerializeField] private float _modelBaseScale = 0.00322f;
        [SerializeField] private float _bobAmplitude = 0.14f;
        [SerializeField] private float _bobSpeed = 1.4f;
        [SerializeField] private float _swayDegrees = 4.5f;
        [SerializeField] private DecorBalloon[] _balloons =
        {
            new() { Offset = new Vector3(-2.7f, 1.5f, 1.4f), Scale = 0.85f, Color = new Color(0.18f, 0.62f, 0.98f), Phase = 0.0f },
            new() { Offset = new Vector3(2.8f, 1.9f, 1.6f), Scale = 0.90f, Color = new Color(1.00f, 0.78f, 0.12f), Phase = 1.4f },
            new() { Offset = new Vector3(-1.55f, 3.2f, 2.8f), Scale = 0.74f, Color = new Color(0.68f, 0.36f, 0.96f), Phase = 2.6f },
            new() { Offset = new Vector3(1.75f, 3.6f, 3.1f), Scale = 0.76f, Color = new Color(0.20f, 0.82f, 0.48f), Phase = 3.9f },
            new() { Offset = new Vector3(0.15f, 4.4f, 3.9f), Scale = 0.68f, Color = new Color(0.98f, 0.40f, 0.68f), Phase = 5.1f },
        };

        private Mesh _dashesMesh;
        private readonly List<Material> _clonedMaterials = new();
        private Transform[] _balloonTransforms = Array.Empty<Transform>();
        private Vector3[] _balloonBasePositions = Array.Empty<Vector3>();

        private void Awake()
        {
            BuildDashedLine();
            BuildBalloons();
            if (_label != null)
            {
                _label.text = "FINISH";
                _label.transform.localPosition = new Vector3(0f, 0.6f, _lineDepth);
            }
        }

        private void OnDestroy()
        {
            if (_dashesMesh != null)
                Destroy(_dashesMesh);
            foreach (Material material in _clonedMaterials)
                Destroy(material);
        }

        public void SetY(float y) => transform.position = new Vector3(0f, y, 0f);

        public void Tick(float time)
        {
            for (int i = 0; i < _balloonTransforms.Length; i++)
            {
                float phase = _balloons[i].Phase;
                Vector3 pos = _balloonBasePositions[i];
                pos.y += _bobAmplitude * Mathf.Sin(time * _bobSpeed + phase);
                _balloonTransforms[i].localPosition = pos;
                float sway = _swayDegrees * Mathf.Sin(time * (_bobSpeed * 0.75f) + phase * 1.3f);
                _balloonTransforms[i].localRotation = Quaternion.Euler(0f, 0f, sway);
            }
        }

        private void BuildDashedLine()
        {
            if (_dashMaterial == null)
                return;

            float step = _dashLength + _dashGap;
            int count = Mathf.Max(1, Mathf.FloorToInt((_lineWidth + _dashGap) / step));
            float totalWidth = count * _dashLength + (count - 1) * _dashGap;
            float startX = -0.5f * totalWidth;
            float halfH = 0.5f * _dashThickness;

            var vertices = new Vector3[count * 4];
            var normals = new Vector3[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                float x0 = startX + i * step;
                float x1 = x0 + _dashLength;
                int v = i * 4;
                vertices[v] = new Vector3(x0, -halfH, 0f);
                vertices[v + 1] = new Vector3(x0, halfH, 0f);
                vertices[v + 2] = new Vector3(x1, halfH, 0f);
                vertices[v + 3] = new Vector3(x1, -halfH, 0f);
                for (int k = 0; k < 4; k++)
                    normals[v + k] = Vector3.back;

                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            _dashesMesh = new Mesh { name = "FinishDashes" };
            _dashesMesh.SetVertices(vertices);
            _dashesMesh.SetNormals(normals);
            _dashesMesh.SetTriangles(triangles, 0);
            _dashesMesh.RecalculateBounds();

            var child = new GameObject("Dashes");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(0f, 0f, _lineDepth);
            child.AddComponent<MeshFilter>().sharedMesh = _dashesMesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _dashMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildBalloons()
        {
            if (_balloonMesh == null || _balloonBaseMaterials.Length == 0 || _balloons.Length == 0)
                return;

            _balloonTransforms = new Transform[_balloons.Length];
            _balloonBasePositions = new Vector3[_balloons.Length];
            int colorSlot = Mathf.Clamp(_primaryMaterialIndex, 0, _balloonBaseMaterials.Length - 1);

            for (int i = 0; i < _balloons.Length; i++)
            {
                DecorBalloon spec = _balloons[i];
                var pivot = new GameObject($"FinishBalloon_{i}").transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = spec.Offset;
                _balloonTransforms[i] = pivot;
                _balloonBasePositions[i] = spec.Offset;

                var meshObj = new GameObject("Model").transform;
                meshObj.SetParent(pivot, false);
                // Matches the player's HotAirBalloon model orientation and bottom-centre offset.
                meshObj.localPosition = new Vector3(0f, -0.86f * spec.Scale, 0f);
                meshObj.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                meshObj.localScale = Vector3.one * (_modelBaseScale * spec.Scale);

                meshObj.gameObject.AddComponent<MeshFilter>().sharedMesh = _balloonMesh;
                MeshRenderer renderer = meshObj.gameObject.AddComponent<MeshRenderer>();
                var mats = new Material[_balloonBaseMaterials.Length];
                Array.Copy(_balloonBaseMaterials, mats, _balloonBaseMaterials.Length);
                Material tinted = new Material(_balloonBaseMaterials[colorSlot]) { name = $"FinishBalloon_{i}_Color" };
                tinted.SetColor(BaseColorId, spec.Color);
                tinted.color = spec.Color;
                _clonedMaterials.Add(tinted);
                mats[colorSlot] = tinted;
                renderer.sharedMaterials = mats;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}
