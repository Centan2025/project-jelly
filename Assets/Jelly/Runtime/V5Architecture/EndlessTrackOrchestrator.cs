using Unity.Profiling;
using UnityEngine;

namespace Jelly.V5
{
    /// <summary>
    /// 4.886 satırlık EndlessTrackManager.cs monolitinin yerini alan ince (thin) orkestratör.
    /// Tüm iş mantığını TrackGeometryService, RunnerMotionController, ObstacleCollisionSolver,
    /// CameraRigController ve VisualPoolAndMaterialService arasında koordine eder.
    /// </summary>
    public sealed class EndlessTrackOrchestrator : MonoBehaviour
    {
        private static readonly ProfilerMarker MarkerMotion = new("Jelly.V5.Runner.Motion");
        private static readonly ProfilerMarker MarkerCamera = new("Jelly.V5.Runner.Camera");

        [Header("Scene References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform jellyVisualRoot;
        [SerializeField] private Transform poolContainer;

        [Header("Tuning")]
        [SerializeField] private float baseForwardSpeed = 12.5f;
        [SerializeField] private float horizontalSensitivity = 8.0f;

        public TrackGeometryService Track { get; private set; }
        public RunnerMotionController Motion { get; private set; }
        public ObstacleCollisionSolver Collision { get; private set; }
        public CameraRigController CameraRig { get; private set; }
        public VisualPoolAndMaterialService VisualPool { get; private set; }

        private RunnerStateSnapshot _currentState;
        public RunnerStateSnapshot CurrentState => _currentState;

        private void Awake()
        {
            Track = new TrackGeometryService();
            Motion = new RunnerMotionController(Track, baseForwardSpeed);
            Collision = new ObstacleCollisionSolver();
            CameraRig = new CameraRigController(Track);
            VisualPool = new VisualPoolAndMaterialService(poolContainer != null ? poolContainer : transform);
        }

        private void Start()
        {
            StartNewRun();
        }

        public void StartNewRun()
        {
            Motion.ResetRun();
            Collision.ResetLevelState();
            _currentState = Motion.Tick(0f, 0f, 0f, 0f);
            CameraRig.SnapToRunner(in _currentState);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float horizontalDelta = ReadHorizontalInput() * horizontalSensitivity * dt;
            float morphDelta = ReadMorphInput() * 1.6f * dt;

            using (MarkerMotion.Auto())
            {
                float surfaceY = 0f;
                _currentState = Motion.Tick(dt, horizontalDelta, morphDelta, surfaceY);

                if (jellyVisualRoot != null)
                {
                    jellyVisualRoot.position = Track.TrackToWorld(
                        _currentState.DistanceZ,
                        _currentState.LateralX,
                        _currentState.HeightY
                    );
                }
            }

            using (MarkerCamera.Auto())
            {
                CameraRig.UpdateCamera(mainCamera != null ? mainCamera : Camera.main, in _currentState, dt);
            }
        }

        private static float ReadHorizontalInput()
        {
            return Input.GetAxisRaw("Horizontal");
        }

        private static float ReadMorphInput()
        {
            return Input.GetAxisRaw("Vertical");
        }
    }
}
