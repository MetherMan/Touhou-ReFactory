using UnityEngine;

/// <summary>
/// 짧은 효과음(SFX)만 담당합니다. 배경음은 BGMManager가 단일 책임으로 관리합니다.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("SFX 설정")]
    [SerializeField] private float defaultSFXVolume = 1f;

    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetupAudioSource();
    }

    private void SetupAudioSource()
    {
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.priority = 128;
        sfxSource.volume = Mathf.Clamp01(defaultSFXVolume);
    }

    public void PlaySound(AudioClip clip)
    {
        PlaySFX(clip);
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        if (sfxSource == null)
        {
            Debug.LogError("[SoundManager] SFX AudioSource가 준비되지 않았습니다.", this);
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    public void SetSFXVolume(float volume)
    {
        defaultSFXVolume = Mathf.Clamp01(volume);
        if (sfxSource != null)
        {
            sfxSource.volume = defaultSFXVolume;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}

