using System;
using System.Collections.Generic;

namespace RTS.DevTools
{
    /// <summary>Durations from the last 60 seconds.</summary>
    public sealed class SampleWindow
    {
        const float Seconds = 60f;

        readonly Queue<(float time, float value)> _samples = new Queue<(float, float)>();
        float[] _sorted = new float[1024];

        public int Count => _samples.Count;

        public void Add(float time, float value)
        {
            _samples.Enqueue((time, value));
            while (_samples.Peek().time < time - Seconds) _samples.Dequeue();
        }

        public void Clear() => _samples.Clear();

        /// <summary>The value that the given fraction of samples don't exceed; 0 without samples.</summary>
        public float Percentile(float fraction)
        {
            if (_samples.Count == 0) return 0f;
            if (_sorted.Length < _samples.Count) _sorted = new float[_samples.Count * 2];
            var count = 0;
            foreach (var sample in _samples) _sorted[count++] = sample.value;
            Array.Sort(_sorted, 0, count);
            return _sorted[Math.Clamp((int)Math.Ceiling(fraction * count) - 1, 0, count - 1)];
        }
    }
}
