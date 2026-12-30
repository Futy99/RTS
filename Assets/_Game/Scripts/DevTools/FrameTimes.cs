using UnityEngine;

namespace RTS.DevTools
{
    /// <summary>CPU and GPU work per frame, which stays meaningful when the frame rate is capped.</summary>
    public sealed class FrameTimes
    {
        readonly FrameTiming[] _latest = new FrameTiming[1];

        public readonly SampleWindow Cpu = new SampleWindow();
        public readonly SampleWindow Gpu = new SampleWindow();

        public void Sample(float time)
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _latest) == 0) return;
            Cpu.Add(time, (float)_latest[0].cpuMainThreadFrameTime);
            Gpu.Add(time, (float)_latest[0].gpuFrameTime);
        }

        public void Clear()
        {
            Cpu.Clear();
            Gpu.Clear();
        }
    }
}
