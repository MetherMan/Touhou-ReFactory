using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RuntimeIntegrationTests
{
    [SetUp]
    public void SetUp()
    {
        GameObjectPool.ClearInactive();
        GameObjectPool.ResetStatistics();
    }

    [TearDown]
    public void TearDown()
    {
        GameObjectPool.ClearInactive();
    }

    [UnityTest]
    public IEnumerator PoolLifecycle_ReusesTheSameInstanceAcrossFrames()
    {
        var prefab = new GameObject("PoolLifecyclePrefab");
        GameObject first = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        int firstVersion = GameObjectPool.GetSpawnVersion(first);

        yield return null;
        GameObjectPool.Despawn(first);
        yield return null;

        GameObject second = GameObjectPool.Spawn(prefab, Vector3.one, Quaternion.identity);

        Assert.That(second, Is.SameAs(first));
        Assert.That(GameObjectPool.GetSpawnVersion(second), Is.GreaterThan(firstVersion));
        Assert.That(GameObjectPool.ReusedCount, Is.EqualTo(1));

        GameObjectPool.Despawn(second);
        Object.Destroy(prefab);
        yield return null;
    }

    [UnityTest]
    public IEnumerator AutoReturningBeam_StillReturnsAfterReuse()
    {
        var prefab = new GameObject("AutoReturningBeamPrefab");
        prefab.SetActive(false);
        FlandreBeam prefabBeam = prefab.AddComponent<FlandreBeam>();
        prefabBeam.lifetime = 0.01f;

        GameObject first = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        yield return new WaitForSeconds(0.05f);
        Assert.That(first.activeSelf, Is.False);

        GameObject second = GameObjectPool.Spawn(prefab, Vector3.one, Quaternion.identity);
        Assert.That(second, Is.SameAs(first));
        yield return new WaitForSeconds(0.05f);
        Assert.That(second.activeSelf, Is.False);

        Object.Destroy(prefab);
        yield return null;
    }

    [UnityTest]
    public IEnumerator SamePattern_PrewarmsOutsideMeasurementAndCreatesZeroDuringWarmPhase()
    {
        var host = new GameObject("PoolBenchmarkIntegrationTest");
        PoolPrewarmBenchmark benchmark = host.AddComponent<PoolPrewarmBenchmark>();
        benchmark.ConfigureForTest(3, 16);

        yield return benchmark.RunBenchmark();

        Assert.That(benchmark.IsComplete, Is.True);
        Assert.That(benchmark.Report.withoutPrewarm.instantiateCountDuringMeasurement, Is.EqualTo(16));
        Assert.That(benchmark.Report.withPrewarm.instantiateCountDuringMeasurement, Is.Zero);
        Assert.That(benchmark.Report.withPrewarm.reusedCountDuringMeasurement, Is.EqualTo(48));

        Object.Destroy(host);
        yield return null;
    }

    [UnityTest, Category("ProfilerBenchmark"), Timeout(120000)]
    public IEnumerator ProfilerBenchmark_WritesRawJsonAndScreenshotsForTheSamePattern()
    {
        Scene benchmarkScene = SceneManager.CreateScene("ProfilerBenchmarkTestScene");
        SceneManager.SetActiveScene(benchmarkScene);
        for (int index = SceneManager.sceneCount - 1; index >= 0; index--)
        {
            Scene loadedScene = SceneManager.GetSceneAt(index);
            if (loadedScene != benchmarkScene && loadedScene.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(loadedScene);
                if (unload != null)
                {
                    yield return unload;
                }
            }
        }

        var host = new GameObject("PortfolioProfilerBenchmark");
        PoolPrewarmBenchmark benchmark = host.AddComponent<PoolPrewarmBenchmark>();
        benchmark.Configure(30, 200, true);

        yield return benchmark.RunBenchmark();
        yield return null;

        string outputDirectory = Path.GetFullPath(
            Path.Combine(Application.dataPath, "..", "docs", "ProfilerCaptures"));
        Assert.That(File.Exists(Path.Combine(outputDirectory, "pool-prewarm-results.json")), Is.True);
        Assert.That(File.Exists(Path.Combine(outputDirectory, "without-prewarm.raw")), Is.True);
        Assert.That(File.Exists(Path.Combine(outputDirectory, "with-prewarm.raw")), Is.True);
        // Unity does not render Screenshot.CaptureScreenshot in headless batch mode.
        // The same test is also run once with graphics enabled to produce portfolio captures.
        if (!Application.isBatchMode)
        {
            Assert.That(File.Exists(Path.Combine(outputDirectory, "without-prewarm.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(outputDirectory, "with-prewarm.png")), Is.True);
        }
        Assert.That(benchmark.Report.withoutPrewarm.instantiateCountDuringMeasurement, Is.EqualTo(200));
        Assert.That(benchmark.Report.withPrewarm.instantiateCountDuringMeasurement, Is.Zero);

        Object.Destroy(host);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GameplayScene_LoadsWithExternalWaveDataAndNoMissingComponents()
    {
        yield return SceneManager.LoadSceneAsync(GameSceneNames.Gameplay, LoadSceneMode.Single);
        yield return null;

        WaveManager waveManager = Object.FindObjectOfType<WaveManager>();
        Assert.That(waveManager, Is.Not.Null);
        Assert.That(waveManager.WaveSequence, Is.Not.Null);
        Assert.That(waveManager.WaveSequence.Waves.Count, Is.EqualTo(17));
        Assert.That(Object.FindObjectOfType<PlayerController>(), Is.Not.Null);

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Component[] components = root.GetComponentsInChildren<Component>(true);
            Assert.That(components, Has.None.Null, $"Missing script below scene root '{root.name}'");
        }
    }

    [Test]
    public void InputActions_LoadAllGameplayUiAndDialogueMaps()
    {
        Assert.That(GameInput.Asset, Is.Not.Null);
        Assert.That(GameInput.Move, Is.Not.Null);
        Assert.That(GameInput.Fire.bindings.Count, Is.GreaterThan(0));
        Assert.That(GameInput.Bomb.bindings.Count, Is.GreaterThan(0));
        Assert.That(GameInput.Navigate, Is.Not.Null);
        Assert.That(GameInput.Submit, Is.Not.Null);
        Assert.That(GameInput.DialogueAdvance, Is.Not.Null);
        Assert.That(GameInput.DialogueSkip, Is.Not.Null);
    }

    [UnityTest]
    public IEnumerator MainMenu_ProvidesAnAccessibleRebindingOverlay()
    {
        yield return SceneManager.LoadSceneAsync(GameSceneNames.MainMenu, LoadSceneMode.Single);
        yield return null;

        MenuManager menu = Object.FindObjectOfType<MenuManager>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.GetComponent<InputRebindOverlay>(), Is.Not.Null);
    }
}
