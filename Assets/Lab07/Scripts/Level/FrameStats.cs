using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace Lab07
{
    /// <summary>
    /// Frame time, batches and GC bytes on the HUD of a development build. Each line is a ProfilerRecorder
    /// reading a counter the Profiler already tracks. The names must be spelled exactly (a typo reads 0, no error);
    /// "GC Allocated In Frame" exists only in the Editor and Development Builds.
    /// </summary>
    public class FrameStats : MonoBehaviour
    {
        public static FrameStats Instance { get; private set; }

        public TMP_Text label;
        public float refresh = .25f;   // four labels a second, so the overlay is not the allocation it measures

        ProfilerRecorder batches, gcAlloc;
        float timer, frameSum;
        int frames;

        public float FrameMs { get; private set; }
        public int Batches => batches.Valid ? (int)batches.LastValue : 0;
        public long GcBytes => gcAlloc.Valid ? gcAlloc.LastValue : 0;

        void OnEnable()
        {
            Instance = this;
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            batches.Dispose();
            gcAlloc.Dispose();
        }

        void Update()
        {
            frameSum += Time.unscaledDeltaTime;
            frames++;
            timer += Time.unscaledDeltaTime;
            if (timer < refresh) return;

            FrameMs = frameSum / frames * 1000f;
            if (label) label.SetText("FRAME {0:1} ms\nBATCHES {1}\nGC {2} B", FrameMs, Batches, (float)GcBytes);
            timer = 0f; frameSum = 0f; frames = 0;
        }
    }
}
