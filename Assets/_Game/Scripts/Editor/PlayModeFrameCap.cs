using UnityEditor;
using UnityEngine;

namespace RTS.Editor
{
    /// <summary>Caps Play Mode in the Editor so an uncapped loop doesn't run the GPU flat out.
    /// Builds are unaffected, so performance is still measured there.</summary>
    [InitializeOnLoad]
    static class PlayModeFrameCap
    {
        const int FramesPerSecond = 120;

        static int _previousVSync;
        static int _previousTarget;
        static bool _applied;

        static PlayModeFrameCap() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                _previousVSync = QualitySettings.vSyncCount;
                _previousTarget = Application.targetFrameRate;
                _applied = true;
                QualitySettings.vSyncCount = 0; // VSync would override targetFrameRate
                Application.targetFrameRate = FramesPerSecond;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode && _applied)
            {
                QualitySettings.vSyncCount = _previousVSync;
                Application.targetFrameRate = _previousTarget;
                _applied = false;
            }
        }
    }
}
