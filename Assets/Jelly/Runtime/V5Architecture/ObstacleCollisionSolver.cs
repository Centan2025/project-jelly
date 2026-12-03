using System;
using UnityEngine;

namespace Jelly.V5
{
    public enum GatePassResult
    {
        None,
        PerfectFit,
        CleanPass,
        ScrapeImpact
    }

    /// <summary>
    /// Parkur segmenti engelleri, Perfect Fit toleransı, tek tetikli rampa ve üst kat cam durumu çözücüsü.
    /// </summary>
    public sealed class ObstacleCollisionSolver
    {
        public float PerfectFitTolerance = 0.14f;
        public float CleanPassTolerance = 0.28f;

        private bool _upperDeckGlassBroken;
        private int _lastTriggeredRampId = -1;

        public void ResetLevelState()
        {
            _upperDeckGlassBroken = false;
            _lastTriggeredRampId = -1;
        }

        public GatePassResult EvaluateShapeGate(float playerMorphWidth, float gateTargetWidth)
        {
            float delta = Mathf.Abs(playerMorphWidth - gateTargetWidth);
            if (delta <= PerfectFitTolerance) return GatePassResult.PerfectFit;
            if (delta <= CleanPassTolerance) return GatePassResult.CleanPass;
            return GatePassResult.ScrapeImpact;
        }

        /// <summary>
        /// V4.5 kuralı: her rampa yalnızca bir kez tetiklenir.
        /// </summary>
        public bool TryTriggerRampOnce(int rampSegmentId, float prevZ, float currentZ, float rampTriggerZ)
        {
            if (_lastTriggeredRampId == rampSegmentId) return false;
            if (prevZ < rampTriggerZ && currentZ >= rampTriggerZ)
            {
                _lastTriggeredRampId = rampSegmentId;
                return true;
            }
            return false;
        }

        /// <summary>
        /// V4.5 kuralı: kırılan cam üst katı bir daha yeniden etkinleştirmez.
        /// </summary>
        public void MarkUpperDeckGlassBroken()
        {
            _upperDeckGlassBroken = true;
        }

        public bool CanStandOnUpperDeck(bool segmentHasUpperDeck)
        {
            return segmentHasUpperDeck && !_upperDeckGlassBroken;
        }
    }
}
