using System;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab07
{
    /// <summary>
    /// Headless measurement for a development build: `game.exe -bench BenchBefore -benchout result.json`.
    /// Loads the named scene, skips a warm-up, records 600 frames and writes average/worst frame, batches and GC bytes.
    /// </summary>
    public class BenchRun : MonoBehaviour
    {
        const int Warmup = 120, Frames = 600;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bench");
            if (at < 0 || at + 1 >= args.Length) return;
            string scene = args[at + 1];
            int outAt = Array.IndexOf(args, "-benchout");
            string path = outAt >= 0 && outAt + 1 < args.Length ? args[outAt + 1] : Path.Combine(Application.persistentDataPath, "bench.json");
            int shotAt = Array.IndexOf(args, "-benchshot");
            string shot = shotAt >= 0 && shotAt + 1 < args.Length ? args[shotAt + 1] : null;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            SceneManager.LoadScene(scene);
            var go = new GameObject("BenchRun");
            DontDestroyOnLoad(go);
            go.AddComponent<BenchRun>().outPath = path;
            go.GetComponent<BenchRun>().sceneName = scene;
            go.GetComponent<BenchRun>().shotPath = shot;
        }

        public string outPath, sceneName, shotPath;
        readonly float[] ms = new float[Frames];
        readonly long[] gc = new long[Frames];
        readonly int[] batches = new int[Frames];
        readonly bool[] collected = new bool[Frames];
        readonly float[] mainMs = new float[Frames], renderMs = new float[Frames];
        ProfilerRecorder mainThread, renderThread;
        int frame, lastCollections;

        void OnEnable()
        {
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
            renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Render Thread Frame Time");
        }

        void OnDisable() { mainThread.Dispose(); renderThread.Dispose(); }

        void Update()
        {
            var stats = FrameStats.Instance;
            if (!stats) return;
            int n = frame++ - Warmup;
            int collections = GC.CollectionCount(0);
            if (n >= 0 && n < Frames)
            {
                ms[n] = Time.unscaledDeltaTime * 1000f;
                gc[n] = stats.GcBytes;
                batches[n] = stats.Batches;
                collected[n] = collections != lastCollections;
                mainMs[n] = mainThread.Valid ? mainThread.LastValue / 1e6f : 0f;
                renderMs[n] = renderThread.Valid ? renderThread.LastValue / 1e6f : 0f;
            }
            lastCollections = collections;
            if (n == Frames / 2 && !string.IsNullOrEmpty(shotPath)) ScreenCapture.CaptureScreenshot(shotPath);   // HUD with FrameStats, from the build
            if (n >= Frames) Finish();
        }

        void Finish()
        {
            float sum = 0, worst = 0; int worstAt = 0, collects = 0; long gcSum = 0, gcMax = 0; long batchSum = 0; int gcFrames = 0;
            for (int i = 0; i < Frames; i++)
            {
                sum += ms[i]; batchSum += batches[i]; gcSum += gc[i];
                if (ms[i] > worst) { worst = ms[i]; worstAt = i; }
                if (gc[i] > gcMax) gcMax = gc[i];
                if (gc[i] > 0) gcFrames++;
                if (collected[i]) collects++;
            }
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.AppendFormat("  \"scene\": \"{0}\",\n  \"development\": {1},\n  \"frames\": {2},\n", sceneName, Debug.isDebugBuild ? "true" : "false", Frames);
            sb.AppendFormat("  \"avgMs\": {0:0.00},\n  \"worstMs\": {1:0.00},\n  \"worstIndex\": {2},\n  \"worstGcBytes\": {3},\n  \"worstHadCollect\": {4},\n  \"worstMainThreadMs\": {5:0.00},\n  \"worstRenderThreadMs\": {6:0.00},\n", sum / Frames, worst, worstAt, gc[worstAt], collected[worstAt] ? "true" : "false", mainMs[worstAt], renderMs[worstAt]);
            sb.AppendFormat("  \"batchesAvg\": {0:0.0},\n  \"gcBytesPerFrameAvg\": {1:0.0},\n  \"gcBytesMax\": {2},\n  \"framesWithGc\": {3},\n  \"gcCollects\": {4}\n}}\n", batchSum / (float)Frames, gcSum / (float)Frames, gcMax, gcFrames, collects);
            File.WriteAllText(outPath, sb.ToString());
            Application.Quit();
            enabled = false;
        }
    }
}
