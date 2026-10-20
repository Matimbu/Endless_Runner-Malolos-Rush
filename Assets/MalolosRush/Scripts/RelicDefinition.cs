using UnityEngine;

/// <summary>
/// Data for one collectible relic (one per Malolos landmark). Create an instance via
/// Assets > Create > Malolos Rush > Relic Definition for each landmark, and reference the
/// same asset from that landmark's RelicPickup (in GamePlay.unity), RelicManager's
/// All Relics list, and MainMenuManager's All Relics list (for the Achievements panel).
/// </summary>
[CreateAssetMenu(fileName = "NewRelic", menuName = "Malolos Rush/Relic Definition")]
public class RelicDefinition : ScriptableObject
{
    [Tooltip("Unique save key for this relic. Do NOT change once players may have unlocked " +
             "it, or their save data for it will be orphaned.")]
    public string relicId;

    public string relicName;

    [Tooltip("Landmark shown on the Relics screen. Leave empty to derive it from the relic " +
             "name (\"Barasoain Church Relic\" -> \"Barasoain Church\").")]
    public string landmark;

    [TextArea]
    public string description;

    [Tooltip("Optional - leave empty until relic art exists.")]
    public Sprite icon;

    [Tooltip("Which LandmarkZoneManager zone (0-based index) this relic belongs to. " +
             "Reference only, for placement/organization - not read by any script.")]
    public int landmarkZoneIndex;

    [Tooltip("Name of the skin this relic unlocks. Display-only for now - no skin-swap " +
             "system exists yet, this is just tracked so the Achievements panel can show it.")]
    public string unlocksSkinName;
}
