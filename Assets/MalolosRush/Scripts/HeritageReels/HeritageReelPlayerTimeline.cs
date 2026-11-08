using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

public sealed partial class HeritageReelPlayer
{
 PlayableDirector masterDirector;
 readonly HashSet<string> masterAnimatedLabels=new HashSet<string>();
 Component masterVirtualCamera,masterBrain;
 static int masterChannelCounter;
 Image masterFade;
 bool masterPaused;
 void BuildMasterTimeline()
 {
  if(def.musicTimeline==null)return;
  masterDirector=gameObject.AddComponent<PlayableDirector>();
  masterDirector.playableAsset=def.musicTimeline;masterDirector.timeUpdateMode=DirectorUpdateMode.DSPClock;masterDirector.extrapolationMode=DirectorWrapMode.Hold;masterDirector.playOnAwake=false;
  foreach(var track in def.musicTimeline.GetOutputTracks())
  {
   if(track is AudioTrack)masterDirector.SetGenericBinding(track,reelMusic);
   if(track is AnimationTrack && figureByLabel.TryGetValue(track.name,out var figure) && figure.rig!=null)
   {
    if(figure.rig.graph.IsValid())figure.rig.graph.Destroy();
    var animator=figure.rig.anim;animator.enabled=true;animator.applyRootMotion=false;
    masterDirector.SetGenericBinding(track,animator);masterAnimatedLabels.Add(track.name);
   }
  }
  // Cinemachine is loaded reflectively so an interrupted package import cannot break all game scripts.
  var cameraType=Type.GetType("Unity.Cinemachine.CinemachineCamera, Unity.Cinemachine");
  var brainType=Type.GetType("Unity.Cinemachine.CinemachineBrain, Unity.Cinemachine");
  if(cameraType!=null && brainType!=null)
  {
   var go=new GameObject("Reel Cinemachine Camera");go.transform.SetParent(transform,false);masterVirtualCamera=go.AddComponent(cameraType);masterBrain=cam.gameObject.AddComponent(brainType);
   uint channel=1u<<((masterChannelCounter++%30)+1);
   var outputField=cameraType.GetField("OutputChannel");var channelField=brainType.GetField("ChannelMask");
   if(outputField!=null)outputField.SetValue(masterVirtualCamera,Enum.ToObject(outputField.FieldType,channel));
   if(channelField!=null)channelField.SetValue(masterBrain,Enum.ToObject(channelField.FieldType,channel));
   var mode=brainType.GetField("UpdateMethod");if(mode!=null)mode.SetValue(masterBrain,Enum.Parse(mode.FieldType,"ManualUpdate"));
  }
  else Debug.LogWarning("Cinemachine package is not loaded yet; soundtrack clock remains active with the existing camera.");
  masterFade=MalolosUI.Img(flashImg.transform.parent,"Soundtrack final fade",null,Color.clear,false);MalolosUI.Stretch(masterFade.rectTransform);
 }
 void RestartMasterTimeline(){if(masterDirector==null)return;masterDirector.Stop();masterDirector.time=0;masterDirector.Evaluate();masterPaused=false;if(masterFade!=null)masterFade.color=Color.clear;masterDirector.Play();}
 void SeekMasterTimeline(float value){if(masterDirector==null)return;masterDirector.time=value;masterDirector.Evaluate();if(Paused){masterDirector.Pause();masterPaused=true;}}
 void PauseMasterTimeline(){if(masterDirector==null)return;masterDirector.Pause();if(masterFade!=null)masterFade.color=Color.clear;endPanel.SetAsLastSibling();}
 void UpdateMasterTimelinePause()
 {
  if(masterDirector==null||done)return;
  if(Paused&&!masterPaused){masterDirector.Pause();masterPaused=true;}
  else if(!Paused&&masterPaused){masterDirector.Play();masterPaused=false;}
 }
 void UpdateTimelineMusicVolume()
 {
  var m=AudioManager.Instance;float level=m==null?1f:(m.IsMuted||m.MusicMuted?0:m.MusicVolume);
  reelMusic.volume=def.musicVolume*level;reelMusic.pitch=1;
  if(masterFade!=null && !done)masterFade.color=new Color(0,0,0,Mathf.Clamp01((t-(def.TotalDuration-.22f))/.22f));
 }
 void ApplyMasterCamera()
 {
  if(masterVirtualCamera==null||masterBrain==null)return;
  masterVirtualCamera.transform.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);
  var lensField=masterVirtualCamera.GetType().GetField("Lens");
  if(lensField!=null){var lens=lensField.GetValue(masterVirtualCamera);lens.GetType().GetField("FieldOfView")?.SetValue(lens,cam.fieldOfView);lensField.SetValue(masterVirtualCamera,lens);}
  masterBrain.GetType().GetMethod("ManualUpdate",Type.EmptyTypes)?.Invoke(masterBrain,null);
 }
 void DestroyMasterTimeline(){if(masterDirector!=null)masterDirector.Stop();}
}



