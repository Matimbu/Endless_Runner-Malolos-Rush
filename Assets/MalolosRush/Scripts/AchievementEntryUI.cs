using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One row in the Achievements panel's relic list. Attach to the row prefab; populated at
/// runtime by MainMenuManager for each known RelicDefinition.
/// </summary>
public class AchievementEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [Tooltip("Optional - leave empty until relic icon art exists.")]
    [SerializeField] private Image iconImage;
    [Tooltip("Shown when this relic has NOT been unlocked yet (e.g. a lock icon or dimming overlay).")]
    [SerializeField] private GameObject lockedOverlay;

    public void Setup(RelicDefinition relic, bool unlocked)
    {
        if (nameText != null)
            nameText.text = unlocked ? relic.relicName : "???";

        if (descriptionText != null)
            descriptionText.text = unlocked ? relic.description : "Not yet discovered.";

        if (iconImage != null)
        {
            // No icon art yet for most relics - hide the image entirely rather than showing
            // Unity's default blank-white Image placeholder.
            iconImage.gameObject.SetActive(relic.icon != null);
            if (relic.icon != null)
                iconImage.sprite = relic.icon;
        }

        if (lockedOverlay != null)
            lockedOverlay.SetActive(!unlocked);
    }
}
