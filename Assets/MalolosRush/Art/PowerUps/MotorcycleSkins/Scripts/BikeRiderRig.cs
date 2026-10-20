using System;using UnityEngine;
namespace MalolosRush.Riding.SkinSwap {
 [DefaultExecutionOrder(100)]
 public class BikeRiderRig:MonoBehaviour {
  public Transform riderMount,seat,leftGrip,rightGrip,leftPeg,rightPeg,leftElbow,rightElbow,leftKnee,rightKnee;
  [Tooltip("Normal player visual parent. Existing skins infer this on attach; swapped skins return here when the ride ends.")]
  public Transform returnMount;
  public RiderSkinBinding skin;public RideFitProfile profile;public bool rideOnStart;
  public bool IsRiding=>riding;public float MaxContactError{get;private set;}public string LastError{get;private set;}
  float resolvedLean;public float ResolvedTorsoLean=>resolvedLean;
  bool riding,animatorEnabled;RiderSkinBinding.BonePose[] savedBones;
  Transform originalParent;Vector3 originalPosition,originalScale;Quaternion originalRotation;
  GameObject ownedSkin;
  void Start(){if(rideOnStart)EnterRide();}
  void OnDisable(){ExitRide();}
  void LateUpdate(){if(riding)ApplyPoseNow();}
  static bool ValidProfile(RideFitProfile p)=>p&&p.legLength>.01f&&p.scaleMultiplier>0&&!float.IsNaN(p.legLength)&&!float.IsInfinity(p.legLength)&&!float.IsNaN(p.scaleMultiplier)&&!float.IsInfinity(p.scaleMultiplier);
  public bool EnterRide(){
   if(riding)return true;LastError=null;
   if(!ValidProfile(profile)){LastError="Fit scale and leg length must be positive and finite.";return false;}
   if(!skin||!profile||!riderMount||!seat||!leftGrip||!rightGrip||!leftPeg||!rightPeg||!leftElbow||!rightElbow||!leftKnee||!rightKnee){LastError="Assign a baked skin, fit profile and every bike target.";return false;}
   string error;if(!skin.Validate(out error)){LastError=error;return false;}
   if(!skin.IsBaked){LastError="Bake this skin's binding once in the Inspector before riding.";return false;}
   if(!skin.gameObject.scene.IsValid()){LastError="Use a skin instance, or use SwapSkin with a prepared prefab.";return false;}
   savedBones=skin.CapturePose();originalParent=skin.transform.parent;originalPosition=skin.transform.localPosition;originalScale=skin.transform.localScale;originalRotation=skin.transform.localRotation;
   if(!returnMount&&originalParent&&originalParent!=riderMount&&!originalParent.IsChildOf(riderMount))returnMount=originalParent;
   animatorEnabled=skin.animator&&skin.animator.enabled;if(skin.animator)skin.animator.enabled=false;
   skin.transform.SetParent(riderMount,false);skin.transform.localPosition=Vector3.zero;skin.transform.localRotation=Quaternion.FromToRotation(skin.modelForward,Vector3.forward);skin.transform.localScale=originalScale;skin.RestoreBind();
   riding=true;if(!ReFit()){StopRide(false);return false;}return true;
  }
  float LocalDistance(Transform a,Transform b)=>Vector3.Distance(riderMount.InverseTransformPoint(a.position),riderMount.InverseTransformPoint(b.position));
  bool NormalizeScale(){
   skin.transform.localScale=originalScale;skin.RestoreBind();
   float length=(LocalDistance(skin.leftThigh,skin.leftShin)+LocalDistance(skin.leftShin,skin.leftFoot)+LocalDistance(skin.rightThigh,skin.rightShin)+LocalDistance(skin.rightShin,skin.rightFoot))*.5f;
   if(length<.0001f){LastError="The leg chain has zero length or invalid import units.";return false;}
   float factor=(profile.autoScale?Mathf.Clamp(profile.legLength/length,.1f,10f):1)*Mathf.Max(.01f,profile.scaleMultiplier);skin.transform.localScale=originalScale*factor;return true;
  }
  public void ExitRide(){StopRide(true);}
  void StopRide(bool resetVisual){
   if(!riding)return;riding=false;
   if(skin){skin.transform.SetParent(originalParent,false);skin.transform.localPosition=originalPosition;skin.transform.localRotation=originalRotation;skin.transform.localScale=originalScale;RiderSkinBinding.Restore(savedBones);if(skin.animator)skin.animator.enabled=animatorEnabled;}
   savedBones=null;
   if(resetVisual){var lean=GetComponent<RiderVisualLean>();if(lean)lean.ResetLean();var wheels=GetComponent<MotorcycleWheelMotion>();if(wheels)wheels.ResetMotion();}
  }
  // Existing visual objects are returned to their parent/state on exit; they are not destroyed.
  public bool AttachSkin(RiderSkinBinding binding,RideFitProfile fit){
   if(!binding||!ValidProfile(fit)){LastError="Skin or valid fit profile missing.";return false;}string error;if(!binding.Validate(out error)||!binding.IsBaked){LastError=error??"Skin binding has not been baked.";return false;}
   var previousSkin=skin;var previousProfile=profile;bool previousRide=riding;StopRide(false);skin=binding;profile=fit;if(EnterRide()){if(previousSkin&&previousSkin!=binding)previousSkin.gameObject.SetActive(false);return true;}string failure=LastError;skin=previousSkin;profile=previousProfile;if(previousRide)EnterRide();LastError=failure;return false;
  }
  // Visual-only prefab convenience. An invalid candidate leaves the current skin riding.
  public bool SwapSkin(GameObject prefab,RideFitProfile fit){
   if(!prefab||!ValidProfile(fit)){LastError="Skin prefab or valid profile missing.";return false;}
   var candidate=Instantiate(prefab,returnMount?returnMount:riderMount,false);candidate.SetActive(true);var binding=candidate.GetComponent<RiderSkinBinding>();string error=null;
   if(!binding||!binding.Validate(out error)||!binding.IsBaked){DestroyOwned(candidate);LastError=error??"Prefab needs a baked RiderSkinBinding on its root.";return false;}
   var oldOwned=ownedSkin;var oldBinding=skin;bool success=AttachSkin(binding,fit);if(!success){DestroyOwned(candidate);return false;}ownedSkin=candidate;if(oldBinding&&oldBinding!=binding)oldBinding.gameObject.SetActive(false);if(oldOwned)DestroyOwned(oldOwned);return true;
  }
  static void DestroyOwned(GameObject o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
  static float ReachRatio(Transform upper,Transform lower,Transform end){float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,end.position);return length>.00001f?Vector3.Distance(upper.position,end.position)/length:1;}
  public bool ReFit(){
   if(!riding||!ValidProfile(profile)||!NormalizeScale())return false;resolvedLean=Mathf.Clamp(profile.torsoLean,0,75);ApplyPoseNow();
   if(profile.autoLean){float maximum=Mathf.Clamp(profile.maxTorsoLean,resolvedLean,75);while(resolvedLean<maximum&&(MaxContactError>.01f||Mathf.Max(ReachRatio(skin.leftUpperArm,skin.leftForearm,skin.leftHand),ReachRatio(skin.rightUpperArm,skin.rightForearm,skin.rightHand))>.96f)){resolvedLean=Mathf.Min(maximum,resolvedLean+2);ApplyPoseNow();}}
   return true;
  }
  public void ApplyPoseNow(){
   if(!riding||!skin)return;skin.RestoreBind();
   var space=seat.parent;skin.transform.position+=seat.TransformPoint(profile.pelvisOffset)-skin.hips.position;
   Quaternion footL=skin.leftFoot.rotation,footR=skin.rightFoot.rotation;
   // Set the actual pelvis-to-shoulder angle; imported spines have different rest curves.
   Vector3 torso=(skin.leftUpperArm.position+skin.rightUpperArm.position)*.5f-skin.hips.position;
   float bindAngle=Mathf.Atan2(Vector3.Dot(torso,space.forward),Vector3.Dot(torso,space.up))*Mathf.Rad2Deg;
   float tilt=resolvedLean-bindAngle;Turn(skin.hips,space.right,tilt);
   if(skin.neck)Turn(skin.neck,space.right,-tilt*.5f);Turn(skin.head,space.right,-tilt*(skin.neck ? .5f : 1f));
   footL=space.rotation*profileFoot(space,footL);footR=space.rotation*profileFoot(space,footR);
   FitFoot(skin.leftThigh,skin.leftShin,skin.leftFoot,leftPeg,leftKnee,AdjustedContact(skin.leftFoot,skin.leftSole,profile.leftSoleOffset),footL);
   FitFoot(skin.rightThigh,skin.rightShin,skin.rightFoot,rightPeg,rightKnee,AdjustedContact(skin.rightFoot,skin.rightSole,profile.rightSoleOffset),footR);
   FitHand(skin.leftUpperArm,skin.leftForearm,skin.leftHand,leftGrip,leftElbow,AdjustedContact(skin.leftHand,skin.leftPalm,profile.leftPalmOffset),skin.leftFingerAxis,skin.leftPalmNormal,skin.leftFingers);
   FitHand(skin.rightUpperArm,skin.rightForearm,skin.rightHand,rightGrip,rightElbow,AdjustedContact(skin.rightHand,skin.rightPalm,profile.rightPalmOffset),skin.rightFingerAxis,skin.rightPalmNormal,skin.rightFingers);
   MaxContactError=Mathf.Max(Mathf.Max(Vector3.Distance(skin.leftHand.TransformPoint(AdjustedContact(skin.leftHand,skin.leftPalm,profile.leftPalmOffset)),leftGrip.position),Vector3.Distance(skin.rightHand.TransformPoint(AdjustedContact(skin.rightHand,skin.rightPalm,profile.rightPalmOffset)),rightGrip.position)),Mathf.Max(Vector3.Distance(skin.leftFoot.TransformPoint(AdjustedContact(skin.leftFoot,skin.leftSole,profile.leftSoleOffset)),leftPeg.position),Vector3.Distance(skin.rightFoot.TransformPoint(AdjustedContact(skin.rightFoot,skin.rightSole,profile.rightSoleOffset)),rightPeg.position)));
  }
  Vector3 AdjustedContact(Transform bone,Vector3 baked,Vector3 meters){
   float unit=Mathf.Abs(riderMount.lossyScale.x);Vector3 scale=bone.lossyScale;
   return baked+new Vector3(meters.x*unit/Mathf.Max(Mathf.Abs(scale.x),.000001f),meters.y*unit/Mathf.Max(Mathf.Abs(scale.y),.000001f),meters.z*unit/Mathf.Max(Mathf.Abs(scale.z),.000001f));
  }
  Quaternion profileFoot(Transform space,Quaternion rotation){return Quaternion.Inverse(space.rotation)*rotation*Quaternion.Euler(profile.footEuler);}
  static void Turn(Transform bone,Vector3 axis,float degrees){bone.rotation=Quaternion.AngleAxis(degrees,axis)*bone.rotation;}
  void FitFoot(Transform upper,Transform lower,Transform end,Transform target,Transform pole,Vector3 contact,Quaternion rotation){
   Vector3 offset=rotation*Vector3.Scale(contact,end.lossyScale);SolveTwoBone(upper,lower,end,target.position-offset,pole.position);end.rotation=rotation;
  }
  void FitHand(Transform upper,Transform lower,Transform end,Transform target,Transform pole,Vector3 contact,Vector3 finger,Vector3 normal,Transform[] fingers){
   Quaternion localFrame=Quaternion.LookRotation(finger,normal);Quaternion rotation=Quaternion.LookRotation(target.forward,-target.up)*Quaternion.Inverse(localFrame)*Quaternion.Euler(profile.handEuler);
   Vector3 offset=rotation*Vector3.Scale(contact,end.lossyScale);SolveTwoBone(upper,lower,end,target.position-offset,pole.position);end.rotation=rotation;
   for(int i=0;i<fingers.Length;i++)if(fingers[i])Turn(fingers[i],target.right,profile.fingerCurl*(i%3==0?1:i%3==1?.7f:.45f));
  }
  public static void SolveTwoBone(Transform upper,Transform lower,Transform end,Vector3 goal,Vector3 pole){
   Vector3 a=upper.position,b=lower.position,c=end.position;float l1=(b-a).magnitude,l2=(c-b).magnitude;if(l1<.000001f||l2<.000001f)return;
   Vector3 v=goal-a;float raw=v.magnitude;if(raw<.000001f)return;Vector3 forward=v/raw;float d=Mathf.Clamp(raw,Mathf.Abs(l1-l2)+.000001f,l1+l2-.000001f);
   float along=(l1*l1-l2*l2+d*d)/(2*d),height=Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));Vector3 perp=Vector3.ProjectOnPlane(pole-a,forward);if(perp.sqrMagnitude<.00000001f)perp=Vector3.Cross(forward,Vector3.right);if(perp.sqrMagnitude<.00000001f)perp=Vector3.Cross(forward,Vector3.up);
   Vector3 bend=a+forward*along+perp.normalized*height;upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,bend-upper.position)*upper.rotation;
   lower.rotation=Quaternion.FromToRotation(end.position-lower.position,goal-lower.position)*lower.rotation;
  }
  void OnDrawGizmosSelected(){Draw(seat,Color.yellow);Draw(leftGrip,Color.cyan);Draw(rightGrip,Color.cyan);Draw(leftPeg,Color.green);Draw(rightPeg,Color.green);Draw(leftKnee,Color.magenta);Draw(rightKnee,Color.magenta);}
  static void Draw(Transform t,Color color){if(t){Gizmos.color=color;Gizmos.DrawWireSphere(t.position,.025f);}}
 }
}
