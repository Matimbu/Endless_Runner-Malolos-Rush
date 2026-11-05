using UnityEngine;
public sealed partial class HeritageReelPlayer
{
 AudioSource stampSound;
 int activeStampShot=-1;
 void BuildStampSound(){var clip=Resources.Load<AudioClip>("ReelMusic/Myth_Session");if(clip==null)return;clip.LoadAudioData();stampSound=gameObject.AddComponent<AudioSource>();stampSound.clip=clip;stampSound.playOnAwake=false;stampSound.spatialBlend=0;stampSound.ignoreListenerPause=true;}
 void TickStampSound(bool seek)
 {
  if(stampSound==null)return;
  if(done){stampSound.Stop();return;}
  int selected=-1;float start=0;
  for(int i=0;i<def.shots.Length;i++)if(def.shots[i].stamp!=HeritageReelDefinition.Shot.Stamp.None && shotStarts[i]+.25f<=t){selected=i;start=shotStarts[i]+.25f;}
  if(selected<0){stampSound.Stop();activeStampShot=-1;return;}
  bool myth=def.shots[selected].stamp==HeritageReelDefinition.Shot.Stamp.Myth;float duration=myth?4.75f:4.8f;float elapsed=(t-start)/PlaybackRate;
  if(elapsed>=duration){stampSound.Stop();activeStampShot=selected;return;}
  if(selected!=activeStampShot||seek){stampSound.Play();stampSound.time=(myth?0:4.8f)+elapsed;if(Paused)stampSound.Pause();activeStampShot=selected;}
  if(Paused&&stampSound.isPlaying)stampSound.Pause();else if(!Paused&&!stampSound.isPlaying)stampSound.UnPause();
  var m=AudioManager.Instance;stampSound.volume=def.musicVolume*(m==null?1:(m.IsMuted||m.SfxMuted?0:m.SfxVolume));
 }
}
