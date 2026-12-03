using UnityEngine;

namespace Jelly.V5
{
    public struct RunnerStateSnapshot
    {
        public float DistanceZ;
        public float LateralX;
        public float HeightY;
        public float CurrentSpeed;
        public float MorphWidthRatio; // 0.5 (ince uzun) .. 1.8 (geniş yassı)
        public bool IsSplit;
        public float SplitSeparation;
        public bool IsFeverActive;
    }

    /// <summary>
    /// V4.4/V4.5 kinematik koşucu kontrolcüsü.
    /// Çarpışmada 0.75m ışınlanma yapmaz; hızı %70-100 aralığında yumuşak toparlar.
    /// </summary>
    public sealed class RunnerMotionController
    {
        private readonly TrackGeometryService _track;
        private readonly float _baseSpeed;
        private readonly float _feverSpeedMultiplier;

        private float _distanceZ;
        private float _lateralX;
        private float _heightY;
        private float _impactRecoveryTimer;
        private float _morphWidthRatio = 1f;
        private bool _isSplit;
        private float _splitSeparation;
        private bool _isFeverActive;

        private const float ImpactRecoveryDuration = 0.65f;

        public RunnerMotionController(TrackGeometryService track, float baseSpeed = 12.5f, float feverSpeedMultiplier = 1.28f)
        {
            _track = track;
            _baseSpeed = baseSpeed;
            _feverSpeedMultiplier = feverSpeedMultiplier;
        }

        public void ResetRun()
        {
            _distanceZ = 0f;
            _lateralX = 0f;
            _heightY = 0f;
            _impactRecoveryTimer = 0f;
            _morphWidthRatio = 1f;
            _isSplit = false;
            _splitSeparation = 0f;
            _isFeverActive = false;
        }

        /// <summary>
        /// V4.5 darbe hız çarpanı: %24 ani çakılma yerine %70..%100 yumuşak toparlanma.
        /// </summary>
        public float ComputeImpactSpeedFactor()
        {
            if (_impactRecoveryTimer <= 0f) return 1f;
            float t = 1f - Mathf.Clamp01(_impactRecoveryTimer / ImpactRecoveryDuration);
            return Mathf.Lerp(0.70f, 1.00f, t * t * (3f - 2f * t));
        }

        public void TriggerSoftImpactPenalty()
        {
            _impactRecoveryTimer = ImpactRecoveryDuration;
        }

        public void SetSplitState(bool splitActive)
        {
            _isSplit = splitActive;
        }

        public void SetFeverState(bool feverActive)
        {
            _isFeverActive = feverActive;
        }

        public RunnerStateSnapshot Tick(float dt, float lateralInputDelta, float morphInputDelta, float resolvedSurfaceHeightY)
        {
            if (_impactRecoveryTimer > 0f)
                _impactRecoveryTimer = Mathf.Max(0f, _impactRecoveryTimer - dt);

            float feverMult = _isFeverActive ? _feverSpeedMultiplier : 1f;
            float speed = _baseSpeed * feverMult * ComputeImpactSpeedFactor();

            _distanceZ += speed * dt;
            _lateralX = Mathf.Clamp(_lateralX + lateralInputDelta, -TrackGeometryService.HalfTrackWidth + 0.45f, TrackGeometryService.HalfTrackWidth - 0.45f);
            _morphWidthRatio = Mathf.Clamp(_morphWidthRatio + morphInputDelta, 0.55f, 1.75f);
            _heightY = resolvedSurfaceHeightY;

            float targetSep = _isSplit ? 1.55f : 0f;
            _splitSeparation = Mathf.Lerp(_splitSeparation, targetSep, 1f - Mathf.Exp(-10f * dt));

            return new RunnerStateSnapshot
            {
                DistanceZ = _distanceZ,
                LateralX = _lateralX,
                HeightY = _heightY,
                CurrentSpeed = speed,
                MorphWidthRatio = _morphWidthRatio,
                IsSplit = _isSplit,
                SplitSeparation = _splitSeparation,
                IsFeverActive = _isFeverActive
            };
        }
    }
}
