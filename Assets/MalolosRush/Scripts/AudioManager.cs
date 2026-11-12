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
    private int reelMusicUsers;
    // Reference counted because a landmark can hand playback directly to its follow-up reel.
    public void SetReelMusicActive(bool active)
    {
        reelMusicUsers = Mathf.Max(0, reelMusicUsers + (active ? 1 : -1));
        ApplyMusicMute();
    }

    // Loading and gameplay pause never interrupt the shared background track.
    public void SetLoadingSilent(bool silent) { }
    private void ApplyMusicMute()
    {
        if (musicSource != null) musicSource.mute = reelMusicUsers > 0;
    }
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
    [Tooltip("Legacy gameplay slot. The shared Biyahe track is used for both menu and gameplay.")]
    [SerializeField] private AudioClip gameplayMusic;
    [Tooltip("Music sits under the Music slider at this level so pickups and warnings stay clear.")]
    [Range(0f, 1f)][SerializeField] private float musicTrim = 0.18f;
    [Tooltip("Shared background music level for menu and gameplay. Empty slot = Resources/Music/biyahe_menu.")]
    [Range(0f, 1f)][SerializeField] private float menuMusicTrim = 0.10f;
    private float activeTrim = 0.18f;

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
    /// <summary>SFX slider level, or 0 when Mute All or the SFX mute is on. Use this for any sound played outside PlaySfx
    /// (10 Nov 2026, tester report: the oncoming horn still played with Mute All on).</summary>
    public float EffectiveSfxVolume => (IsMuted || SfxMuted) ? 0f : SfxVolume;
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
        WarmSfx();
    }

    // 11 Nov (DON: runs felt smooth only with Mute All on): every effect used to load from storage on its first play,
    // mid-run (first coin, lane swap, relic...). Load them all here, at startup, so nothing loads during a run.
    private void WarmSfx()
    {
        foreach (Sfx which in System.Enum.GetValues(typeof(Sfx)))
        {
            var clip = ClipFor(which);
            if (clip != null && clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
        }
        if (cleanPass != null && cleanPass.loadState != AudioDataLoadState.Loaded) cleanPass.LoadAudioData();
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
        if (musicSource != null && musicFade == null) musicSource.volume = MusicLevel;

        // AudioListener stays at 1 deliberately. Muting it would also silence anything not routed
        // through here, which makes a half-working mute harder to debug than a missing one.
        AudioListener.volume = 1f;
    }

    // ---------------- MUSIC ----------------

    public void PlayMenuMusic() => PlayOverallMusic();
    public void PlayGameplayMusic() => PlayOverallMusic();

    private void PlayOverallMusic()
    {
        if (menuMusic == null) menuMusic = Resources.Load<AudioClip>("Music/biyahe_menu");
        PlayMusic(menuMusic, menuMusicTrim);
    }

    private float MusicLevel => (IsMuted || MusicMuted) ? 0f : MusicVolume * activeTrim;

    // Kept for existing pause-menu callers. BGM continues while gameplay is paused.
    public void SetMusicPaused(bool paused) { }
    private Coroutine musicFade;

    private void PlayMusic(AudioClip clip, float trim)
    {
        if (musicSource == null) return;
        CancelMusicFade();
        activeTrim = trim;

        // Already playing this track - don't restart it just because a scene reloaded; only its level changes (menu vs run).
        if (clip == null) { StopMusic(); return; }
        if (musicSource.clip == clip && musicSource.isPlaying) { musicSource.volume = MusicLevel; return; }

        musicSource.ignoreListenerPause = true;
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = MusicLevel;
        musicSource.Play();
    }

    public void StopMusic()
    {
        CancelMusicFade();

        if (musicSource != null) { musicSource.Stop(); musicSource.volume = MusicLevel; }
    }

    /// <summary>Game Over: let the run loop trail off instead of cutting. Uses real time, since the game is frozen.</summary>
    public void FadeOutMusic(float seconds = 0.8f)
    {
        if (musicSource == null || !musicSource.isPlaying) { StopMusic(); return; }
        CancelMusicFade();
        musicFade = StartCoroutine(FadeOutRoutine(seconds));
    }

    private System.Collections.IEnumerator FadeOutRoutine(float seconds)
    {
        float from = musicSource.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(from, 0f, t / seconds);
            yield return null;
        }
        musicFade = null;
        StopMusic();
    }

    private void CancelMusicFade()
    {
        if (musicFade == null) return;
        StopCoroutine(musicFade);
        musicFade = null;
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

        sfxSource.PlayOneShot(clip, SfxVolume * sfxTrim * EffectLevel(which));
    }

    // Movement is a faint texture; relics are a gentle cue even with SFX at 100%.
    // Apply here so assigned clips and Resources defaults share the same balance.
    private static float EffectLevel(Sfx which)
    {
        switch (which)
        {
            case Sfx.Slide:       return 0.08f;
            case Sfx.LaneSwitch:  return 0.07f;
            case Sfx.RelicPickup:
            case Sfx.RelicPiece1:
            case Sfx.RelicPiece2:
            case Sfx.RelicPiece3: return 0.22f;
            default:             return 1f;
        }
    }

    private AudioClip ClipFor(Sfx which)
    {
        switch (which)
        {
            // Both fall back to the plain click, so assigning only buttonClick still gives every
            // button a sound - the extra two are an upgrade, not a requirement.
            case Sfx.ButtonClick:      return Slot(ref buttonClick, "ui_enter");
            case Sfx.ButtonConfirm:    return Slot(ref buttonConfirm, "ui_confirm");
            case Sfx.ButtonBack:       return Slot(ref buttonBack, "ui_back");
            case Sfx.Coin:             return Slot(ref coin, "coin");
            case Sfx.Jump:             return jump;
            case Sfx.Slide:            return Slot(ref slide, "slide");
            case Sfx.Crash:            return crash;
            case Sfx.PowerUp:          return Slot(ref powerUp, "power_up");
            case Sfx.RelicPickup:      return Slot(ref relicPickup, "relic_pickup");
            case Sfx.RelicPiece1:      return Slot(ref relicPiece1, "relic_pickup");
            case Sfx.RelicPiece2:      return Slot(ref relicPiece2, "relic_pickup");
            case Sfx.RelicPiece3:      return Slot(ref relicPiece3, "relic_pickup");
            // Corner turns and zone changes fire this. DON removed the jingle (30 Oct): silent unless a clip is assigned.
            case Sfx.ZoneTransition:   return zoneTransition;
            case Sfx.LandmarkShowcase: return landmarkShowcase;
            case Sfx.GuardClose:       return guardClose;
            case Sfx.LaneSwitch:       return Slot(ref laneSwitch, "lane_swap");
            case Sfx.Toggle:           return Slot(ref toggle, "ui_interface");
            case Sfx.GameOver:         return Slot(ref gameOver, "game_over");
            default:                   return null;
        }
    }

    [Tooltip("Settings switch on or off. Empty = Resources/Sfx/ui_interface.")]
    [SerializeField] private AudioClip toggle;
    [Tooltip("The run ends. Empty = Resources/Sfx/game_over.")]
    [SerializeField] private AudioClip gameOver;
    [Tooltip("Relic pieces collected in the HUD (1st, 2nd, 3rd). Empty = Resources/Sfx/relic_pickup.")]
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

