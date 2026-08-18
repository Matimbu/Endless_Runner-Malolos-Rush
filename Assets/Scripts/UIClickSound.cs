using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the click sound for whatever Button it's on. Put it on every button rather than adding an
/// audio call to each handler - that way a new button gets its click for free, and nothing has to
/// be remembered when one is added.
///
/// The listener is added at runtime, so it never appears in the Button's serialized OnClick list and
/// can't be accidentally removed while editing that list in the Inspector.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIClickSound : MonoBehaviour
{
    private void Awake()
    {
        var button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(PlayClick);
    }

    private void PlayClick()
    {
        AudioManager.Play(AudioManager.Sfx.ButtonClick);
    }
}
