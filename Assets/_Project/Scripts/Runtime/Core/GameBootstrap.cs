using Radial.Balloon;
using Radial.Debris;
using Radial.Hole;
using Radial.Levels;
using Radial.Obstacles;
using System.Collections.Generic;
using Radial.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial.Core
{
    // Composition root: wires systems and owns the single explicit update order.
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 60;
        private static readonly int DecorId = Shader.PropertyToID("_RadialDecor");
        // Named samplers so device captures show our cost apart from engine work.
        private static readonly ProfilerMarker DebrisMarker = new("Radial.Debris");
        private static readonly ProfilerMarker CollisionMarker = new("Radial.Collision");
        private static readonly ProfilerMarker RenderMarker = new("Radial.FragmentRender");

        [SerializeField] private Camera _camera;
        [SerializeField] private HoleSettings _holeSettings;
        [SerializeField] private HoleController _hole;
        [SerializeField] private HoleView _holeView;
        [SerializeField] private Vector2 _holeStartOffset = new(0f, -2f);

        [Header("Balloon")]
        [SerializeField] private BalloonController _balloon;
        [SerializeField, Range(0.05f, 0.5f)] private float _balloonScreenHeight = 0.2f;

        [Header("Level")]
        [SerializeField] private LevelProgression _progression;
        [Tooltip("1-based; static levels first, then generated (seed = level number). N skips ahead in dev builds.")]
        [SerializeField, Min(1)] private int _levelNumber = 1;

        [Header("Debris")]
        [SerializeField] private DebrisSettings _debrisSettings;
        [SerializeField] private Material _fragmentMaterial;

        [Header("UI")]
        [SerializeField] private GameHud _hud;
        [Tooltip("Spiral spin, consume pulse. Off = check that debris motion alone reads (spec §9). V toggles in dev builds.")]
        [SerializeField] private bool _decorativeEffects = true;

        private readonly GameSession _session = new();
        private readonly List<BlockDefinition> _blocks = new();
        private GameObject _levelRoot;
        private HoleInput _holeInput;
        private DebrisSystem _debris;
        private FragmentRenderer _fragmentRenderer;
        private FragmentedObstacle[] _obstacles;
        private ObstacleMotion[] _motions;
        private SolidObstacle[] _solids;
        private float _finishY;
        private Vector2 _balloonStart;
        private float _cameraAboveBalloon;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            _holeInput = new HoleInput();
            _hole.Init(_holeSettings, _camera);
            _holeView.Apply(_holeSettings);

            _balloonStart = _balloon.Position;
            float halfHeight = HoleController.VisibleHalfExtents(_camera).y;
            _cameraAboveBalloon = halfHeight * (1f - 2f * _balloonScreenHeight);

            _hud.Bind(_session);
            _session.Lost += _balloon.Pop;
            _session.Restarted += ResetLevel;
            LoadLevel(_levelNumber);
        }

        // Rebuilds the world for a level; debris arrays are sized to its fragment count here, never during play.
        private void LoadLevel(int levelNumber)
        {
            _levelNumber = levelNumber;
            if (_levelRoot != null)
                Destroy(_levelRoot);
            _levelRoot = new GameObject($"Level {levelNumber}");

            float startY = _progression.GetBlocks(levelNumber, _blocks);
            _finishY = LevelBuilder.Build(_blocks, startY, _levelRoot.transform);
            _obstacles = _levelRoot.GetComponentsInChildren<FragmentedObstacle>();
            _motions = _levelRoot.GetComponentsInChildren<ObstacleMotion>();
            _solids = _levelRoot.GetComponentsInChildren<SolidObstacle>();

            int capacity = 0;
            foreach (FragmentedObstacle obstacle in _obstacles)
                capacity += obstacle.FragmentCount;
            _debris = new DebrisSystem(_debrisSettings, capacity);
            _debris.ObstacleBroken += index => _obstacles[index].SetBroken(true);
            _fragmentRenderer = new FragmentRenderer(_fragmentMaterial, capacity);

            _hud.SetLevel(levelNumber);
            _session.Restart();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                _session.Restart();
            if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
                _decorativeEffects = !_decorativeEffects;
            if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                LoadLevel(_levelNumber + 1);
#endif
            // A fresh press after the attempt ended continues; a finger still held from the crash doesn't.
            // Win → next level; loss → same level (same seed, same blocks).
            if (_session.State != GameState.Playing && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                if (_session.State == GameState.Won)
                    LoadLevel(_levelNumber + 1);
                else
                    _session.Restart();
            }

            float dt = Time.deltaTime;
            bool playing = _session.State == GameState.Playing;
            Vector2 drag = _holeInput.ReadScreenDelta();

            if (playing)
                _balloon.Tick(dt);
            FollowBalloon();
            _hole.Tick(playing ? drag : Vector2.zero, dt);
            float cameraTopY = _camera.transform.position.y + HoleController.VisibleHalfExtents(_camera).y;
            foreach (ObstacleMotion motion in _motions)
                motion.Tick(cameraTopY, dt);
            using (DebrisMarker.Auto())
                _debris.Tick(_hole.Center, _holeSettings, dt);

            if (playing)
            {
                using ProfilerMarker.AutoScope _ = CollisionMarker.Auto();
                if (_debris.OverlapsDangerous(_balloon.Position, _balloon.CollisionRadius) || HitsSolid())
                    _session.Lose();
                else if (_balloon.Position.y >= _finishY)
                    _session.Win();
            }

            using (RenderMarker.Auto())
                _fragmentRenderer.Render(_debris);
            Shader.SetGlobalFloat(DecorId, _decorativeEffects ? 1f : 0f);
            _holeView.Tick(_debris.ConsumedThisFrame, _decorativeEffects, dt);
            _hud.SetProgress(Mathf.InverseLerp(_balloonStart.y, _finishY, _balloon.Position.y));
#if UNITY_EDITOR
            // Live-tune radii in Play Mode; settings asset edits don't notify the view.
            _holeView.Apply(_holeSettings);
#endif
        }

        private bool HitsSolid()
        {
            foreach (SolidObstacle solid in _solids)
                if (solid.Overlaps(_balloon.Position, _balloon.CollisionRadius))
                    return true;
            return false;
        }

        private void FollowBalloon()
        {
            Vector3 position = _camera.transform.position;
            position.y = _balloon.Position.y + _cameraAboveBalloon;
            _camera.transform.position = position;
        }

        private void ResetLevel()
        {
            _balloon.ResetTo(_balloonStart);
            FollowBalloon(); // hole lives in camera space, so the camera must be placed first
            _hole.ResetTo(_holeStartOffset);
            foreach (ObstacleMotion motion in _motions)
                motion.ResetMotion(); // before Register, so attached pieces start from the initial pose
            _debris.Clear();
            _fragmentRenderer.Clear();
            // Registration order defines obstacle indices used by ObstacleBroken.
            for (int i = 0; i < _obstacles.Length; i++)
            {
                int index = _obstacles[i].Register(_debris, _fragmentRenderer);
                Debug.Assert(index == i, "Obstacle index mismatch.");
            }
        }
    }
}
