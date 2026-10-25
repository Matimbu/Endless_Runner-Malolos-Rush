using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One row in the Shop's skin list. Same pattern as AchievementEntryUI: pre-place the rows in the
/// scene and let MainMenuManager populate them, rather than instantiating a prefab.
///
/// A row has three states, and the button label carries all of them:
///   equipped -> "EQUIPPED", button disabled
///   owned    -> "EQUIP"
///   not owned-> the price, disabled if the player can't afford it
/// </summary>
public class SkinEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [Tooltip("Optional - leave empty until skin art exists. Falls back to Preview Colour.")]
    [SerializeField] private Image iconImage;
    [Tooltip("The buy / equip button for this row.")]
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionLabel;
    [Tooltip("Optional highlight shown on whichever skin is currently equipped.")]
    [SerializeField] private GameObject equippedHighlight;

    /// <param name="onPressed">Called when the row's button is clicked. MainMenuManager decides
    /// whether that means buy or equip, then refreshes the whole list.</param>
    public void Setup(SkinDefinition skin, Action onPressed)
    {
        gameObject.SetActive(skin != null);
        if (skin == null) return;

        bool owned = SkinShop.IsOwned(skin);
        bool equipped = SkinShop.IsEquipped(skin);
        bool affordable = SkinShop.CanAfford(skin);

        if (nameText != null) nameText.text = skin.displayName;
        if (descriptionText != null) descriptionText.text = skin.description + (skin.UsesSetRewards ? "\n" + SkinShop.RequirementLabel(skin) : "");

        if (iconImage != null)
        {
            // No skin art yet - show the placeholder swatch instead of Unity's blank white Image,
            // so the rows still read as different skins.
            iconImage.sprite = skin.icon;
            iconImage.color = skin.icon != null ? Color.white : skin.previewColor;
        }

        if (actionLabel != null)
        {
            if (equipped) actionLabel.text = "EQUIPPED";
            else actionLabel.text = SkinShop.ActionLabel(skin);
        }

        if (actionButton != null)
        {
            // Nothing to do on the skin you're already wearing, and nothing to do on one you
            // can't afford - in both cases the button goes dead rather than failing on click.
            actionButton.interactable = !equipped && (owned ? SkinShop.CanEquip(skin) : affordable);
            actionButton.onClick.RemoveAllListeners();
            if (onPressed != null) actionButton.onClick.AddListener(() => onPressed());
        }

        if (equippedHighlight != null) equippedHighlight.SetActive(equipped);
    }
}
