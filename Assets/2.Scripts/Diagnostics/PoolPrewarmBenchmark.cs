using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

[Serializable]
public sealed class PoolBenchmarkPhaseResult
{
    public string phase;
    public int iterations;
    public int burstSize;
    public double averageMainThreadMs;
    public double p95MainThreadMs;
    public long averageGcBytesPerFrame;
    public long peakGcBytesPerFrame;
    public double firstBurstSpawnMs;
    public double averageSpawnMs;
    public double p95SpawnMs;
    public int instantiateCountDuringMeasurement;
    public int reusedCountDuringMeasurement;
}

[Serializable]
public sealed class PoolBenchmarkReport
{
    public string generatedAtUtc;
    public string unityVersion;
    public string platform;
    public PoolBenchmarkPhaseResult withoutPrewarm;
    public PoolBenchmarkPhaseResult withPrewarm;
}

/// <summary>
/// 동일한 방사형 burst를 풀 예열 전/후로 실행하고 Profiler raw, JSON, Game View 캡처를 남긴다.
/// 전/후 모두 같은 프리팹·burst 크기·반복 횟수·프레임 순서를 사용한다.
/// </summary>
public sealed class PoolPrewarmBenchmark : MonoBehaviour
{
    private static readonly ProfilerMarker SpawnBurstMarker =
        new ProfilerMarker(ProfilerCategory.Scripts, "PoolBenchmark.SpawnBurst");

    [SerializeField] private bool autoRun = true;
    [SerializeField, Min(1)] private int iterations = 30;
    [SerializeField, Range(1, 256)] private int burstSize = 200;
    [SerializeField] private bool writeArtifacts = true;

    private readonly List<GameObject> activeInstances = new List<GameObject>(256);
    private GameObject benchmarkPrefab;
    private GameObject benchmarkCamera;
    private Texture2D benchmarkTexture;
    private Sprite benchmarkSprite;
    private PoolBenchmarkPhaseResult displayedResult;
    private string currentPhase = "Ready";
    private bool isRunning;

    public bool IsComplete { get; private set; }
    public PoolBenchmarkReport Report { get; private set; }

    private IEnumerator Start()
    {
        if (autoRun)
        {
            yield return RunBenchmark();
        }
    }

    public void ConfigureForTest(int testIterations, int testBurstSize)
    {
        Configure(testIterations, testBurstSize, false);
    }

    public void Configure(int benchmarkIterations, int benchmarkBurstSize, bool shouldWriteArtifacts)
    {
        autoRun = false;
        writeArtifacts = shouldWriteArtifacts;
        iterations = Mathf.Max(1, benchmarkIterations);
        burstSize = Mathf.Clamp(benchmarkBurstSize, 1, 256);
    }

    [ContextMenu("Run Pool Prewarm Benchmark")]
    public void RunFromContextMenu()
    {
        if (!isRunning)
        {
            StartCoroutine(RunBenchmark());
        }
    }

