using UnityEngine;
namespace MalolosRush.PowerUps.LocalizedStyle03 {
 // Visual wheel motion only. The game controller moves the bike root.
 public class MotorcycleWheelMotion : MonoBehaviour {
  public Transform frontWheel,rearWheel;
  public float wheelRadius=.297f;
  public bool followRootMovement=true;
  Vector3 previousPosition;float angle;
  Quaternion frontBase,rearBase;
  void Awake(){CaptureBase();}
  public void CaptureBase(){frontBase=frontWheel?frontWheel.localRotation:Quaternion.identity;rearBase=rearWheel?rearWheel.localRotation:Quaternion.identity;previousPosition=transform.position;}
  public void ApplyDistance(float meters){
   if(wheelRadius<=.001f)return;
   angle=Mathf.Repeat(angle+meters/wheelRadius*Mathf.Rad2Deg,360f);
   var spin=Quaternion.AngleAxis(angle,Vector3.right);
   if(frontWheel)frontWheel.localRotation=frontBase*spin;
   if(rearWheel)rearWheel.localRotation=rearBase*spin;
  }
  void LateUpdate(){if(followRootMovement)ApplyDistance(Vector3.Dot(transform.position-previousPosition,transform.forward));previousPosition=transform.position;}
  public void ResetMotion(){angle=0;if(frontWheel)frontWheel.localRotation=frontBase;if(rearWheel)rearWheel.localRotation=rearBase;previousPosition=transform.position;}
 }
}
