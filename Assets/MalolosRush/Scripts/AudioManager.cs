using UnityEngine;

/// <summary>
/// Single place all sound goes through, so the Settings sliders control something real and every
/// system asks for sound the same way.
///
/// Clip slots are intentionally left empty - drop the files in via the Inspector as they're made.
/// Every call is a no-op when its clip is missing, so the game runs silent without errors and each
/// sound starts working the moment its clip is assigned. Nothing needs re-wiring later.
///
/// Survives scene loads (DontDestroyOnLoad) so music keeps playing from the menu into a run and
/// volume settings don't need reloading. A second copy in another scene destroys itself, so it's
/// safe to have one in both MainMenu and GamePlay - handy when starting play from either.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    /// <summary>Every sound effect the game can ask for. Add a case here and a slot below.</summary>
    public enum Sfx
    {
        ButtonClick,
        ButtonConfirm,
        ButtonBack,
        Coin,
        Jump,
        Slide,
        Crash,
        PowerUp,
        RelicPickup,
        ZoneTransition,
        LandmarkShowcase,
        GuardClose,
    }

    [Header("Sources (auto-created if left empty)")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameplayMusic;

    [Header("Sound Effects")]
    [Tooltip("Ordinary navigation - a Kenney Interface Sounds 'click_00X' works well here.")]
    [SerializeField] private AudioClip buttonClick;
    [Tooltip("Positive actions: Play, Buy, Equip. Something brighter - 'confirmation_00X'.")]
    [SerializeField] private AudioClip buttonConfirm;
    [Tooltip("Back and Cancel. A lower or softer click than the navigation one.")]
    [SerializeField] private AudioClip buttonBack;
    [SerializeField] private AudioClip coin;
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip slide;
    [Tooltip("The 'bum' when the player hits an obstacle.")]
    [SerializeField] private AudioClip crash;
    [SerializeField] private AudioClip powerUp;
    [SerializeField] private AudioClip relicPickup;
    [SerializeField] private AudioClip zoneTransition;
    [SerializeField] private AudioClip landmarkShowcase;
    [Tooltip("Optional sting for when the guard closes in.")]
    [SerializeField] private AudioClip guardClose;

    [Header("Mixing")]
    [Tooltip("Per-clip trim so one loud effect doesn't have to be re-exported to balance it.")]
    [Range(0f, 1f)][SerializeField] private float sfxTrim = 1f;

    // Existing keys kept so saved settings aren't lost; the SFX slider is the only new one.
    private const string MUSIC_VOLUME_KEY = "SavedVolume";
    private const string SFX_VOLUME_KEY = "SavedSfxVolume";
    private const string MUTE_KEY = "SavedMute";

    public float MusicVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;
    public bool IsMuted { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // another scene already brought one along
            return;
        }
        Instance = this;

        // DontDestroyOnLoad only accepts root objects - on a child it logs a warning and does
        // nothing, so the manager would quietly fail to survive a scene load. Detaching first means
        // it works no matter where someone parents it in the hierarchy.
        if (transform.parent != null) transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }

        LoadSettings();
    }

    // ---------------- SETTINGS ----------------

    private void LoadSettings()
    {
        MusicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        IsMuted = PlayerPrefs.GetInt(MUTE_KEY, 0) == 1;
        ApplyVolumes();
    }

    /// <summary>Live preview - call while a slider is being dragged, without saving.</summary>
    public void SetVolumes(float music, float sfx, bool muted)
    {
        MusicVolume = Mathf.Clamp01(music);
        SfxVolume = Mathf.Clamp01(sfx);
        IsMuted = muted;
        ApplyVolumes();
    }

    /// <summary>Persist whatever is currently set - call from the Settings "Save" button.</summary>
    public void SaveSettings()
    {
        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, MusicVolume);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, SfxVolume);
        PlayerPrefs.SetInt(MUTE_KEY, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = IsMuted ? 0f : MusicVolume;

        // AudioListener stays at 1 deliberately. Muting it would also silence anything not routed
        // through here, which makes a half-working mute harder to debug than a missing one.
        AudioListener.volume = 1f;
    }

    // ---------------- MUSIC ----------------

    public void PlayMenuMusic() => PlayMusic(menuMusic);
    public void PlayGameplayMusic() => PlayMusic(gameplayMusic);

    private void PlayMusic(AudioClip clip)
    {
        if (musicSource == null) return;

        // Already playing this track - don't restart it just because a scene reloaded.
        if (clip == null) { musicSource.Stop(); return; }
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        musicSource.clip = clip;
        musicSource.volume = IsMuted ? 0f : MusicVolume;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    // ---------------- SOUND EFFECTS ----------------

    /// <summary>Fire a sound effect. Silently does nothing if its clip hasn't been assigned yet.</summary>
    public void PlaySfx(Sfx which)
    {
        if (sfxSource == null || IsMuted) return;

        AudioClip clip = ClipFor(which);
        if (clip == null) return;

        sfxSource.PlayOneShot(clip, SfxVolume * sfxTrim);
    }

    private AudioClip ClipFor(Sfx which)
    {
        switch (which)
        {
            case Sfx.ButtonClick:      return buttonClick;
            // Both fall back to the plain click, so assigning only buttonClick still gives every
            // button a sound - the extra two are an upgrade, not a requirement.
            case Sfx.ButtonConfirm:    return buttonConfirm != null ? buttonConfirm : buttonClick;
            case Sfx.ButtonBack:       return buttonBack != null ? buttonBack : buttonClick;
            case Sfx.Coin:             return coin;
            case Sfx.Jump:             return jump;
            case Sfx.Slide:            return slide;
            case Sfx.Crash:            return crash;
            case Sfx.PowerUp:          return powerUp;
            case Sfx.RelicPickup:      return relicPickup;
            case Sfx.ZoneTransition:   return zoneTransition;
            case Sfx.LandmarkShowcase: return landmarkShowcase;
            case Sfx.GuardClose:       return guardClose;
            default:                   return null;
        }
    }

    /// <summary>Static shorthand so call sites don't need a null check on Instance.</summary>
    public static void Play(Sfx which)
    {
        if (Instance != null) Instance.PlaySfx(which);
    }
}