    public IEnumerator RunBenchmark()
    {
        if (isRunning)
        {
            yield break;
        }

        isRunning = true;
        IsComplete = false;
        benchmarkPrefab = new GameObject("PoolBenchmarkProjectilePrefab");
        CreateBenchmarkVisual();
        EnsureBenchmarkCamera();

        string artifactDirectory = GetArtifactDirectory();
        if (writeArtifacts)
        {
            Directory.CreateDirectory(artifactDirectory);
        }

        PoolBenchmarkPhaseResult cold = null;
        yield return RunPhase(
            "without-prewarm",
            false,
            artifactDirectory,
            result => cold = result);

        GameObjectPool.ClearInactive();
        yield return null;
        yield return null;

        PoolBenchmarkPhaseResult warm = null;
        yield return RunPhase(
            "with-prewarm",
            true,
            artifactDirectory,
            result => warm = result);

        Report = new PoolBenchmarkReport
        {
            generatedAtUtc = DateTime.UtcNow.ToString("O"),
            unityVersion = Application.unityVersion,
            platform = Application.platform.ToString(),
            withoutPrewarm = cold,
            withPrewarm = warm
        };

        if (writeArtifacts && !Application.isBatchMode)
        {
            // Repaint both results after their first pass has populated Unity's
            // dynamic font atlas.
            yield return CaptureProofFrame("without-prewarm", cold, artifactDirectory);
            GameObjectPool.ClearInactive();
            yield return null;
            yield return null;
            yield return CaptureProofFrame("with-prewarm", warm, artifactDirectory);
            displayedResult = warm;
            currentPhase = "with-prewarm";
        }

        if (writeArtifacts)
        {
            File.WriteAllText(
                Path.Combine(artifactDirectory, "pool-prewarm-results.json"),
                JsonUtility.ToJson(Report, true));
        }

        GameObjectPool.ClearInactive();
        Destroy(benchmarkPrefab);
        if (benchmarkCamera != null) Destroy(benchmarkCamera);
        if (benchmarkSprite != null) Destroy(benchmarkSprite);
        if (benchmarkTexture != null) Destroy(benchmarkTexture);
        benchmarkPrefab = null;
        currentPhase = "Complete";
        isRunning = false;
        IsComplete = true;
    }

    private IEnumerator RunPhase(
        string phase,
        bool prewarm,
        string artifactDirectory,
        Action<PoolBenchmarkPhaseResult> completed)
    {
        currentPhase = phase;
        GameObjectPool.ClearInactive();
        yield return null;

        if (prewarm)
        {
            GameObjectPool.Prewarm(benchmarkPrefab, burstSize);
        }

        // Finish deferred cleanup from the previous phase before opening the next
        // measurement window. Without this isolation, the cold phase's destroyed
        // objects can make a later warm frame pay unrelated unload/GC work.
        yield return Resources.UnloadUnusedAssets();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // Prewarm and deferred Destroy work must finish before the measured window.
        // Otherwise the warm phase incorrectly includes the preparation cost that
        // is intentionally paid during loading, not while the pattern is firing.
        for (int frame = 0; frame < 3; frame++)
        {
            yield return null;
        }

        GameObjectPool.ResetStatistics();
        string profilerPath = Path.Combine(artifactDirectory, phase + ".raw");
        if (writeArtifacts)
        {
            Profiler.logFile = profilerPath;
            Profiler.enableBinaryLog = true;
            Profiler.enabled = true;

            // Binary logging allocates its buffers asynchronously in the Editor.
            // Keep that one-time setup outside the combat measurement window so a
            // logger initialization frame cannot distort either phase.
            for (int frame = 0; frame < 3; frame++)
            {
                yield return null;
            }
        }

        var mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", iterations * 2 + 8);
        var gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", iterations * 2 + 8);
        var mainThreadSamples = new List<long>(iterations * 2);
        var gcSamples = new List<long>(iterations * 2);
        var spawnSamples = new List<double>(iterations);

        yield return null;
        for (int iteration = 0; iteration < iterations; iteration++)
        {
            spawnSamples.Add(MeasureSpawnBurst());
            yield return null;
            RecordLastValue(mainThreadRecorder, mainThreadSamples);
            RecordLastValue(gcRecorder, gcSamples);

            DespawnBurst();
            yield return null;
            RecordLastValue(mainThreadRecorder, mainThreadSamples);
            RecordLastValue(gcRecorder, gcSamples);
        }

        mainThreadRecorder.Dispose();
        gcRecorder.Dispose();

        if (writeArtifacts)
        {
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = string.Empty;
        }

        var result = new PoolBenchmarkPhaseResult
        {
            phase = phase,
            iterations = iterations,
            burstSize = burstSize,
            averageMainThreadMs = NanosecondsToMilliseconds(Average(mainThreadSamples)),
            p95MainThreadMs = NanosecondsToMilliseconds(Percentile95(mainThreadSamples)),
            averageGcBytesPerFrame = Average(gcSamples),
            peakGcBytesPerFrame = Max(gcSamples),
            firstBurstSpawnMs = spawnSamples.Count > 0 ? spawnSamples[0] : 0d,
            averageSpawnMs = Average(spawnSamples),
            p95SpawnMs = Percentile95(spawnSamples),
            instantiateCountDuringMeasurement = GameObjectPool.InstantiatedCount,
            reusedCountDuringMeasurement = GameObjectPool.ReusedCount
        };
        completed(result);
        displayedResult = result;

        if (writeArtifacts && !Application.isBatchMode)
        {
            yield return CaptureProofFrame(phase, result, artifactDirectory);
        }
    }

