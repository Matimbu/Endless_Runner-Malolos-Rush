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
        LaneSwitch,
        Toggle,
        GameOver,
        RelicPiece1,
        RelicPiece2,
        RelicPiece3,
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

    [Tooltip("Lane swipe swoosh. Empty = Resources/Sfx/lane_swap.")]
    [SerializeField] private AudioClip laneSwitch;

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
    public bool MusicMuted { get; private set; }
    public bool SfxMuted { get; private set; }
    public void SetChannelMuted(bool music, bool muted)
    {
        if ((music ? MusicMuted : SfxMuted) == muted) return;
        if (music) MusicMuted = muted; else SfxMuted = muted;
        ApplyVolumes(); SaveSettings();
    }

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

    // After an Editor script reload during Play the static Instance is wiped but this object (and its
    // serialized sources) survives without Awake running again, which would leave every sound silent.
    private void OnEnable()
    {
        if (Instance == null) Instance = this;
    }

    // ---------------- SETTINGS ----------------

    private void LoadSettings()
    {
        MusicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        IsMuted = PlayerPrefs.GetInt(MUTE_KEY, 0) == 1;
        MusicMuted = PlayerPrefs.GetInt("MusicMuted_v1", 0) == 1;
        SfxMuted = PlayerPrefs.GetInt("SfxMuted_v1", 0) == 1;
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
        PlayerPrefs.SetInt("MusicMuted_v1", MusicMuted ? 1 : 0);
        PlayerPrefs.SetInt("SfxMuted_v1", SfxMuted ? 1 : 0);
        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, MusicVolume);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, SfxVolume);
        PlayerPrefs.SetInt(MUTE_KEY, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = (IsMuted || MusicMuted) ? 0f : MusicVolume;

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
        musicSource.volume = (IsMuted || MusicMuted) ? 0f : MusicVolume;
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
        if (sfxSource == null || IsMuted || SfxMuted)
        {
            if (which == Sfx.LaneSwitch) Debug.LogWarning("AudioManager: lane swoosh skipped (muted or no source).");
            return;
        }

        AudioClip clip = ClipFor(which);
        if (clip == null) return;

        sfxSource.PlayOneShot(clip, SfxVolume * sfxTrim);
    }

    private AudioClip ClipFor(Sfx which)
    {
        switch (which)
        {
            // Both fall back to the plain click, so assigning only buttonClick still gives every
            // button a sound - the extra two are an upgrade, not a requirement.
            case Sfx.ButtonClick:      return Slot(ref buttonClick, "ui_tap");
            case Sfx.ButtonConfirm:    return buttonConfirm != null ? buttonConfirm : Slot(ref buttonClick, "ui_tap");
            case Sfx.ButtonBack:       return buttonBack != null ? buttonBack : Slot(ref buttonClick, "ui_tap");
            case Sfx.Coin:             return Slot(ref coin, "coin");
            case Sfx.Jump:             return jump;
            case Sfx.Slide:            return slide;
            case Sfx.Crash:            return crash;
            case Sfx.PowerUp:          return Slot(ref powerUp, "power_up");
            case Sfx.RelicPickup:      return relicPickup;   // legacy single-relic unlock: silent unless a clip is assigned
            case Sfx.RelicPiece1:      return Slot(ref relicPiece1, "relic_1");
            case Sfx.RelicPiece2:      return Slot(ref relicPiece2, "relic_2");
            case Sfx.RelicPiece3:      return Slot(ref relicPiece3, "relic_3");
            // Corner turns and zone changes fire this. DON removed the jingle (30 Oct): silent unless a clip is assigned.
            case Sfx.ZoneTransition:   return zoneTransition;
            case Sfx.LandmarkShowcase: return landmarkShowcase;
            case Sfx.GuardClose:       return guardClose;
            case Sfx.LaneSwitch:       return Slot(ref laneSwitch, "lane_swap");
            case Sfx.Toggle:           return Slot(ref toggle, "ui_toggle");
            case Sfx.GameOver:         return Slot(ref gameOver, "game_over");
            default:                   return null;
        }
    }

    [Tooltip("Settings switch on or off. Empty = Resources/Sfx/ui_toggle.")]
    [SerializeField] private AudioClip toggle;
    [Tooltip("The run ends. Empty = Resources/Sfx/game_over.")]
    [SerializeField] private AudioClip gameOver;
    [Tooltip("Relic pieces collected in the HUD (1st, 2nd, 3rd). Empty = Resources/Sfx/relic_1, relic_2, relic_3.")]
    [SerializeField] private AudioClip relicPiece1, relicPiece2, relicPiece3;

    /// <summary>Plays the sound for the Nth relic piece of the current landmark (1 to 3), as the HUD dots fill.</summary>
    public static void PlayRelicProgress(int collected)
    {
        Play(collected <= 1 ? Sfx.RelicPiece1 : collected == 2 ? Sfx.RelicPiece2 : Sfx.RelicPiece3);
    }

    /// <summary>An unassigned slot loads its default from Resources/Sfx, so the scene needs no re-wiring.</summary>
    private static AudioClip Slot(ref AudioClip clip, string resourceName)
    {
        if (clip == null) clip = Resources.Load<AudioClip>("Sfx/" + resourceName);
        return clip;
    }

    [Tooltip("Optional soft chime for a clean jump or slide. Empty = the coin sound, higher and quieter.")]
    [SerializeField] private AudioClip cleanPass;
    private AudioSource accentSource;

    /// <summary>A short accent (clean pass, near miss): the chime clip, or the coin sound, at a given pitch and relative volume.</summary>
    public static void PlayAccent(float pitch, float volume)
    {
        if (Instance != null) Instance.PlayAccentSfx(pitch, volume);
    }

    private void PlayAccentSfx(float pitch, float volume)
    {
        if (IsMuted || SfxMuted) return;
        AudioClip clip = cleanPass != null ? cleanPass : coin;
        if (clip == null) return;
        if (accentSource == null)
        {
            accentSource = gameObject.AddComponent<AudioSource>();
            accentSource.playOnAwake = false; accentSource.spatialBlend = 0f;
        }
        accentSource.pitch = pitch;
        accentSource.PlayOneShot(clip, SfxVolume * sfxTrim * volume);
    }

    /// <summary>Static shorthand so call sites don't need a null check on Instance.</summary>
    public static void Play(Sfx which)
    {
        if (Instance != null) Instance.PlaySfx(which);
    }
}
