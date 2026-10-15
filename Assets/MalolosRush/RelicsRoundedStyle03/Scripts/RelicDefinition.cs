using UnityEngine;
namespace MalolosRush.Relics.Style03 {
 [CreateAssetMenu(menuName="Malolos Rush/Relic Definition")]
 public class RelicDefinition : ScriptableObject {
  public string relicId,displayName,landmark;
  [TextArea] public string description;
  public bool startingRelic;
  public Sprite inventoryIcon;
 }
}