    private IEnumerator CaptureProofFrame(
        string phase,
        PoolBenchmarkPhaseResult result,
        string artifactDirectory)
    {
        displayedResult = result;
        currentPhase = phase;
        string screenshotPath = Path.Combine(artifactDirectory, phase + ".png");
        if (File.Exists(screenshotPath))
        {
            File.Delete(screenshotPath);
        }

        yield return null;
        yield return null;
        SpawnCaptureBurst();
        Camera captureCamera = benchmarkCamera != null
            ? benchmarkCamera.GetComponent<Camera>()
            : Camera.main;
        if (captureCamera != null)
        {
            captureCamera.Render();
        }
        yield return null;
        ScreenCapture.CaptureScreenshot(screenshotPath);
        // The PNG encoder is asynchronous in the Editor. Keep the proof objects
        // alive long enough for the queued capture to consume a fully rendered frame.
        for (int frame = 0; frame < 60; frame++)
        {
            yield return null;
        }

        DespawnBurst();
    }

    private void SpawnBurst()
    {
        activeInstances.Clear();
        for (int i = 0; i < burstSize; i++)
        {
            activeInstances.Add(GameObjectPool.Spawn(benchmarkPrefab, GetPatternPosition(i), Quaternion.identity));
        }
    }

    private void SpawnCaptureBurst()
    {
        activeInstances.Clear();
        for (int i = 0; i < burstSize; i++)
        {
            var instance = new GameObject("PoolBenchmarkCaptureProjectile");
            instance.transform.position = GetPatternPosition(i);
            SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
            renderer.sprite = benchmarkSprite;
            renderer.color = new Color(0.31f, 0.86f, 1f, 1f);
            renderer.sortingOrder = 100;
            activeInstances.Add(instance);
        }
    }

    private Vector3 GetPatternPosition(int index)
    {
        int ringIndex = index % 5;
        float angle = (index / 5) * (Mathf.PI * 10f / burstSize) + ringIndex * 0.15f;
        float radius = 1.2f + ringIndex * 0.65f;
        return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
    }

    private double MeasureSpawnBurst()
    {
        long startedAt = System.Diagnostics.Stopwatch.GetTimestamp();
        using (SpawnBurstMarker.Auto())
        {
            SpawnBurst();
        }

        long elapsedTicks = System.Diagnostics.Stopwatch.GetTimestamp() - startedAt;
        return elapsedTicks * 1000d / System.Diagnostics.Stopwatch.Frequency;
    }

    private void DespawnBurst()
    {
        for (int i = 0; i < activeInstances.Count; i++)
        {
            GameObjectPool.Despawn(activeInstances[i]);
        }
        activeInstances.Clear();
    }

    private void OnGUI()
    {
        var boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            alignment = TextAnchor.UpperCenter
        };
        boxStyle.normal.textColor = Color.white;
        var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        labelStyle.normal.textColor = Color.white;

