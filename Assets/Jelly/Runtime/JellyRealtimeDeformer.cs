using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Zero-GC GPU spring-damper jelly deformation driver.
    /// Replaces per-frame CPU vertex/normal recalculation loops with a lightweight MaterialPropertyBlock
    /// feeding JellySubsurface.shader's vertex stage, while exposing exact analytical crown offsets
    /// so CuteFaceRig eyes ride smoothly on the jelly surface without clipping.
    /// </summary>
    [ExecuteAlways]
    public class JellyRealtimeDeformer : MonoBehaviour
    {
        private static readonly int DeformParamsId = Shader.PropertyToID("_DeformParams");
        private static readonly int SqueezeParamsId = Shader.PropertyToID("_SqueezeParams");
        private static readonly int SkinStyleId = Shader.PropertyToID("_SkinStyle");

        private Mesh _baseMesh;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _prevWorldPos;
        private bool _hasPrevPos;
        private float _rollPhase;
        private float _idleTime;
        private float _lateralShear;
        private float _lateralShearVel;
        private float _forwardTilt;
        private float _forwardTiltVel;
        private float _squashBounce;
        private float _squashBounceVel;
        private float _squeezeTimer;
        private float _squeezeDuration = 0.25f;
        private float _squeezeIntensity;
        private float _wallImpactTimer;
        private float _feverGlow;
        private int _skinStyleIndex;

        public float CurrentTotalSquashY { get; private set; }
        public float CurrentLateralShear => _lateralShear;
        public float CurrentForwardTilt => _forwardTilt;
        public float CurrentSqueezeScaleX { get; private set; } = 1f;
        public float CurrentSqueezeScaleZ { get; private set; } = 1f;

        public void InitializeWithBaseMesh(Mesh baseMesh)
        {
            if (baseMesh == null) return;
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshFilter == null) return;

            _baseMesh = baseMesh;
            if (_meshFilter.sharedMesh != _baseMesh)
            {
                _meshFilter.sharedMesh = _baseMesh;
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            SetJellyTint(new Color(1.00f, 0.34f, 0.24f, 0.94f));
        }

        public void SetJellyTint(Color tint, float powerGlow = 0f)
        {
            if (_meshRenderer == null)
                _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshRenderer == null)
                return;

            Material mat = BlenderKitModelSpawner.GetOrCreateGlossyJellyMaterial(tint, powerGlow);
            if (_meshRenderer.sharedMaterial != mat)
            {
                _meshRenderer.sharedMaterial = mat;
            }
        }

        public void SetFeverAndSkinStyle(float fever01, int skinStyleIndex)
        {
            _feverGlow = Mathf.Clamp01(fever01);
            _skinStyleIndex = Mathf.Clamp(skinStyleIndex, 0, 5);
        }

        public void TriggerJellyImpulse(float strength = 0.28f)
        {
            _squashBounceVel += strength * 8.5f;
        }

        public void TriggerGateSqueeze(float intensity = 0.36f, float duration = 0.28f)
        {
            _squeezeIntensity = Mathf.Clamp(intensity, 0.1f, 0.55f);
            _squeezeDuration = Mathf.Max(0.12f, duration);
            _squeezeTimer = _squeezeDuration;
            _squashBounceVel += 3.8f;
        }

        public void TriggerWallImpact()
        {
            _wallImpactTimer = 0.26f;
            _squashBounceVel -= 7.5f;
        }

        private void LateUpdate()
        {
            if (_meshRenderer == null) _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            float dt = Application.isPlaying ? Mathf.Clamp(Time.deltaTime, 0.0005f, 0.05f) : 0.016f;
            _idleTime += dt;

            Vector3 curPos = transform.position;
            Vector3 worldVel = Vector3.zero;
            if (_hasPrevPos && Application.isPlaying)
            {
                worldVel = (curPos - _prevWorldPos) / dt;
            }
            _prevWorldPos = curPos;
            _hasPrevPos = true;

            Vector3 localVel = transform.InverseTransformDirection(worldVel);
            float forwardSpeed = Mathf.Clamp(localVel.z, -20f, 32f);
            float lateralSpeed = Mathf.Clamp(localVel.x, -16f, 16f);
            float verticalSpeed = Mathf.Clamp(localVel.y, -18f, 18f);

            _rollPhase += forwardSpeed * dt * 0.85f;

            float targetShear = Mathf.Clamp(-lateralSpeed * 0.032f, -0.26f, 0.26f);
            float shearForce = (targetShear - _lateralShear) * 160f - _lateralShearVel * 11f;
            _lateralShearVel += shearForce * dt;
            _lateralShear = Mathf.Clamp(_lateralShear + _lateralShearVel * dt, -0.32f, 0.32f);

            float targetTilt = Mathf.Clamp(forwardSpeed * 0.008f, -0.14f, 0.18f);
            float tiltForce = (targetTilt - _forwardTilt) * 120f - _forwardTiltVel * 10f;
            _forwardTiltVel += tiltForce * dt;
            _forwardTilt = Mathf.Clamp(_forwardTilt + _forwardTiltVel * dt, -0.22f, 0.22f);

            float targetSquash = Mathf.Clamp(-verticalSpeed * 0.020f, -0.24f, 0.24f);
            float squashForce = (targetSquash - _squashBounce) * 185f - _squashBounceVel * 7.4f;
            _squashBounceVel += squashForce * dt;
            _squashBounce = Mathf.Clamp(_squashBounce + _squashBounceVel * dt, -0.38f, 0.38f);

            float idleBreathing = Mathf.Sin(_idleTime * 5.2f) * 0.032f + Mathf.Cos(_idleTime * 8.4f) * 0.016f;

            float squeezeCurve = 0f;
            if (_squeezeTimer > 0f)
            {
                _squeezeTimer = Mathf.Max(0f, _squeezeTimer - dt);
                float p = 1f - (_squeezeTimer / _squeezeDuration);
                squeezeCurve = Mathf.Sin(p * Mathf.PI) * _squeezeIntensity;
            }

            float wallSquashCurve = 0f;
            if (_wallImpactTimer > 0f)
            {
                _wallImpactTimer = Mathf.Max(0f, _wallImpactTimer - dt);
                float p = 1f - (_wallImpactTimer / 0.26f);
                wallSquashCurve = Mathf.Sin(p * Mathf.PI) * 0.38f;
            }

            float totalSquashY = Mathf.Clamp(_squashBounce + idleBreathing + squeezeCurve * 0.45f - wallSquashCurve * 0.55f, -0.40f, 0.42f);
            float volumePreserveXZ = 1f - totalSquashY * 0.54f;
            float squeezeScaleX = volumePreserveXZ * (1f - squeezeCurve) * (1f + wallSquashCurve * 0.55f);
            float squeezeScaleZ = volumePreserveXZ * (1f + squeezeCurve * 0.65f) * (1f - wallSquashCurve * 0.65f);

            CurrentTotalSquashY = totalSquashY;
            CurrentSqueezeScaleX = squeezeScaleX;
            CurrentSqueezeScaleZ = squeezeScaleZ;

            float rippleAmp = Application.isPlaying ? Mathf.Lerp(0.45f, 1.15f, Mathf.InverseLerp(0f, 15f, Mathf.Abs(forwardSpeed))) : 0.4f;

            _meshRenderer.GetPropertyBlock(_mpb);
            _mpb.SetVector(DeformParamsId, new Vector4(totalSquashY, _lateralShear, _forwardTilt, _rollPhase));
            _mpb.SetVector(SqueezeParamsId, new Vector4(squeezeScaleX, squeezeScaleZ, rippleAmp, _feverGlow));
            _mpb.SetFloat(SkinStyleId, _skinStyleIndex);
            _meshRenderer.SetPropertyBlock(_mpb);
        }
    }
}
