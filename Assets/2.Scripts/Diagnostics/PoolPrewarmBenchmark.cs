using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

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

    [Header("Game View proof")]
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite bossSprite;
    [SerializeField] private Sprite playerSprite;

    private readonly List<GameObject> activeInstances = new List<GameObject>(256);
    private GameObject benchmarkPrefab;
    private GameObject benchmarkCamera;
    private GameObject captureBackground;
    private GameObject captureBoss;
    private GameObject capturePlayer;
    private Texture2D benchmarkTexture;
    private Sprite benchmarkSprite;
    private bool ownsBenchmarkSprite;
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
        CreateCaptureEnvironment();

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
        LogComparison(cold, warm);

        if (writeArtifacts && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
        {
            // Repaint both results after their first pass has populated Unity's
            // dynamic font atlas.
            yield return CaptureProofFrames(cold, warm, artifactDirectory);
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
        if (captureBackground != null) Destroy(captureBackground);
        if (captureBoss != null) Destroy(captureBoss);
        if (capturePlayer != null) Destroy(capturePlayer);
        if (ownsBenchmarkSprite && benchmarkSprite != null) Destroy(benchmarkSprite);
        if (benchmarkTexture != null) Destroy(benchmarkTexture);
        benchmarkPrefab = null;
        isRunning = false;
        IsComplete = true;
    }

    private IEnumerator RunPhase(
        string phase,
        bool prewarm,
        string artifactDirectory,
        Action<PoolBenchmarkPhaseResult> completed)
    {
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
        LogPhaseResult(result);
    }

    private IEnumerator CaptureProofFrames(
        PoolBenchmarkPhaseResult cold,
        PoolBenchmarkPhaseResult warm,
        string artifactDirectory)
    {
        string coldPath = Path.Combine(artifactDirectory, "without-prewarm.png");
        string warmPath = Path.Combine(artifactDirectory, "with-prewarm.png");
        if (File.Exists(coldPath)) File.Delete(coldPath);
        if (File.Exists(warmPath)) File.Delete(warmPath);

        yield return null;
        yield return null;
        SetCaptureEnvironmentActive(false);
        const float halfFrameOffset = 9.244444f;
        List<GameObject> frameEnvironment = CreateFrameEnvironment(-halfFrameOffset);
        frameEnvironment.AddRange(CreateFrameEnvironment(halfFrameOffset));
        SpawnCaptureBurst(-halfFrameOffset, true);
        SpawnCaptureBurst(halfFrameOffset, false);
        GameObject coldDebugText = CreateCaptureDebugText("without-prewarm", cold, -halfFrameOffset);
        GameObject warmDebugText = CreateCaptureDebugText("with-prewarm", warm, halfFrameOffset);
        yield return null;
        Camera captureCamera = benchmarkCamera != null
            ? benchmarkCamera.GetComponent<Camera>()
            : Camera.main;
        if (captureCamera != null)
        {
            WriteCameraFrames(
                captureCamera,
                coldPath,
                warmPath);
        }

        if (coldDebugText != null) Destroy(coldDebugText);
        if (warmDebugText != null) Destroy(warmDebugText);
        for (int i = 0; i < frameEnvironment.Count; i++) Destroy(frameEnvironment[i]);
        DespawnBurst();
        yield return null;
    }

    private GameObject CreateCaptureDebugText(
        string phase,
        PoolBenchmarkPhaseResult result,
        float horizontalOffset)
    {
        var textObject = new GameObject("PoolBenchmarkDebugText");
        textObject.transform.position = new Vector3(-8.9f + horizontalOffset, 4.75f, -1f);
        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.anchor = TextAnchor.UpperLeft;
        textMesh.alignment = TextAlignment.Left;
        textMesh.fontSize = 48;
        textMesh.characterSize = 0.06f;
        textMesh.lineSpacing = 1.05f;
        textMesh.color = Color.white;
        textMesh.text = BuildCaptureDebugText(phase, result);
        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        renderer.sortingOrder = 1000;
        return textObject;
    }

    private string BuildCaptureDebugText(string phase, PoolBenchmarkPhaseResult result)
    {
        string header = phase == "without-prewarm"
            ? "[PoolBenchmark] BEFORE"
            : "[PoolBenchmark] AFTER";
        if (phase == "without-prewarm" || Report == null)
        {
            return header + "\n" +
                   $"Instantiate: {result.instantiateCountDuringMeasurement}\n" +
                   $"First Burst: {result.firstBurstSpawnMs:F3} ms";
        }

        double instantiateReduction = ReductionPercent(
            Report.withoutPrewarm.instantiateCountDuringMeasurement,
            Report.withPrewarm.instantiateCountDuringMeasurement);
        double firstBurstReduction = ReductionPercent(
            Report.withoutPrewarm.firstBurstSpawnMs,
            Report.withPrewarm.firstBurstSpawnMs);
        return header + "\n" +
               $"Instantiate: {result.instantiateCountDuringMeasurement} (-{instantiateReduction:F1}%)\n" +
               $"First Burst: {result.firstBurstSpawnMs:F3} ms (-{firstBurstReduction:F1}%)";
    }

    private static void WriteCameraFrames(
        Camera cameraComponent,
        string coldPath,
        string warmPath)
    {
        const int frameWidth = 1920;
        const int combinedWidth = frameWidth * 2;
        const int height = 1080;
        var renderTexture = new RenderTexture(combinedWidth, height, 24, RenderTextureFormat.ARGB32);
        var combinedScreenshot = new Texture2D(combinedWidth, height, TextureFormat.RGB24, false);
        var coldScreenshot = new Texture2D(frameWidth, height, TextureFormat.RGB24, false);
        var warmScreenshot = new Texture2D(frameWidth, height, TextureFormat.RGB24, false);
        RenderTexture previousActive = RenderTexture.active;
        RenderTexture previousTarget = cameraComponent.targetTexture;
        float previousAspect = cameraComponent.aspect;

        try
        {
            cameraComponent.orthographic = true;
            cameraComponent.orthographicSize = 5.2f;
            cameraComponent.clearFlags = CameraClearFlags.SolidColor;
            cameraComponent.backgroundColor = Color.black;
            cameraComponent.transform.position = new Vector3(0f, 0f, -10f);
            cameraComponent.transform.rotation = Quaternion.identity;
            cameraComponent.aspect = (float)combinedWidth / height;
            cameraComponent.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            cameraComponent.Render();
            RenderTexture.active = renderTexture;
            combinedScreenshot.ReadPixels(new Rect(0f, 0f, combinedWidth, height), 0, 0);
            combinedScreenshot.Apply();

            coldScreenshot.SetPixels(combinedScreenshot.GetPixels(0, 0, frameWidth, height));
            coldScreenshot.Apply();
            File.WriteAllBytes(coldPath, coldScreenshot.EncodeToPNG());
            warmScreenshot.SetPixels(combinedScreenshot.GetPixels(frameWidth, 0, frameWidth, height));
            warmScreenshot.Apply();
            File.WriteAllBytes(warmPath, warmScreenshot.EncodeToPNG());
        }
        finally
        {
            cameraComponent.targetTexture = previousTarget;
            cameraComponent.aspect = previousAspect;
            RenderTexture.active = previousActive;
            renderTexture.Release();
            Destroy(renderTexture);
            Destroy(combinedScreenshot);
            Destroy(coldScreenshot);
            Destroy(warmScreenshot);
        }
    }

    private void SpawnBurst()
    {
        activeInstances.Clear();
        for (int i = 0; i < burstSize; i++)
        {
            activeInstances.Add(GameObjectPool.Spawn(benchmarkPrefab, GetPatternPosition(i), Quaternion.identity));
        }
    }

    private void SpawnCaptureBurst(float horizontalOffset, bool clearExisting)
    {
        if (clearExisting) activeInstances.Clear();
        for (int i = 0; i < burstSize; i++)
        {
            var instance = new GameObject("PoolBenchmarkCaptureProjectile");
            Vector3 position = GetPatternPosition(i);
            position.x += horizontalOffset;
            instance.transform.position = position;
            SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
            renderer.sprite = benchmarkSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 100;
            activeInstances.Add(instance);
        }
    }

    private Vector3 GetPatternPosition(int index)
    {
        int ringIndex = index % 5;
        float angle = (index / 5) * (Mathf.PI * 10f / burstSize) + ringIndex * 0.15f;
        float radius = 0.9f + ringIndex * 0.72f;
        Vector2 origin = new Vector2(0f, 2.1f);
        return new Vector3(
            origin.x + Mathf.Cos(angle) * radius,
            origin.y + Mathf.Sin(angle) * radius,
            0f);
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

    private static string GetPhaseLabel(string phase)
    {
        if (phase == "without-prewarm") return "COLD / no prewarm";
        if (phase == "with-prewarm") return "WARM / prewarm enabled";
        return phase.ToUpperInvariant();
    }

    private static double ReductionPercent(double before, double after)
    {
        if (before <= 0d) return 0d;
        return Math.Max(0d, (before - after) / before * 100d);
    }

    private void LogPhaseResult(PoolBenchmarkPhaseResult result)
    {
        Debug.Log(
            $"[PoolBenchmark] {GetPhaseLabel(result.phase)} | " +
            $"workload={result.burstSize}x{result.iterations} | " +
            $"instantiate={result.instantiateCountDuringMeasurement} | reused={result.reusedCountDuringMeasurement} | " +
            $"first={result.firstBurstSpawnMs:F3}ms");
    }

    private static void LogComparison(PoolBenchmarkPhaseResult cold, PoolBenchmarkPhaseResult warm)
    {
        Debug.Log(
            $"[PoolBenchmark] RESULT | same workload={cold.burstSize}x{cold.iterations} | " +
            $"instantiate {cold.instantiateCountDuringMeasurement}->{warm.instantiateCountDuringMeasurement} " +
            $"(-{ReductionPercent(cold.instantiateCountDuringMeasurement, warm.instantiateCountDuringMeasurement):F1}%) | " +
            $"first burst {cold.firstBurstSpawnMs:F3}->{warm.firstBurstSpawnMs:F3}ms " +
            $"(-{ReductionPercent(cold.firstBurstSpawnMs, warm.firstBurstSpawnMs):F1}%)");
    }

    private static string GetArtifactDirectory()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "ProfilerCaptures"));
    }

    private void CreateBenchmarkVisual()
    {
        if (projectileSprite != null)
        {
            benchmarkSprite = projectileSprite;
            ownsBenchmarkSprite = false;
            SpriteRenderer gameSpriteRenderer = benchmarkPrefab.AddComponent<SpriteRenderer>();
            gameSpriteRenderer.sprite = benchmarkSprite;
            gameSpriteRenderer.sortingOrder = 100;
            benchmarkPrefab.SetActive(false);
            return;
        }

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
        ownsBenchmarkSprite = true;
        SpriteRenderer fallbackRenderer = benchmarkPrefab.AddComponent<SpriteRenderer>();
        fallbackRenderer.sprite = benchmarkSprite;
        fallbackRenderer.sortingOrder = 100;
        benchmarkPrefab.SetActive(false);
    }

    private void CreateCaptureEnvironment()
    {
        if (backgroundSprite != null)
        {
            captureBackground = CreateSpriteObject(
                "PoolBenchmarkGameBackground",
                backgroundSprite,
                new Vector3(0f, 0f, 1f),
                new Vector3(1.34f, 1.08f, 1f),
                -100);
        }

        if (bossSprite != null)
        {
            captureBoss = CreateSpriteObject(
                "PoolBenchmarkBoss",
                bossSprite,
                new Vector3(0f, 2.1f, 0f),
                Vector3.one * 0.72f,
                40);
        }

        if (playerSprite != null)
        {
            capturePlayer = CreateSpriteObject(
                "PoolBenchmarkPlayer",
                playerSprite,
                new Vector3(0f, -4.05f, 0f),
                Vector3.one * 0.68f,
                60);
        }
    }

    private void SetCaptureEnvironmentActive(bool active)
    {
        if (captureBackground != null) captureBackground.SetActive(active);
        if (captureBoss != null) captureBoss.SetActive(active);
        if (capturePlayer != null) capturePlayer.SetActive(active);
    }

    private List<GameObject> CreateFrameEnvironment(float horizontalOffset)
    {
        var objects = new List<GameObject>(3);
        if (backgroundSprite != null)
        {
            objects.Add(CreateSpriteObject(
                "PoolBenchmarkFrameBackground", backgroundSprite,
                new Vector3(horizontalOffset, 0f, 1f), new Vector3(1.34f, 1.08f, 1f), -100));
        }
        if (bossSprite != null)
        {
            objects.Add(CreateSpriteObject(
                "PoolBenchmarkFrameBoss", bossSprite,
                new Vector3(horizontalOffset, 2.1f, 0f), Vector3.one * 0.72f, 40));
        }
        if (playerSprite != null)
        {
            objects.Add(CreateSpriteObject(
                "PoolBenchmarkFramePlayer", playerSprite,
                new Vector3(horizontalOffset, -4.05f, 0f), Vector3.one * 0.68f, 60));
        }
        return objects;
    }

    private static GameObject CreateSpriteObject(
        string objectName,
        Sprite sprite,
        Vector3 position,
        Vector3 scale,
        int sortingOrder)
    {
        var instance = new GameObject(objectName);
        instance.transform.position = position;
        instance.transform.localScale = scale;
        SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;
        return instance;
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
        cameraComponent.backgroundColor = Color.black;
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
