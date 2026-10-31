using System;using System.Collections.Generic;using UnityEngine;
namespace MalolosRush.Riding.SkinSwap {
 // Bake once per visual prefab. Runtime fitting uses cached transforms and contacts.
 public class RiderSkinBinding:MonoBehaviour {
  public Animator animator;
  public Transform hips,spine,chest,neck,head;
  public Transform leftUpperArm,leftForearm,leftHand,rightUpperArm,rightForearm,rightHand;
  public Transform leftThigh,leftShin,leftFoot,rightThigh,rightShin,rightFoot;
  public Transform leftIndex,rightIndex,leftThumb,rightThumb;
  public Transform[] leftFingers=new Transform[0],rightFingers=new Transform[0];
  [Serializable]public struct BonePose {public Transform bone;public Vector3 position,scale;public Quaternion rotation;}
  [HideInInspector]public BonePose[] bindPose=new BonePose[0];
  [HideInInspector]public Vector3 modelForward=Vector3.forward;
  [HideInInspector]public Vector3 leftPalm,rightPalm,leftSole,rightSole;
  [HideInInspector]public Vector3 leftFingerAxis,rightFingerAxis,leftPalmNormal,rightPalmNormal;
  [HideInInspector]public bool contactsBaked;
  public bool IsBaked=>contactsBaked&&bindPose!=null&&bindPose.Length>0;
  Transform Find(string mixamo,HumanBodyBones human){
   if(animator&&animator.avatar&&animator.avatar.isValid&&animator.avatar.isHuman){var t=animator.GetBoneTransform(human);if(t)return t;}
   foreach(var t in GetComponentsInChildren<Transform>(true)){string n=t.name;int colon=n.LastIndexOf(':');if(colon>=0)n=n.Substring(colon+1);if(string.Equals(n,mixamo,StringComparison.OrdinalIgnoreCase))return t;}return null;
  }
  public void AutoMap(){
   if(!animator)animator=GetComponentInChildren<Animator>(true);
   if(!hips)hips=Find("Hips",HumanBodyBones.Hips);if(!spine)spine=Find("Spine",HumanBodyBones.Spine);if(!chest)chest=Find("Spine2",HumanBodyBones.Chest);if(!neck)neck=Find("Neck",HumanBodyBones.Neck);if(!head)head=Find("Head",HumanBodyBones.Head);
   if(!leftUpperArm)leftUpperArm=Find("LeftArm",HumanBodyBones.LeftUpperArm);if(!leftForearm)leftForearm=Find("LeftForeArm",HumanBodyBones.LeftLowerArm);if(!leftHand)leftHand=Find("LeftHand",HumanBodyBones.LeftHand);
   if(!rightUpperArm)rightUpperArm=Find("RightArm",HumanBodyBones.RightUpperArm);if(!rightForearm)rightForearm=Find("RightForeArm",HumanBodyBones.RightLowerArm);if(!rightHand)rightHand=Find("RightHand",HumanBodyBones.RightHand);
   if(!leftThigh)leftThigh=Find("LeftUpLeg",HumanBodyBones.LeftUpperLeg);if(!leftShin)leftShin=Find("LeftLeg",HumanBodyBones.LeftLowerLeg);if(!leftFoot)leftFoot=Find("LeftFoot",HumanBodyBones.LeftFoot);
   if(!rightThigh)rightThigh=Find("RightUpLeg",HumanBodyBones.RightUpperLeg);if(!rightShin)rightShin=Find("RightLeg",HumanBodyBones.RightLowerLeg);if(!rightFoot)rightFoot=Find("RightFoot",HumanBodyBones.RightFoot);
   if(!leftIndex)leftIndex=Find("LeftHandIndex1",HumanBodyBones.LeftIndexProximal);if(!rightIndex)rightIndex=Find("RightHandIndex1",HumanBodyBones.RightIndexProximal);if(!leftThumb)leftThumb=Find("LeftHandThumb1",HumanBodyBones.LeftThumbProximal);if(!rightThumb)rightThumb=Find("RightHandThumb1",HumanBodyBones.RightThumbProximal);
   leftFingers=FingerChain("Left",true);rightFingers=FingerChain("Right",false);
  }
  Transform[] FingerChain(string side,bool left){var list=new List<Transform>();foreach(string digit in new[]{"Index","Middle","Ring","Pinky"})foreach(string joint in new[]{"1","2","3"}){
   string humanName=side+(digit=="Pinky"?"Little":digit)+(joint=="1"?"Proximal":joint=="2"?"Intermediate":"Distal");
   HumanBodyBones human;if(!Enum.TryParse(humanName,out human))continue;var t=Find(side+"Hand"+digit+joint,human);if(t)list.Add(t);
  }return list.ToArray();}
  public bool Validate(out string error){
   foreach(var t in new[]{hips,head,leftUpperArm,leftForearm,leftHand,rightUpperArm,rightForearm,rightHand,leftThigh,leftShin,leftFoot,rightThigh,rightShin,rightFoot})if(!t){error="Missing riding bones. Auto-map a Humanoid or Mixamo rig, or assign the bone fields manually.";return false;}
   error=null;return true;
  }
  public BonePose[] CapturePose(){var list=new List<BonePose>();foreach(var p in bindPose)list.Add(new BonePose{bone=p.bone,position=p.bone.localPosition,rotation=p.bone.localRotation,scale=p.bone.localScale});return list.ToArray();}
  public static void Restore(BonePose[] poses){if(poses==null)return;foreach(var p in poses)if(p.bone){p.bone.localPosition=p.position;p.bone.localRotation=p.rotation;p.bone.localScale=p.scale;}}
  public void RestoreBind(){Restore(bindPose);}
  public void Bake(){
   contactsBaked=false;AutoMap();string error;if(!Validate(out error))throw new InvalidOperationException(error);
   var skins=GetComponentsInChildren<SkinnedMeshRenderer>(true);if(skins.Length==0)throw new InvalidOperationException("Skin has no skinned mesh.");
   var matrices=new Dictionary<Transform,Matrix4x4>();foreach(var skin in skins){var poses=skin.sharedMesh.bindposes;for(int i=0;i<skin.bones.Length&&i<poses.Length;i++)if(skin.bones[i])matrices[skin.bones[i]]=skin.transform.localToWorldMatrix*poses[i].inverse;}
   var bones=new List<Transform>(matrices.Keys);bones.Sort((a,b)=>Depth(a).CompareTo(Depth(b)));var posesOut=new List<BonePose>();var previous=new List<BonePose>();
   foreach(var t in bones){var m=(t.parent?(matrices.ContainsKey(t.parent)?matrices[t.parent]:t.parent.localToWorldMatrix).inverse:Matrix4x4.identity)*matrices[t];posesOut.Add(new BonePose{bone=t,position=m.GetColumn(3),rotation=m.rotation,scale=m.lossyScale});previous.Add(new BonePose{bone=t,position=t.localPosition,rotation=t.localRotation,scale=t.localScale});}
   bindPose=posesOut.ToArray();RestoreBind();
   try{
    var right=(rightUpperArm.position-leftUpperArm.position).normalized;var up=(head.position-hips.position).normalized;modelForward=transform.InverseTransformDirection(Vector3.Cross(right,up).normalized);modelForward.y=0;modelForward.Normalize();
    leftPalm=Contact(skins,leftHand,false,Vector3.zero);rightPalm=Contact(skins,rightHand,false,Vector3.zero);leftSole=Contact(skins,leftFoot,true,right);rightSole=Contact(skins,rightFoot,true,-right);
    leftFingerAxis=leftIndex?leftHand.InverseTransformPoint(leftIndex.position):Vector3.up;rightFingerAxis=rightIndex?rightHand.InverseTransformPoint(rightIndex.position):Vector3.up;
    leftPalmNormal=leftThumb?-Vector3.Cross(leftFingerAxis,leftHand.InverseTransformPoint(leftThumb.position)).normalized:Vector3.forward;
    rightPalmNormal=rightThumb?Vector3.Cross(rightFingerAxis,rightHand.InverseTransformPoint(rightThumb.position)).normalized:Vector3.forward;
    contactsBaked=true;
   }finally{Restore(previous.ToArray());}
  }
  static int Depth(Transform t){int n=0;while(t.parent){n++;t=t.parent;}return n;}
  static float Weight(BoneWeight w,HashSet<int> ids){float v=0;if(ids.Contains(w.boneIndex0))v+=w.weight0;if(ids.Contains(w.boneIndex1))v+=w.weight1;if(ids.Contains(w.boneIndex2))v+=w.weight2;if(ids.Contains(w.boneIndex3))v+=w.weight3;return v;}
  static Vector3 Contact(SkinnedMeshRenderer[] skins,Transform bone,bool sole,Vector3 inward,bool withChildren=false){
   var points=new List<Vector3>();foreach(var skin in skins){if(!skin.sharedMesh.isReadable&&Application.isPlaying)throw new InvalidOperationException("Enable Read/Write on the model to bake palm and shoe contacts; it can be disabled after baking.");var ids=new HashSet<int>();for(int i=0;i<skin.bones.Length;i++)if(skin.bones[i]==bone||((sole||withChildren)&&skin.bones[i]&&skin.bones[i].IsChildOf(bone)))ids.Add(i);var vs=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;for(int i=0;i<vs.Length&&i<weights.Length;i++)if(Weight(weights[i],ids)>.45f)points.Add(skin.transform.TransformPoint(vs[i]));}
   if(points.Count==0&&!withChildren)return Contact(skins,bone,sole,inward,true); // auto-rigs can put every palm vertex on the finger bones
   if(points.Count==0)throw new InvalidOperationException("No weighted vertices for "+bone.name);
   float min=float.PositiveInfinity,max=float.NegativeInfinity;foreach(var p in points){min=Mathf.Min(min,p.y);max=Mathf.Max(max,p.y);}Vector3 average=Vector3.zero;int count=0;foreach(var p in points)if(!sole||p.y<=min+(max-min)*.08f){average+=p;count++;}average/=Mathf.Max(1,count);if(sole){inward.y=0;inward.Normalize();float near=float.PositiveInfinity,far=float.NegativeInfinity;foreach(var p in points)if(p.y<=min+(max-min)*.08f){float distance=Vector3.Dot(p,inward);near=Mathf.Min(near,distance);far=Mathf.Max(far,distance);}average+=inward*(far-near)*.30f;average.y=min;}return bone.InverseTransformPoint(average);
  }
 }
}
