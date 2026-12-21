using Radial.Background;
using Radial.Balloon;
using Radial.Debris;
using Radial.Feel;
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
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const string BestScoreKeyPrefix = "Radial.BestScore.L"; // + level number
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
        [SerializeField] private FinishLine _finishLine;
        [Tooltip("1-based; static levels first, then generated (seed = level number). N skips ahead in dev builds.")]
        [SerializeField, Min(1)] private int _levelNumber = 1;

        [Header("Debris")]
        [SerializeField] private DebrisSettings _debrisSettings;
        [SerializeField] private Material _fragmentMaterial;

        [Header("UI")]
        [SerializeField] private GameHud _hud;
        [Tooltip("Spiral spin, pulses, shake, hit-stop, particles. Off = check that debris motion alone reads (spec §9). V toggles in dev builds.")]
        [SerializeField] private bool _decorativeEffects = true;

        [Header("Feel")]
        [SerializeField] private FeedbackSettings _feedbackSettings;
        [SerializeField] private FeedbackEffects _effects;
        [SerializeField] private ScorePopups _popups;
        [SerializeField] private BalloonView _balloonView;
        [SerializeField] private SkyBackdrop _sky;
        [SerializeField] private GameAudio _audio;

        private readonly GameSession _session = new();
        private GameFeel _feel;
        private ScoreCounter _score;
        private Material[] _obstacleMaterials;
        private Vector3 _cameraRest;
        private float _cameraStartY;
        private float _cameraEndY;
        private int _firstLevel;
        private readonly List<BlockDefinition> _blocks = new();
        private GameObject _levelRoot;
        private HoleInput _holeInput;
        private DebrisSystem _debris;
        private FragmentRenderer _fragmentRenderer;
        private FragmentedObstacle[] _obstacles;
        private ObstacleMotion[] _motions;
        private FallingObstacle[] _falling;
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
            _cameraRest = _camera.transform.position;
            float halfHeight = HoleController.VisibleHalfExtents(_camera).y;
            _cameraAboveBalloon = halfHeight * (1f - 2f * _balloonScreenHeight);

            // One material per palette colour, shared by whole meshes and their pieces (keeps batches few).
            _obstacleMaterials = new Material[Mathf.Max(1, _debrisSettings.ObstacleColors.Length)];
            for (int i = 0; i < _obstacleMaterials.Length; i++)
            {
                _obstacleMaterials[i] = new Material(_fragmentMaterial) { name = $"Obstacle {i}" };
                _obstacleMaterials[i].SetColor(BaseColorId, _debrisSettings.ObstacleColor(i));
            }

            _feel = new GameFeel(_feedbackSettings);
            _score = new ScoreCounter(_feedbackSettings);
            _popups.Init(_feedbackSettings);

            _hud.Bind(_session);
            _session.Lost += _balloon.Pop;
            _session.Lost += OnLost;
            _session.Won += OnWon;
            _balloonView.BurnerFired += _audio.Burner;
            _session.Restarted += ResetLevel;
            _firstLevel = _levelNumber;
            LoadLevel(_levelNumber);
        }

        private void OnDisable() => Time.timeScale = 1f;

        private void OnLost()
        {
            _audio.Pop();
            int best = RecordLevelBest(out bool newBest);
            _hud.ShowLost(_score.LevelScore, best, newBest, _levelNumber - _firstLevel);
            if (!_decorativeEffects)
                return;
            _feel.AddTrauma(_feedbackSettings.TraumaOnLose);
            _feel.HitStop(_feedbackSettings.LoseStop);
        }

        private void OnWon()
        {
            _balloonView.Celebrate();
            _audio.Win();
            _hud.ShowLevelComplete(_levelNumber, _score.LevelScore, _score.Score, RecordLevelBest(out _));
            if (_decorativeEffects)
                _effects.Confetti(_balloon.Position + Vector2.up);
        }

        // Best is per level: the run total keeps growing across retries, so it can't rank attempts.
        private int RecordLevelBest(out bool newBest)
        {
            string key = BestScoreKeyPrefix + _levelNumber;
            int best = PlayerPrefs.GetInt(key, 0);
            newBest = _score.LevelScore > best;
            if (!newBest)
                return best;
            PlayerPrefs.SetInt(key, _score.LevelScore);
            PlayerPrefs.Save();
            return _score.LevelScore;
        }

        private void OnObstacleBroken(int index)
        {
            _obstacles[index].SetBroken(true);
            _audio.Break();
            if (_decorativeEffects)
                _feel.AddTrauma(_feedbackSettings.TraumaOnBreak);
        }

        private void OnFragmentDetached(Vector2 position, Vector2 velocity, int obstacle)
        {
            _audio.Detach();
            if (_decorativeEffects)
                _effects.Dust(position, velocity, _debrisSettings.ObstacleColor(obstacle));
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
            if (_finishLine != null)
                _finishLine.SetY(_finishY);
            _obstacles = _levelRoot.GetComponentsInChildren<FragmentedObstacle>();
            _motions = _levelRoot.GetComponentsInChildren<ObstacleMotion>();
            _falling = _levelRoot.GetComponentsInChildren<FallingObstacle>();
            _solids = _levelRoot.GetComponentsInChildren<SolidObstacle>();

            int capacity = 0;
            foreach (FragmentedObstacle obstacle in _obstacles)
                capacity += obstacle.FragmentCount;
            _debris = new DebrisSystem(_debrisSettings, capacity);
            _debris.ObstacleBroken += OnObstacleBroken;
            _debris.Detached += OnFragmentDetached;
            _fragmentRenderer = new FragmentRenderer(capacity);

            _cameraStartY = _balloonStart.y + _cameraAboveBalloon;
            _cameraEndY = _finishY + _cameraAboveBalloon;
            _sky.Build(_cameraStartY, _cameraEndY, levelNumber);

            _hud.SetLevel(levelNumber);
            _score.StartLevel();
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
            // Win → next level, score carries over; loss → same level (same seed) again, its points dropped.
            if (_session.State != GameState.Playing && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                if (_session.State == GameState.Won)
                {
                    LoadLevel(_levelNumber + 1);
                }
                else
                {
                    _session.Restart(); // same world: instant retry, no rebuild
                }
            }

            // World time is scaled by hit-stop; the hole and UI run on real time so control never stalls.
            float dt = Time.deltaTime;
            float realDt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool playing = _session.State == GameState.Playing;
            Vector2 drag = _holeInput.ReadScreenDelta();
            _effects.BeginFrame();

            if (playing)
                _balloon.Tick(dt);
            FollowBalloon();
            _hole.Tick(playing ? drag : Vector2.zero, realDt);
            float halfHeight = HoleController.VisibleHalfExtents(_camera).y;
            float cameraTopY = _camera.transform.position.y + halfHeight;
            float cameraBottomY = _camera.transform.position.y - halfHeight;
            foreach (ObstacleMotion motion in _motions)
                motion.Tick(cameraTopY, dt);
            FallingObstacle.StepAll(_falling, _solids, _debris, cameraTopY, cameraBottomY, dt);
            using (DebrisMarker.Auto())
                _debris.Tick(_hole.Center, _holeSettings, dt);

            if (playing)
            {
                using ProfilerMarker.AutoScope _ = CollisionMarker.Auto();
                if (_debris.OverlapsDangerous(_balloon.Position, _balloon.CollisionRadius, _hole.Center, _holeSettings.CaptureRadius) || HitsSolid())
                    _session.Lose();
                else if (_balloon.Position.y >= _finishY)
                    _session.Win();
            }

            TickFeedback(playing, dt, realDt);

            using (RenderMarker.Auto())
                _fragmentRenderer.Render(_debris);
            Shader.SetGlobalFloat(DecorId, _decorativeEffects ? 1f : 0f);
            float progress = Mathf.InverseLerp(_balloonStart.y, _finishY, _balloon.Position.y);
            _hud.SetProgress(progress);
            _sky.Tick(progress, Time.time);
            if (_finishLine != null)
                _finishLine.Tick(Time.time);
#if UNITY_EDITOR
            // Live-tune radii in Play Mode; settings asset edits don't notify the view.
            _holeView.Apply(_holeSettings);
#endif
        }

        private void TickFeedback(bool playing, float dt, float realDt)
        {
            int consumed = _debris.ConsumedThisFrame;
            int previousMultiplier = _score.Multiplier;
            // Pieces still swallowed after the run ended no longer count.
            int points = playing ? _score.Add(consumed) : 0;
            _score.Tick(dt);
            Color comboColor = _feedbackSettings.MultiplierColor(_score.Multiplier);
            Vector2 cameraPosition = _camera.transform.position;

            _popups.Add(points, _score.Multiplier, _hole.Center - cameraPosition);
            if (_score.Multiplier > previousMultiplier)
            {
                _balloonView.Cheer();
                _audio.Combo(_score.Multiplier);
            }

            _audio.Eat(consumed, _score.Multiplier);
            if (_decorativeEffects && consumed > 0)
            {
                _feel.OnConsumed(consumed);
                _effects.Sparks(consumed, _hole.Center, comboColor);
            }

            bool hasThreat = _debris.NearestDangerous(_balloon.Position, _balloonView.AlertRadius, _hole.Center, _holeSettings.CaptureRadius, out Vector2 threat);
            _balloonView.Tick(_balloon.Velocity.x, hasThreat, threat, _hole.Center - _balloon.Position, dt);
            float comboLevel = Mathf.InverseLerp(1f, _feedbackSettings.MaxMultiplier, _score.Multiplier);
            _holeView.Tick(consumed, _decorativeEffects, comboColor, comboLevel, realDt);
            _effects.SetWind(_balloon.Velocity.x);

            _feel.Tick(realDt);
            Time.timeScale = _feel.TimeScale;
            // Shake is applied after all gameplay reads of the camera and undone by FollowBalloon next frame.
            _camera.transform.SetPositionAndRotation(
                _camera.transform.position + (Vector3)_feel.ShakeOffset,
                Quaternion.Euler(0f, 0f, _feel.ShakeRoll));

            _popups.Tick(cameraPosition, realDt);
            _hud.Tick(_score.Score, _score.Multiplier, comboColor, realDt);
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
            Vector3 position = _cameraRest;
            position.y = _balloon.Position.y + _cameraAboveBalloon;
            _camera.transform.SetPositionAndRotation(position, Quaternion.identity);
        }

        private void ResetLevel()
        {
            _balloon.ResetTo(_balloonStart);
            FollowBalloon(); // hole lives in camera space, so the camera must be placed first
            _hole.ResetTo(_holeStartOffset);
            _holeView.ClearTrail();
            foreach (ObstacleMotion motion in _motions)
                motion.ResetMotion(); // before Register, so attached pieces start from the initial pose
            foreach (FallingObstacle falling in _falling)
                falling.ResetBody();
            _debris.Clear();
            _fragmentRenderer.Clear();
            _feel.Reset();
            Time.timeScale = 1f;
            _score.RewindLevel();
            _popups.Clear();
            _effects.Clear();
            _balloonView.ResetView();
            // Registration order defines obstacle indices used by ObstacleBroken.
            for (int i = 0; i < _obstacles.Length; i++)
            {
                int index = _obstacles[i].Register(_debris, _fragmentRenderer, _obstacleMaterials[i % _obstacleMaterials.Length]);
                Debug.Assert(index == i, "Obstacle index mismatch.");
                if (_obstacles[i].TryGetComponent(out FallingObstacle falling))
                    falling.BindObstacle(index);
            }
        }
    }
}
