#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Reflection;
[InitializeOnLoad]
public static class StiSessionStart
{
 const string Key="MalolosRush.Session.StartBeforeSTI";
 static StiSessionStart(){EditorApplication.playModeStateChanged+=OnState;}
 public static void Enable(){BarasoainSessionStart.Disable();SessionState.SetBool(Key,true);}
 static void OnState(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))EditorApplication.delayCall+=Apply;}
 static void Apply(){if(!EditorApplication.isPlaying || !SessionState.GetBool(Key,false))return;var m=Object.FindFirstObjectByType<LandmarkZoneManager>();var t=Object.FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="Showcase_STICollege");if(m==null||t==null)return;var so=new SerializedObject(m);var zone=so.FindProperty("zones").GetArrayElementAtIndex(0);var original=zone.FindPropertyRelative("testStartAnchor").objectReferenceValue as Transform;if(original==null)return;var anchor=new GameObject("SessionOnly_STIApproach").transform;anchor.position=t.transform.position-original.forward*35f;anchor.position=new Vector3(original.position.x,original.position.y,anchor.position.z);anchor.rotation=original.rotation;zone.FindPropertyRelative("testStartAnchor").objectReferenceValue=anchor;so.ApplyModifiedPropertiesWithoutUndo();typeof(LandmarkZoneManager).GetMethod("JumpToZoneForTesting",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,new object[]{0});Debug.Log("STI session start "+anchor.position);}
}
#endif
