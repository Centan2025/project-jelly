using UnityEngine;

namespace Jelly.V5
{
    /// <summary>
    /// Tek doğruluk kaynağı (Single Source of Truth) parkur geometrisi ve V4.5 rampa matematiği.
    /// Yol yüzeyi, kenar profilleri, karakter, engeller ve kamera aynı parkur koordinatlarını kullanır.
    /// </summary>
    public sealed class TrackGeometryService
    {
        public const float StandardTrackWidth = 5.0f;
        public const float HalfTrackWidth = StandardTrackWidth * 0.5f;
        public const float RampTakeoffHeight = 3.8f;
        public const float RampLandingHeight = 7.6f;

        private readonly float _curveAmplitude;
        private readonly float _curveFrequency;

        public TrackGeometryService(float curveAmplitude = 3.5f, float curveFrequency = 0.018f)
        {
            _curveAmplitude = curveAmplitude;
            _curveFrequency = curveFrequency;
        }

        /// <summary>
        /// Parkur mesafesine (z) göre yatay merkez kaymasını (X) döndürür.
        /// </summary>
        public float ComputeRoadOffset(float distanceZ)
        {
            return Mathf.Sin(distanceZ * _curveFrequency) * _curveAmplitude;
        }

        /// <summary>
        /// Parkur mesafesindeki dünya pozisyonunu ve normalize ileri teğet vektörünü hesaplar.
        /// </summary>
        public void EvaluateRoadCurve(float distanceZ, out Vector3 centerPosition, out Vector3 forwardTangent)
        {
            float x = ComputeRoadOffset(distanceZ);
            float dx = Mathf.Cos(distanceZ * _curveFrequency) * _curveAmplitude * _curveFrequency;
            centerPosition = new Vector3(x, 0f, distanceZ);
            forwardTangent = new Vector3(dx, 0f, 1f).normalized;
        }

        /// <summary>
        /// V4.5 standart 5m U-kanal rampa yüzey yüksekliği (0..1 normalize rampa ilerlemesi).
        /// Kalkış +3.8m, iniş +7.6m profiliyle matematiksel olarak tutarlıdır.
        /// </summary>
        public static float RampSurfaceHeight(float normalizedT, float targetHeight = RampTakeoffHeight)
        {
            float t = Mathf.Clamp01(normalizedT);
            // Smoothstep tabanlı kırılmasız eğim (uç noktalarda C1 sürekliliği)
            float smooth = t * t * (3f - 2f * t);
            return smooth * targetHeight;
        }

        /// <summary>
        /// V4.5 kütleden bağımsız, mesafe bazlı rampa uçuş parabolü.
        /// </summary>
        public static float RampFlightHeight(float normalizedFlightT, float startHeight = RampTakeoffHeight, float endHeight = RampLandingHeight, float apexBonus = 1.6f)
        {
            float t = Mathf.Clamp01(normalizedFlightT);
            float linear = Mathf.Lerp(startHeight, endHeight, t);
            float arc = 4f * t * (1f - t) * apexBonus;
            return linear + arc;
        }

        /// <summary>
        /// Verilen parkur (distanceZ, lateralX, heightY) koordinatını dünya uzayına çevirir.
        /// </summary>
        public Vector3 TrackToWorld(float distanceZ, float lateralX, float heightY)
        {
            EvaluateRoadCurve(distanceZ, out Vector3 center, out Vector3 forward);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float clampedX = Mathf.Clamp(lateralX, -HalfTrackWidth + 0.35f, HalfTrackWidth - 0.35f);
            return center + right * clampedX + Vector3.up * heightY;
        }
    }
}
