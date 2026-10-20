using UnityEngine;
namespace MalolosRush.PowerUps.LocalizedStyle03 {
 [CreateAssetMenu(menuName="Malolos Rush/PowerUp Definition")]
 public class PowerUpDefinition : ScriptableObject {
  public string powerUpId,displayName;
  [TextArea] public string description;
  public Sprite inventoryIcon;
 }
}
