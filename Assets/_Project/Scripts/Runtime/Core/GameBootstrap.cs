using Radial.Debris;
using Radial.Hole;
using Radial.Obstacles;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace Radial.Core
{
    // Composition root: wires systems and owns the single explicit update order.
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 60;

        [SerializeField] private Camera _camera;
        [SerializeField] private HoleSettings _holeSettings;
        [SerializeField] private HoleController _hole;
        [SerializeField] private HoleView _holeView;
        [SerializeField] private Vector2 _holeStartOffset = new(0f, -2f);

        [Header("Debris")]
        [SerializeField] private DebrisSettings _debrisSettings;
        [SerializeField] private Material _fragmentMaterial;
        [SerializeField] private FragmentedObstacle[] _obstacles;

        private HoleInput _holeInput;
        private DebrisSystem _debris;
        private FragmentRenderer _fragmentRenderer;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            _holeInput = new HoleInput();
            _hole.Init(_holeSettings, _camera);
            _holeView.Apply(_holeSettings);

            int capacity = 0;
            foreach (FragmentedObstacle obstacle in _obstacles)
                capacity += obstacle.FragmentCount;
            _debris = new DebrisSystem(_debrisSettings, capacity);
            _debris.ObstacleBroken += index => _obstacles[index].SetBroken(true);
            _fragmentRenderer = new FragmentRenderer(_fragmentMaterial, capacity);

            ResetLevel();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                ResetLevel();
#endif
            float dt = Time.deltaTime;
            _hole.Tick(_holeInput.ReadScreenDelta(), dt);
            _debris.Tick(_hole.Center, _holeSettings, dt);
            _fragmentRenderer.Render(_debris);
#if UNITY_EDITOR
            // Live-tune radii in Play Mode; settings asset edits don't notify the view.
            _holeView.Apply(_holeSettings);
#endif
        }

        private void ResetLevel()
        {
            _hole.ResetTo(_holeStartOffset);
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
