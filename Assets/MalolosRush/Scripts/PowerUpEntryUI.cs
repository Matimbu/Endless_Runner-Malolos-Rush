using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One power-up upgrade row in the Shop, mirroring SkinEntryUI's pre-placed-row pattern.
///
/// The button carries the state:
///   upgradeable      the cost, disabled when unaffordable
///   at max level     "MAX", disabled
///   not upgradeable  "INSTANT", disabled - the Ambulance, whose effect has no duration to extend
///
/// The Ambulance is shown rather than hidden so it's clear why it can't be upgraded, instead of
/// looking like a power-up someone forgot to add.
/// </summary>
public class PowerUpEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [Tooltip("Shows the level and what the current duration works out to.")]
    [SerializeField] private TMP_Text detailText;
    [Tooltip("Optional - falls back to Preview Colour while there's no icon art.")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Color previewColor = Color.white;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionLabel;

    public void Setup(PowerUpType type, float baseDuration, Action onPressed)
    {
        bool upgradeable = PowerUpUpgrades.IsUpgradeable(type);
        int level = PowerUpUpgrades.GetLevel(type);
        bool maxed = PowerUpUpgrades.IsMaxLevel(type);
        bool affordable = PowerUpUpgrades.CanAfford(type);

        if (nameText != null) nameText.text = PowerUpUpgrades.DisplayName(type);

        if (detailText != null)
        {
            if (!upgradeable)
            {
                detailText.text = type == PowerUpType.CrowdEvasion ? "Blocks one obstacle hit. Lasts until used." : "Clears the road instantly. Nothing to extend.";
            }
            else
            {
                float current = baseDuration * PowerUpUpgrades.GetDurationMultiplier(type);
                detailText.text = "Level " + level + " / " + PowerUpUpgrades.MaxLevel
                                + "   -   " + current.ToString("0.0") + "s";
            }
        }

        if (iconImage != null)
        {
            iconImage.color = previewColor;
        }

        if (actionLabel != null)
        {
            if (!upgradeable) actionLabel.text = type == PowerUpType.CrowdEvasion ? "1 HIT" : "INSTANT";
            else if (maxed) actionLabel.text = "MAX";
            else actionLabel.text = PowerUpUpgrades.GetUpgradeCost(type) + " COINS";
        }

        if (actionButton != null)
        {
            actionButton.interactable = upgradeable && !maxed && affordable;
            actionButton.onClick.RemoveAllListeners();
            if (onPressed != null) actionButton.onClick.AddListener(() => onPressed());
        }
    }
}
