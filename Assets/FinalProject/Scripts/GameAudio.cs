using UnityEngine;

// Music + sound effects for a scene. Drag AudioClips into the slots in the Inspector;
// any empty slot is simply silent. The AudioSources are created automatically.
public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    [Header("Music")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.5f;

    [Header("Sound effects")]
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    public AudioClip menuMove;
    public AudioClip menuConfirm;
    public AudioClip menuCancel;
    public AudioClip attackHit;
    public AudioClip criticalHit;
    public AudioClip magicCast;
    public AudioClip heal;
    public AudioClip enemyDefeated;
    public AudioClip victory;
    public AudioClip defeat;
    public AudioClip encounter;

    AudioSource musicSource;
    AudioSource sfxSource;

    void Awake()
    {
        Instance = this;
        GameSettings.Load();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    void Start()
    {
        if (music != null) PlayMusic(music, true);
    }

    public static void Play(System.Func<GameAudio, AudioClip> pick, float volume = 1f)
    {
        if (Instance == null || Instance.sfxSource == null) return;
        AudioClip clip = pick(Instance);
        if (clip != null) Instance.sfxSource.PlayOneShot(clip, volume * Instance.sfxVolume * GameSettings.sfxVolume);
    }

    public static void PlayMusic(AudioClip clip, bool loop)
    {
        if (Instance == null || Instance.musicSource == null || clip == null) return;
        Instance.musicSource.clip = clip;
        Instance.musicSource.loop = loop;
        Instance.musicSource.volume = Instance.musicVolume * GameSettings.musicVolume;
        Instance.musicSource.Play();
    }

    // Re-applies the Settings music volume to whatever is playing.
    public static void RefreshVolume()
    {
        if (Instance != null && Instance.musicSource != null)
            Instance.musicSource.volume = Instance.musicVolume * GameSettings.musicVolume;
    }

    public static void StopMusic()
    {
        if (Instance != null && Instance.musicSource != null) Instance.musicSource.Stop();
    }
}
