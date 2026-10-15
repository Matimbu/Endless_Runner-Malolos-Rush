using UnityEngine;
namespace MalolosRush.RoundedAssets {
 public class RoundedPickupMotion : MonoBehaviour {
  public Transform visual;
  public float hoverHeight=.04f,hoverSpeed=1.8f,turnAngle=18f;
  Vector3 basePosition;Quaternion baseRotation;
  void Awake(){Capture();}
  public void Capture(){if(visual){basePosition=visual.localPosition;baseRotation=visual.localRotation;}}
  public void Sample(float time){if(!visual)return;float t=time*hoverSpeed;visual.localPosition=basePosition+Vector3.up*Mathf.Sin(t)*hoverHeight;visual.localRotation=baseRotation*Quaternion.Euler(0,Mathf.Sin(t*.55f)*turnAngle,0);}
  void Update(){Sample(Time.time);}
 }
}
