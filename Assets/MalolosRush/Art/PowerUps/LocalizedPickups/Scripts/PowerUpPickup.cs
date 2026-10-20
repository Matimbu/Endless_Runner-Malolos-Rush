using UnityEngine;
using UnityEngine.Events;
namespace MalolosRush.PowerUps.LocalizedStyle03 {
 public class PowerUpPickup : MonoBehaviour {
  public PowerUpDefinition definition;
  public GameObject visual;
  public Collider pickupTrigger;
  public string playerTag="Player";
  public UnityEvent<PowerUpDefinition> onCollected=new UnityEvent<PowerUpDefinition>();
  bool collected;
  public bool IsCollected=>collected;
  void OnTriggerEnter(Collider other){if(other.CompareTag(playerTag))TryCollect();}
  public bool TryCollect(){
   if(collected||!definition)return false;
   collected=true;if(pickupTrigger)pickupTrigger.enabled=false;if(visual)visual.SetActive(false);
   onCollected.Invoke(definition);return true;
  }
  public void ResetForPool(){collected=false;if(pickupTrigger)pickupTrigger.enabled=true;if(visual)visual.SetActive(true);GetComponent<PowerUpHover>()?.ApplyAtTime(0);}
 }
}
