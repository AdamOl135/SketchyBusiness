using Scrubble.Core;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// A development aid: launch the player with <c>-perflog</c> and every few seconds it writes the average frame rate, the worst
    /// frame and Unity's CPU and GPU frame times to the player log, so a change can be judged by numbers instead of by eye.
    /// It also lifts the frame cap while measuring. Does nothing without the flag. (GPU times need "Frame Timing Stats" in the player settings.)
    /// </summary>
    public sealed class PerfLog : MonoBehaviour
    {
        [SerializeField] private float windowSeconds = 3f;

        private readonly FrameTiming[] timings = new FrameTiming[1];
        private float windowStart;
        private int frames;
        private float worstFrame;

        private void Awake()
        {
            if (!CommandLineArgs.Has("-perflog"))
                enabled = false;
        }

        private void Start()
        {
            // Measure what the machine can do: no vsync and no frame cap (the Settings slider stops at 240).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        private void Update()
        {
            frames++;
            worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
            float elapsed = Time.unscaledTime - windowStart;
            if (elapsed < windowSeconds)
                return;

            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings(1, timings);
            double cpu = count > 0 ? timings[0].cpuFrameTime : -1d;
            double gpu = count > 0 ? timings[0].gpuFrameTime : -1d;
            Debug.Log($"[perf] {Screen.width}x{Screen.height} fps={frames / elapsed:0} avg={elapsed / frames * 1000f:0.00}ms worst={worstFrame * 1000f:0.0}ms cpu={cpu:0.00}ms gpu={gpu:0.00}ms");

            windowStart = Time.unscaledTime;
            frames = 0;
            worstFrame = 0f;
        }
    }
}
