using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>CLI와 메뉴에서 동일한 Profiler 증빙 시나리오를 재현하는 Editor 자동화 진입점.</summary>
public static class PortfolioValidationRunner
{
    private const string BenchmarkScene = "Assets/1.Scenes/PoolBenchmark.unity";
    private const string RunningKey = "Touhou.PortfolioBenchmark.Running";
    private const string StartedTicksKey = "Touhou.PortfolioBenchmark.StartedTicks";
    private const string AutoExitArgument = "-portfolioAutoExit";
    private const double TimeoutSeconds = 180d;

    [InitializeOnLoadMethod]
    private static void ResumeAfterDomainReload()
    {
        if (SessionState.GetBool(RunningKey, false))
        {
            Subscribe();
        }
    }

    [MenuItem("Tools/Portfolio Validation/Run Pool Profiler Benchmark")]
    public static void RunPoolProfilerBenchmark()
    {
        if (SessionState.GetBool(RunningKey, false))
        {
            Debug.LogWarning("[PortfolioValidation] benchmark가 이미 실행 중입니다.");
            return;
        }

        SessionState.SetBool(RunningKey, true);
        SessionState.SetString(StartedTicksKey, DateTime.UtcNow.Ticks.ToString());
        EditorSceneManager.OpenScene(BenchmarkScene, OpenSceneMode.Single);
        Subscribe();
        EditorApplication.isPlaying = true;
    }

    private static void Subscribe()
    {
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void Unsubscribe()
    {
        EditorApplication.update -= Poll;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    private static void Poll()
    {
        if (!SessionState.GetBool(RunningKey, false))
        {
            Unsubscribe();
            return;
        }

        if (HasTimedOut())
        {
            Fail("benchmark가 180초 안에 완료되지 않았습니다.");
            return;
        }

        if (!EditorApplication.isPlaying)
        {
            return;
        }

        PoolPrewarmBenchmark benchmark = UnityEngine.Object.FindObjectOfType<PoolPrewarmBenchmark>();
        if (benchmark != null && benchmark.IsComplete)
        {
            Debug.Log("[PortfolioValidation] Profiler raw/JSON/PNG 생성 완료");
            EditorApplication.isPlaying = false;
        }
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(RunningKey, false))
        {
            return;
        }

        if (state == PlayModeStateChange.EnteredPlayMode &&
            UnityEngine.Object.FindObjectOfType<PoolPrewarmBenchmark>() == null)
        {
            Fail("PoolBenchmark scene에서 benchmark 컴포넌트를 찾지 못했습니다.");
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            Complete();
        }
    }

    private static bool HasTimedOut()
    {
        string ticksText = SessionState.GetString(StartedTicksKey, "0");
        return long.TryParse(ticksText, out long ticks) && ticks > 0 &&
               (DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds > TimeoutSeconds;
    }

    private static void Complete()
    {
        SessionState.EraseBool(RunningKey);
        SessionState.EraseString(StartedTicksKey);
        Unsubscribe();
        AssetDatabase.Refresh();
        Debug.Log("[PortfolioValidation] 완료: docs/ProfilerCaptures를 확인하세요.");
        if (ShouldExitEditor())
        {
            EditorApplication.Exit(0);
        }
    }

    private static void Fail(string reason)
    {
        Debug.LogError("[PortfolioValidation] " + reason);
        SessionState.EraseBool(RunningKey);
        SessionState.EraseString(StartedTicksKey);
        Unsubscribe();
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
        }
        if (ShouldExitEditor())
        {
            EditorApplication.Exit(1);
        }
    }

    private static bool ShouldExitEditor()
    {
        return Application.isBatchMode ||
               Array.Exists(Environment.GetCommandLineArgs(), argument => argument == AutoExitArgument);
    }
}
