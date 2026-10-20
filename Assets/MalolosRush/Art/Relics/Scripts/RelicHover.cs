using UnityEngine;
namespace MalolosRush.Relics.Style03 {
 public class RelicHover : MonoBehaviour {
  public Transform visual;
  public float height=.045f,speed=1.8f,yaw=18f;
  Vector3 basePosition;Quaternion baseRotation;
  void Awake(){CaptureBase();}
  public void CaptureBase(){if(visual){basePosition=visual.localPosition;baseRotation=visual.localRotation;}}
  public void ApplyAtTime(float time){if(!visual)return;float t=time*speed;visual.localPosition=basePosition+Vector3.up*Mathf.Sin(t)*height;visual.localRotation=baseRotation*Quaternion.Euler(0,Mathf.Sin(t*.55f)*yaw,Mathf.Sin(t*.7f)*2f);}
  void Update(){ApplyAtTime(Time.time);}
 }
}
