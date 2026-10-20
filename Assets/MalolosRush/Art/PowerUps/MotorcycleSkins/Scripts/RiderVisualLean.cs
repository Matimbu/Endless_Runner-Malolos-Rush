using UnityEngine;
namespace MalolosRush.Riding.SkinSwap {
 public class RiderVisualLean:MonoBehaviour {
  public Transform visual; public float maxAngle=12f;public float response=9f;
  float input;Quaternion baseRotation=Quaternion.identity;bool captured;
  void Awake(){CaptureBase();}
  public void CaptureBase(){if(visual){baseRotation=visual.localRotation;captured=true;}}
  public void SetSteer(float signedInput){input=Mathf.Clamp(signedInput,-1,1);}
  void LateUpdate(){if(!captured)CaptureBase();if(visual)visual.localRotation=Quaternion.Slerp(visual.localRotation,baseRotation*Quaternion.Euler(0,0,-input*maxAngle),1-Mathf.Exp(-response*Time.deltaTime));}
  public void ResetLean(){if(!captured)CaptureBase();input=0;if(visual)visual.localRotation=baseRotation;}
 }
}
