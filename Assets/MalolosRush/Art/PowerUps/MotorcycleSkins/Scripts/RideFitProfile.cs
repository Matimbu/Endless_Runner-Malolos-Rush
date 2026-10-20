using UnityEngine;
namespace MalolosRush.Riding.SkinSwap {
 [CreateAssetMenu(menuName="Malolos Rush/Riding/Skin Fit Profile")]
 public class RideFitProfile:ScriptableObject {
  [Tooltip("Normalize leg-chain length; source prefab scale is preserved when the ride ends.")]
  public bool autoScale=true;
  public float legLength=.74f,scaleMultiplier=1f,torsoLean=24f;
  public bool autoLean=true;public float maxTorsoLean=36f;
  public Vector3 pelvisOffset=Vector3.zero;
  [Tooltip("Contact corrections in bike-local meters, along the bone's local axes.")]
  public Vector3 leftPalmOffset=Vector3.zero,rightPalmOffset=Vector3.zero;
  public Vector3 leftSoleOffset=Vector3.zero,rightSoleOffset=Vector3.zero;
  public Vector3 handEuler=Vector3.zero,footEuler=Vector3.zero;
  [Range(0,90)]public float fingerCurl=48f;
 }
}