        GUI.Box(new Rect(20f, 20f, 620f, 210f), "Object Pool Prewarm Profiler Benchmark", boxStyle);
        GUI.Label(new Rect(40f, 58f, 580f, 28f), $"Phase: {currentPhase}", labelStyle);
        GUI.Label(new Rect(40f, 88f, 580f, 28f), $"Same pattern: {iterations} iterations x {burstSize} simultaneous projectiles", labelStyle);
        int instantiateCount = displayedResult != null
            ? displayedResult.instantiateCountDuringMeasurement
            : GameObjectPool.InstantiatedCount;
        int reusedCount = displayedResult != null
            ? displayedResult.reusedCountDuringMeasurement
            : GameObjectPool.ReusedCount;
        GUI.Label(new Rect(40f, 118f, 580f, 28f), $"Measured Instantiate: {instantiateCount} / Reused: {reusedCount}", labelStyle);
        if (displayedResult != null)
        {
            GUI.Label(new Rect(40f, 148f, 580f, 28f),
                $"First burst spawn {displayedResult.firstBurstSpawnMs:F3} ms / Avg {displayedResult.averageSpawnMs:F3} ms",
                labelStyle);
            GUI.Label(new Rect(40f, 178f, 580f, 28f),
                $"Main Thread avg {displayedResult.averageMainThreadMs:F3} ms / P95 {displayedResult.p95MainThreadMs:F3} ms  |  GC avg {displayedResult.averageGcBytesPerFrame:N0} B",
                labelStyle);
        }
        else if (Report != null)
        {
            GUI.Label(new Rect(40f, 148f, 580f, 28f),
                $"P95 main thread  cold {Report.withoutPrewarm.p95MainThreadMs:F3} ms  |  warm {Report.withPrewarm.p95MainThreadMs:F3} ms",
                labelStyle);
        }
    }

    private static string GetArtifactDirectory()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "ProfilerCaptures"));
    }

    private void CreateBenchmarkVisual()
    {
        const int size = 16;
        benchmarkTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            name = "PoolBenchmarkProjectileTexture"
        };

        var pixels = new Color32[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                byte alpha = distance <= size * 0.48f ? (byte)255 : (byte)0;
                pixels[y * size + x] = new Color32(80, 220, 255, alpha);
            }
        }

        benchmarkTexture.SetPixels32(pixels);
        benchmarkTexture.Apply();
        benchmarkSprite = Sprite.Create(
            benchmarkTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
        benchmarkPrefab.AddComponent<SpriteRenderer>().sprite = benchmarkSprite;
    }

    private void EnsureBenchmarkCamera()
    {
        if (Camera.main != null)
        {
            return;
        }

        benchmarkCamera = new GameObject("PoolBenchmarkCamera");
        benchmarkCamera.tag = "MainCamera";
        Camera cameraComponent = benchmarkCamera.AddComponent<Camera>();
        cameraComponent.orthographic = true;
        cameraComponent.orthographicSize = 5.2f;
        cameraComponent.clearFlags = CameraClearFlags.SolidColor;
        cameraComponent.backgroundColor = new Color(0.015f, 0.02f, 0.04f, 1f);
        benchmarkCamera.transform.position = new Vector3(0f, 0f, -10f);
    }

    private static void RecordLastValue(ProfilerRecorder recorder, List<long> samples)
    {
        if (recorder.Valid)
        {
            samples.Add(recorder.LastValue);
        }
    }

    private static long Average(List<long> samples)
    {
        if (samples.Count == 0) return 0;
        long total = 0;
        for (int i = 0; i < samples.Count; i++) total += samples[i];
        return total / samples.Count;
    }

    private static long Max(List<long> samples)
    {
        long max = 0;
        for (int i = 0; i < samples.Count; i++) max = Math.Max(max, samples[i]);
        return max;
    }

    private static long Percentile95(List<long> samples)
    {
        if (samples.Count == 0) return 0;
        samples.Sort();
        int index = Mathf.Clamp(Mathf.CeilToInt(samples.Count * 0.95f) - 1, 0, samples.Count - 1);
        return samples[index];
    }

    private static double Average(List<double> samples)
    {
        if (samples.Count == 0) return 0d;
        double total = 0d;
        for (int i = 0; i < samples.Count; i++) total += samples[i];
        return total / samples.Count;
    }

    private static double Percentile95(List<double> samples)
    {
        if (samples.Count == 0) return 0d;
        samples.Sort();
        int index = Mathf.Clamp(Mathf.CeilToInt(samples.Count * 0.95f) - 1, 0, samples.Count - 1);
        return samples[index];
    }

    private static double NanosecondsToMilliseconds(long nanoseconds)
    {
        return nanoseconds / 1_000_000d;
    }
}
