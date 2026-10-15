using UnityEngine;
namespace Malolos.PowerUps.Style03 {
 public class Style03PickupHover : MonoBehaviour {
  public Transform visual;
  public float hoverHeight=.04f, hoverSpeed=1.8f, turnAngle=18f;
  Vector3 basePosition; Quaternion baseRotation;
  void Awake(){CaptureBase();}
  public void CaptureBase(){if(visual){basePosition=visual.localPosition;baseRotation=visual.localRotation;}}
  public void ApplyAtTime(float time){if(!visual)return;float t=time*hoverSpeed;float s=visual.parent?Mathf.Max(visual.parent.lossyScale.y,1e-4f):1f;visual.localPosition=basePosition+Vector3.up*(Mathf.Sin(t)*hoverHeight/s);visual.localRotation=Quaternion.Euler(0,Mathf.Sin(t*.55f)*turnAngle,0)*baseRotation;}
  void Update(){ApplyAtTime(Time.time);}
 }
}
