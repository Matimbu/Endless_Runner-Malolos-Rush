using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drop-in 30/60 FPS switch. Used by the main menu's Settings panel and the in-game pause menu, so
/// both read and write the same saved value and cannot disagree.
///
/// The label always names the mode that is currently active - "60 FPS" or "30 FPS" - rather than
/// being a fixed caption with a tick beside it. A checkbox labelled "60 FPS" is ambiguous when
/// unticked: it does not say what you get instead.
///
/// Applies immediately so the change can be felt straight away, and never closes the panel it is on.
///
/// Setup: put it on the panel (or the toggle itself), assign the Toggle and its label.
/// </summary>
public class FrameRateToggleUI : MonoBehaviour
{
    [Tooltip("On = 60 FPS, off = 30 FPS.")]
    [SerializeField] private Toggle toggle;
    [Tooltip("Rewritten to name the active mode.")]
    [SerializeField] private TMP_Text label;

    // Guards the pull-from-saved pass so setting the toggle doesn't read back as a player action.
    private bool syncing;

    private void OnEnable()
    {
        PullFromSaved();
        if (toggle != null) toggle.onValueChanged.AddListener(OnChanged);
    }

    private void OnDisable()
    {
        if (toggle != null) toggle.onValueChanged.RemoveListener(OnChanged);
    }

    private void PullFromSaved()
    {
        syncing = true;
        if (toggle != null) toggle.isOn = DisplaySettings.Is60;
        syncing = false;
        UpdateLabel();
    }

    private void OnChanged(bool isOn)
    {
        if (syncing) return;

        DisplaySettings.SetTargetFrameRate(isOn ? DisplaySettings.Fps60 : DisplaySettings.Fps30);
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (label != null) label.text = DisplaySettings.TargetFrameRate + " FPS";
    }
}
