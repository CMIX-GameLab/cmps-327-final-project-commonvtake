using UnityEngine;

// Music + sound effects for a scene. Drag AudioClips into the slots in the Inspector;
// any empty slot is simply silent. The AudioSources are created automatically.
// Volumes are also scaled by Settings > Music Volume / Sound Effects.
public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    [Header("Music (plays when the scene starts; Battle music is picked by the Battle Manager)")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.6f;

    [Header("Menus")]
    [Range(0f, 1f)] public float sfxVolume = 0.9f;
    public AudioClip menuMove;
    public AudioClip menuConfirm;
    public AudioClip menuCancel;
    public AudioClip menuError;
    public AudioClip menuOpen;
    public AudioClip menuClose;
    public AudioClip save;

    [Header("Field")]
    public AudioClip[] footsteps;
    [Range(0f, 1f)] public float footstepVolume = 0.45f;
    public AudioClip encounter;

    [Header("Battle")]
    public AudioClip attackHit;
    public AudioClip criticalHit;
    public AudioClip arrowShot;
    public AudioClip magicCast;
    public AudioClip magicHit;
    public AudioClip heal;
    public AudioClip itemUse;
    public AudioClip defend;
    public AudioClip enemyDefeated;
    public AudioClip heroDown;
    public AudioClip victory;
    public AudioClip defeat;

    AudioSource musicSource;
    AudioSource sfxSource;
    int footstepIndex;
    bool musicWanted;   // true while looping music should be playing
    float musicFade = 1f;

    void Awake()
    {
        Instance = this;
        GameSettings.Load();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.priority = 0;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    void Start()
    {
        if (music != null) PlayMusic(music, true);
        else Debug.Log("[GameAudio] No scene music set on " + gameObject.scene.name + " (Battle music comes from the Battle Manager).");
    }

    void Update()
    {
        if (musicSource == null) return;
        // Short fade-in, and restart looping music if it ever stops on its own (e.g. a clip still loading).
        if (musicFade < 1f)
        {
            musicFade = Mathf.Min(1f, musicFade + Time.unscaledDeltaTime / 1.5f);
            musicSource.volume = musicVolume * GameSettings.musicVolume * musicFade;
        }
        if (musicWanted && musicSource.clip != null && musicSource.loop && !musicSource.isPlaying)
        {
            if (musicSource.clip.loadState == AudioDataLoadState.Unloaded) musicSource.clip.LoadAudioData();
            if (musicSource.clip.loadState == AudioDataLoadState.Loaded) musicSource.Play();
        }
    }

    public static void Play(System.Func<GameAudio, AudioClip> pick, float volume = 1f)
    {
        if (Instance == null || Instance.sfxSource == null) return;
        AudioClip clip = pick(Instance);
        if (clip != null) Instance.sfxSource.PlayOneShot(clip, volume * Instance.sfxVolume * GameSettings.sfxVolume);
    }

    public static void PlayClip(AudioClip clip, float volume = 1f)
    {
        if (Instance == null || Instance.sfxSource == null || clip == null) return;
        Instance.sfxSource.PlayOneShot(clip, volume * Instance.sfxVolume * GameSettings.sfxVolume);
    }

    public static void PlayFootstep()
    {
        if (Instance == null || Instance.footsteps == null || Instance.footsteps.Length == 0) return;
        Instance.footstepIndex = (Instance.footstepIndex + 1) % Instance.footsteps.Length;
        AudioClip clip = Instance.footsteps[Instance.footstepIndex];
        if (clip != null) Instance.sfxSource.PlayOneShot(clip, Instance.footstepVolume * GameSettings.sfxVolume);
    }

    // Sound for the start of a battle action.
    public static void PlayActionSound(BattleSound sound)
    {
        switch (sound)
        {
            case BattleSound.Slash: break; // melee: the hit sound plays on impact
            case BattleSound.Arrow: Play(a => a.arrowShot); break;
            case BattleSound.Magic: Play(a => a.magicCast); break;
            case BattleSound.Heal: Play(a => a.heal); break;
            case BattleSound.Item: Play(a => a.itemUse); break;
        }
    }

    public static void PlayMusic(AudioClip clip, bool loop)
    {
        if (Instance == null || Instance.musicSource == null || clip == null) return;
        if (Instance.musicSource.clip == clip && Instance.musicSource.isPlaying) return;
        Instance.musicSource.clip = clip;
        Instance.musicSource.loop = loop;
        Instance.musicFade = 0f;
        Instance.musicSource.volume = 0f;
        Instance.musicWanted = loop;
        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        Instance.musicSource.Play();
        Debug.Log("[GameAudio] Music: " + clip.name);
    }

    // Re-applies the Settings music volume to whatever is playing.
    public static void RefreshVolume()
    {
        if (Instance != null && Instance.musicSource != null)
            Instance.musicSource.volume = Instance.musicVolume * GameSettings.musicVolume * Instance.musicFade;
    }

    public static void StopMusic()
    {
        if (Instance == null || Instance.musicSource == null) return;
        Instance.musicWanted = false;
        Instance.musicSource.Stop();
    }
}
