using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Radial.Background
{
    // Gradient sky + layers of low-poly clouds and floating crystals behind the play plane (z > 0).
    // Parallax is free: the camera is perspective and scrolls in Y, so deeper layers slide slower.
    // Drawn instanced (one call per layer); nothing here touches gameplay.
    public sealed class SkyBackdrop : MonoBehaviour
    {
        private const float CloudColorBlend = 0.15f; // keeps even the nearest clouds a touch sky-tinted
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");

        [Serializable]
        private struct Layer
        {
            [Tooltip("Distance behind the play plane.")]
            public float Depth;
            [Tooltip("Vertical distance between clouds.")]
            public float Spacing;
            public Vector2 PuffSize;
            public int PuffsPerCloud;
            [Tooltip("0 = white cloud, 1 = same colour as the sky (aerial perspective).")]
            [Range(0f, 1f)] public float Haze;
            [Tooltip("Sideways drift, units/s.")]
            public float Drift;
        }

        [SerializeField] private Camera _camera;
        [SerializeField] private Renderer _skyQuad;
        [SerializeField, Min(1f)] private float _skyDistance = 150f;
        [SerializeField] private Gradient _skyTop;
        [SerializeField] private Gradient _skyBottom;

        [Header("Clouds")]
        [SerializeField] private Material _cloudMaterial;
        [SerializeField] private Color _cloudColor = Color.white;
        [SerializeField] private Layer[] _layers;

        [Header("Crystals")]
        [SerializeField] private Material _crystalMaterial;
        [SerializeField, Min(0f)] private float _crystalsPerUnit = 0.25f;
        [SerializeField] private Vector2 _crystalDepth = new(5f, 20f);
        [SerializeField] private Vector2 _crystalSize = new(0.25f, 0.7f);
        [SerializeField, Min(0f)] private float _crystalSpin = 25f;

        private Mesh _puffMesh;
        private Mesh _crystalMesh;
        private Material _sky;
        private Material[] _layerMaterials;
        private Item[][] _items;
        private Matrix4x4[][] _matrices;
        private Item[] _crystals = Array.Empty<Item>();
        private Matrix4x4[] _crystalMatrices = Array.Empty<Matrix4x4>();

        private void Awake()
        {
            _puffMesh = IcoSphere.Create(1, "CloudPuff");
            _crystalMesh = IcoSphere.Create(0, "Crystal");
            _sky = _skyQuad.material;
            _layerMaterials = new Material[_layers.Length];
            for (int i = 0; i < _layers.Length; i++)
                _layerMaterials[i] = new Material(_cloudMaterial) { name = $"Cloud Layer {i}" };

            float halfHeight = _skyDistance * Mathf.Tan(0.5f * _camera.fieldOfView * Mathf.Deg2Rad) * 1.1f;
            _skyQuad.transform.SetParent(_camera.transform, false);
            _skyQuad.transform.localPosition = new Vector3(0f, 0f, _skyDistance);
            _skyQuad.transform.localRotation = Quaternion.identity;
            _skyQuad.transform.localScale = new Vector3(2f * halfHeight * _camera.aspect, 2f * halfHeight, 1f);
        }

        private void OnDestroy()
        {
            Destroy(_puffMesh);
            Destroy(_crystalMesh);
            foreach (Material material in _layerMaterials)
                Destroy(material);
        }

        // Scatters the layers over the camera's travel for one level; same seed, same sky.
        public void Build(float cameraStartY, float cameraEndY, int seed)
        {
            var random = new System.Random(seed);
            _items = new Item[_layers.Length][];
            _matrices = new Matrix4x4[_layers.Length][];
            for (int l = 0; l < _layers.Length; l++)
            {
                Layer layer = _layers[l];
                Vector2 half = HalfExtentsAt(layer.Depth);
                float bottom = cameraStartY - half.y;
                int clouds = Mathf.Max(1, Mathf.CeilToInt((cameraEndY + half.y - bottom) / layer.Spacing));
                var items = new Item[clouds * layer.PuffsPerCloud];
                for (int c = 0; c < clouds; c++)
                {
                    float size = Range(random, layer.PuffSize.x, layer.PuffSize.y);
                    var center = new Vector3(
                        Range(random, -half.x, half.x),
                        bottom + (c + Range(random, 0.1f, 0.9f)) * layer.Spacing,
                        layer.Depth);
                    float drift = layer.Drift * Range(random, 0.6f, 1.4f) * (random.NextDouble() < 0.5 ? -1f : 1f);
                    for (int p = 0; p < layer.PuffsPerCloud; p++)
                    {
                        // Puffs line up along a flat base with the biggest in the middle: a cartoon cumulus.
                        float along = layer.PuffsPerCloud == 1 ? 0f : (float)p / (layer.PuffsPerCloud - 1) * 2f - 1f;
                        float puff = size * (1f - 0.45f * Mathf.Abs(along)) * Range(random, 0.85f, 1.15f);
                        items[c * layer.PuffsPerCloud + p] = new Item
                        {
                            Position = center + new Vector3(along * size * 1.3f, puff * 0.5f - size * 0.3f, Range(random, -0.3f, 0.3f) * size),
                            Scale = new Vector3(puff, puff * 0.85f, puff * 0.8f),
                            Rotation = Quaternion.Euler(Range(random, 0f, 360f), Range(random, 0f, 360f), Range(random, 0f, 360f)),
                            Speed = drift,
                            Wrap = 2f * (half.x + size * 3f),
                        };
                    }
                }

                _items[l] = items;
                _matrices[l] = new Matrix4x4[items.Length];
            }

            BuildCrystals(random, cameraStartY, cameraEndY);
        }

        public void Tick(float progress, float time)
        {
            Color top = _skyTop.Evaluate(progress);
            Color bottom = _skyBottom.Evaluate(progress);
            _sky.SetColor(TopColorId, top);
            _sky.SetColor(BottomColorId, bottom);
            if (_items == null)
                return;

            Color haze = Color.Lerp(bottom, top, 0.5f);
            for (int l = 0; l < _layers.Length; l++)
            {
                _layerMaterials[l].SetColor(BaseColorId, Color.Lerp(_cloudColor, haze, Mathf.Max(CloudColorBlend, _layers[l].Haze)));
                Draw(_puffMesh, _layerMaterials[l], _items[l], _matrices[l], time, 0f);
            }

            Draw(_crystalMesh, _crystalMaterial, _crystals, _crystalMatrices, time, _crystalSpin);
        }

        private void BuildCrystals(System.Random random, float cameraStartY, float cameraEndY)
        {
            Vector2 half = HalfExtentsAt(_crystalDepth.y);
            float bottom = cameraStartY - half.y;
            int count = Mathf.CeilToInt((cameraEndY + half.y - bottom) * _crystalsPerUnit);
            _crystals = new Item[count];
            _crystalMatrices = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                float depth = Range(random, _crystalDepth.x, _crystalDepth.y);
                Vector2 halfAtDepth = HalfExtentsAt(depth);
                float size = Range(random, _crystalSize.x, _crystalSize.y);
                _crystals[i] = new Item
                {
                    Position = new Vector3(Range(random, -halfAtDepth.x, halfAtDepth.x), Range(random, bottom, cameraEndY + half.y), depth),
                    Scale = new Vector3(size, size * 1.4f, size),
                    Rotation = Quaternion.Euler(Range(random, 0f, 360f), Range(random, 0f, 360f), 0f),
                    Speed = Range(random, -0.15f, 0.15f),
                    Wrap = 2f * (halfAtDepth.x + 1f),
                    Phase = Range(random, 0f, 10f),
                };
            }
        }

        private static void Draw(Mesh mesh, Material material, Item[] items, Matrix4x4[] matrices, float time, float spin)
        {
            if (items.Length == 0)
                return;
            for (int i = 0; i < items.Length; i++)
            {
                ref readonly Item item = ref items[i];
                Vector3 position = item.Position;
                position.x = Mathf.Repeat(position.x + item.Speed * time + 0.5f * item.Wrap, item.Wrap) - 0.5f * item.Wrap;
                Quaternion rotation = item.Rotation;
                if (spin > 0f)
                {
                    position.y += 0.3f * Mathf.Sin(time * 0.7f + item.Phase);
                    rotation = Quaternion.Euler(0f, (time + item.Phase) * spin, 0f) * rotation;
                }

                matrices[i] = Matrix4x4.TRS(position, rotation, item.Scale);
            }

            var renderParams = new RenderParams(material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            for (int start = 0; start < items.Length; start += 1023)
                Graphics.RenderMeshInstanced(renderParams, mesh, 0, matrices, Mathf.Min(1023, items.Length - start), start);
        }

        private Vector2 HalfExtentsAt(float depth)
        {
            float halfHeight = (Mathf.Abs(_camera.transform.position.z) + depth) * Mathf.Tan(0.5f * _camera.fieldOfView * Mathf.Deg2Rad);
            return new Vector2(halfHeight * _camera.aspect, halfHeight);
        }

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        private struct Item
        {
            public Vector3 Position;
            public Vector3 Scale;
            public Quaternion Rotation;
            public float Speed;
            public float Wrap;
            public float Phase;
        }
    }
}
