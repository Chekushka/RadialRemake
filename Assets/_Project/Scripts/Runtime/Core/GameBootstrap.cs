using Radial.Hole;
using UnityEngine;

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

        private HoleInput _holeInput;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            _holeInput = new HoleInput();
            _hole.Init(_holeSettings, _camera);
            _hole.ResetTo(_holeStartOffset);
            _holeView.Apply(_holeSettings);
        }

        private void Update()
        {
            _hole.Tick(_holeInput.ReadScreenDelta(), Time.deltaTime);
#if UNITY_EDITOR
            // Live-tune radii in Play Mode; settings asset edits don't notify the view.
            _holeView.Apply(_holeSettings);
#endif
        }
    }
}
