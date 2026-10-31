using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drop-in music/SFX controls for any panel - the pause menu, a settings screen, anywhere.
/// Reads its values from AudioManager whenever it's shown and writes changes straight back, so it
/// never keeps its own copy of the volumes and can't drift out of step with another panel.
///
/// Works while paused: Time.timeScale is 0 during the pause menu, which stops gameplay but not UI
/// events or AudioSource volume changes.
///
/// Setup: attach to the panel, assign whichever controls it has. All three are optional - a panel
/// with only a music slider is fine.
/// </summary>
public class AudioSettingsPanel : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle muteToggle;

    [Tooltip("Save to PlayerPrefs when this panel closes. Leave on unless something else owns " +
             "saving, like a Settings screen with its own Save button.")]
    [SerializeField] private bool saveOnClose = true;

    // Guards the pull-from-manager pass, so setting slider values doesn't immediately echo back as
    // if the player had dragged them.
    private bool syncing;

    private void OnEnable()
    {
        PullFromManager();

        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnChanged);
        if (muteToggle != null) muteToggle.onValueChanged.AddListener(OnToggled);
    }

    private void OnDisable()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnChanged);
        if (muteToggle != null) muteToggle.onValueChanged.RemoveListener(OnToggled);

        if (saveOnClose && AudioManager.Instance != null)
            AudioManager.Instance.SaveSettings();
    }

    /// <summary>Show what the manager currently has, rather than whatever the sliders were left at.</summary>
    private void PullFromManager()
    {
        var audio = AudioManager.Instance;
        if (audio == null) return;

        syncing = true;
        if (musicSlider != null) musicSlider.value = audio.MusicVolume;
        if (sfxSlider != null) sfxSlider.value = audio.SfxVolume;
        if (muteToggle != null) muteToggle.isOn = audio.IsMuted;
        syncing = false;
    }

    private void OnChanged(float _) => Apply();
    private void OnToggled(bool _)
    {
        AudioManager.Play(AudioManager.Sfx.Toggle);
        Apply();
    }

    private void Apply()
    {
        if (syncing) return;

        var audio = AudioManager.Instance;
        if (audio == null) return;

        audio.SetVolumes(
            musicSlider != null ? musicSlider.value : audio.MusicVolume,
            sfxSlider != null ? sfxSlider.value : audio.SfxVolume,
            muteToggle != null ? muteToggle.isOn : audio.IsMuted);
    }
}
