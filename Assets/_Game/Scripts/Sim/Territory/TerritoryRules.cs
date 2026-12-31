using System;

namespace RTS.Sim
{
    /// <summary>Capture and Victory Point numbers. Placeholders: the design document leaves them open.</summary>
    [Serializable]
    public sealed class TerritoryRules
    {
        public float CaptureSeconds = 20f; // also to neutralise an owned zone
        public int StartingPoints = 200;
        public float DrainSeconds = 3f; // per point taken by each owned zone
    }
}
