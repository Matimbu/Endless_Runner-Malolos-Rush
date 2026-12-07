using UnityEngine;
namespace MalolosRush.Riding.SkinSwap {
 public class RiderVisualLean:MonoBehaviour {
  public Transform visual; public float maxAngle=12f;public float response=9f;
  // 7 Dec 2026 (DON: "the motorcycle jump - ramp up, not just lift it"): a nose-up / nose-down pitch (degrees, + = nose up) set by
  // MotorcycleRideController. Nose up turns on the rear wheel's road contact (a wheelie off a ramp), nose down on the front one.
  [Tooltip("Visual-local z of the rear wheel's road contact (nose-up pivot).")] public float rearContactZ=-.69f;
  [Tooltip("Visual-local z of the front wheel's road contact (nose-down pivot).")] public float frontContactZ=.70f;
  float input;float leanAngle;float pitch;Quaternion baseRotation=Quaternion.identity;Vector3 basePosition;bool captured;
  void Awake(){CaptureBase();}
  public void CaptureBase(){if(visual){baseRotation=visual.localRotation;basePosition=visual.localPosition;captured=true;}}
  public void SetSteer(float signedInput){input=Mathf.Clamp(signedInput,-1,1);}
  public void SetPitch(float degreesNoseUp){pitch=degreesNoseUp;}
  void LateUpdate(){
   if(!captured)CaptureBase();if(!visual)return;
   leanAngle=Mathf.Lerp(leanAngle,-input*maxAngle,1-Mathf.Exp(-response*Time.deltaTime));
   var pr=Quaternion.Euler(-pitch,0,0);
   visual.localRotation=baseRotation*pr*Quaternion.Euler(0,0,leanAngle);
   var p=new Vector3(0,0,pitch>=0?rearContactZ:frontContactZ);
   visual.localPosition=basePosition+baseRotation*(p-pr*p);   // keep the pivot wheel where it was
  }
  public void ResetLean(){if(!captured)CaptureBase();input=0;leanAngle=0;pitch=0;if(visual){visual.localRotation=baseRotation;visual.localPosition=basePosition;}}
 }
}
