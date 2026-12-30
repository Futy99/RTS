using System;
using UnityEngine;

namespace RTS.App
{
    /// <summary>Caps player builds, benchmark runs included, so an uncapped loop doesn't run the GPU flat out.
    /// Start the player with -uncapped to measure without the limit. The Editor has its own cap.</summary>
    static class PlayerFrameCap
    {
        const int FramesPerSecond = 120;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (Application.isEditor) return;
            var uncapped = Array.IndexOf(Environment.GetCommandLineArgs(), "-uncapped") >= 0;
            QualitySettings.vSyncCount = 0; // VSync would override targetFrameRate
            Application.targetFrameRate = uncapped ? -1 : FramesPerSecond;
        }
    }
}
