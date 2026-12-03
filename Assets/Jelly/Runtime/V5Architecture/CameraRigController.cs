using UnityEngine;

namespace Jelly.V5
{
    /// <summary>
    /// V4.2 / V4.3 kompozisyon kilitli takip kamerası.
    /// Mutlak yerel yol teğeti takibi, 29 derece sabit aşağı bakış, sıfır roll,
    /// sınırlı geri mesafe (6.45m .. 8.10m) ve ekran oranına bağlı FOV (54..62).
    /// </summary>
    public sealed class CameraRigController
    {
        private const float BaseBackDistance = 6.45f;
        private const float MaxSplitExtraDistance = 1.65f;
        private const float BaseHeightOffset = 4.65f;
        private const float PitchDegrees = 29.0f;
        private const float MaxForwardYawCorrectionDeg = 8.0f;
        private const float MaxLateralLag = 0.35f;
        private const float MaxVerticalLag = 0.50f;

        private readonly TrackGeometryService _track;
        private float _smoothedSplitFactor;
        private float _smoothedLateralX;
        private float _smoothedHeightY;

        public CameraRigController(TrackGeometryService track)
        {
            _track = track;
        }

        public void SnapToRunner(in RunnerStateSnapshot state)
        {
            _smoothedSplitFactor = state.IsSplit ? 1f : 0f;
            _smoothedLateralX = state.LateralX;
            _smoothedHeightY = state.HeightY;
        }

        public void UpdateCamera(Camera cam, in RunnerStateSnapshot state, float dt)
        {
            if (cam == null) return;

            float expSmooth = 1f - Mathf.Exp(-8.5f * dt);
            _smoothedSplitFactor = Mathf.Lerp(_smoothedSplitFactor, state.IsSplit ? 1f : 0f, expSmooth);

            _smoothedLateralX = Mathf.Lerp(_smoothedLateralX, state.LateralX, expSmooth);
            _smoothedLateralX = Mathf.Clamp(_smoothedLateralX, state.LateralX - MaxLateralLag, state.LateralX + MaxLateralLag);

            _smoothedHeightY = Mathf.Lerp(_smoothedHeightY, state.HeightY, expSmooth);
            _smoothedHeightY = Mathf.Clamp(_smoothedHeightY, state.HeightY - MaxVerticalLag, state.HeightY + MaxVerticalLag);

            _track.EvaluateRoadCurve(state.DistanceZ, out Vector3 roadCenter, out Vector3 roadForward);
            Vector3 roadRight = Vector3.Cross(Vector3.up, roadForward).normalized;

            float backDist = BaseBackDistance + (_smoothedSplitFactor * MaxSplitExtraDistance);
            Vector3 anchorPos = roadCenter + roadRight * (_smoothedLateralX * 0.55f) + Vector3.up * _smoothedHeightY;
            Vector3 desiredCamPos = anchorPos - roadForward * backDist + Vector3.up * BaseHeightOffset;

            // Sınırlı ileri yön düzeltmesi (en çok 8 derece) ve sıfır roll
            float roadYaw = Mathf.Atan2(roadForward.x, roadForward.z) * Mathf.Rad2Deg;
            float clampedYaw = Mathf.Clamp(roadYaw, -MaxForwardYawCorrectionDeg, MaxForwardYawCorrectionDeg);

            cam.transform.position = desiredCamPos;
            cam.transform.rotation = Quaternion.Euler(PitchDegrees, clampedYaw, 0f);

            // FOV yalnızca ekran oranına bağlı (9:16 = 0.5625 -> 56°, 9:20 = 0.45 -> 62°)
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float tAspect = Mathf.InverseLerp(0.45f, 0.62f, aspect);
            cam.fieldOfView = Mathf.Lerp(62f, 54f, tAspect);
        }
    }
}
