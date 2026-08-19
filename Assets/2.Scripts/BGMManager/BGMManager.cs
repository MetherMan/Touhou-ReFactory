using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 BGM, 보스 BGM, 페이드 전환을 단일 AudioSource에서 직렬화해 관리합니다.
/// </summary>
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [SerializeField] private AudioClip menuBGM;
    [SerializeField] private AudioClip gameBGM;
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private AudioSource bgmSource;
    private AudioClip cachedSceneBGM;
    private Coroutine transitionCoroutine;
    private bool isBossBGMPlaying;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        bgmSource = GetComponent<AudioSource>();
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
        }

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.volume = volume;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        PlayBGMForCurrentScene();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameSceneNames.Gameplay ||
            scene.name == GameSceneNames.MainMenu)
        {
            isBossBGMPlaying = false;
        }

        if (!isBossBGMPlaying)
        {
            PlayBGMForCurrentScene();
        }
    }

    private void PlayBGMForCurrentScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        AudioClip targetClip = null;

        if (sceneName == GameSceneNames.MainMenu)
        {
            targetClip = menuBGM;
        }
        else if (sceneName == GameSceneNames.Gameplay)
        {
            targetClip = gameBGM;
        }

        if (targetClip == null)
        {
            return;
        }

        cachedSceneBGM = targetClip;
        PlayBGM(targetClip, fadeDuration);
    }

    public void PlayBGM(AudioClip clip, float customFadeDuration = -1f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[BGMManager] 재생할 BGM 클립이 없습니다.", this);
            return;
        }

        float duration = customFadeDuration < 0f ? fadeDuration : customFadeDuration;
        duration = Mathf.Max(0f, duration);

        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            StopTransition();
            bgmSource.volume = volume;
            return;
        }

        if (duration <= 0f)
        {
            StopTransition();
            bgmSource.Stop();
            bgmSource.clip = clip;
            bgmSource.volume = volume;
            bgmSource.Play();
            return;
        }

        StartTransition(FadeToClip(clip, duration));
    }

    public void PlayBossBGM(AudioClip bossBGM, float fadeTime = -1f)
    {
        if (bossBGM == null)
        {
            return;
        }

        isBossBGMPlaying = true;
        PlayBGM(bossBGM, fadeTime);
    }

    public void StopBossBGM(float fadeTime = -1f)
    {
        isBossBGMPlaying = false;
        if (cachedSceneBGM != null)
        {
            PlayBGM(cachedSceneBGM, fadeTime);
        }
    }

    public void StopBGM(float fadeTime = -1f)
    {
        float duration = fadeTime < 0f ? fadeDuration : fadeTime;
        duration = Mathf.Max(0f, duration);

        if (duration <= 0f || !bgmSource.isPlaying)
        {
            StopTransition();
            bgmSource.Stop();
            bgmSource.volume = volume;
            return;
        }

        StartTransition(FadeOut(duration));
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        if (bgmSource != null && transitionCoroutine == null)
        {
            bgmSource.volume = volume;
        }
    }

    public void Pause()
    {
        if (bgmSource != null)
        {
            bgmSource.Pause();
        }
    }

    public void Resume()
    {
        if (bgmSource != null)
        {
            bgmSource.UnPause();
        }
    }

    private void StartTransition(IEnumerator transition)
    {
        StopTransition();
        transitionCoroutine = StartCoroutine(transition);
    }

    private void StopTransition()
    {
        if (transitionCoroutine == null)
        {
            return;
        }

        StopCoroutine(transitionCoroutine);
        transitionCoroutine = null;
    }

    private IEnumerator FadeToClip(AudioClip newClip, float duration)
    {
        if (bgmSource.isPlaying)
        {
            yield return FadeVolume(bgmSource.volume, 0f, duration);
        }

        bgmSource.Stop();
        bgmSource.clip = newClip;
        bgmSource.volume = 0f;
        bgmSource.Play();

        yield return FadeVolume(0f, volume, duration);

        bgmSource.volume = volume;
        transitionCoroutine = null;
    }

    private IEnumerator FadeOut(float duration)
    {
        if (bgmSource == null || !bgmSource.isPlaying)
        {
            transitionCoroutine = null;
            yield break;
        }

        yield return FadeVolume(bgmSource.volume, 0f, duration);

        bgmSource.Stop();
        bgmSource.volume = volume;
        transitionCoroutine = null;
    }

    private IEnumerator FadeVolume(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        bgmSource.volume = to;
    }

    private void OnValidate()
    {
        fadeDuration = Mathf.Max(0f, fadeDuration);
        volume = Mathf.Clamp01(volume);
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}
