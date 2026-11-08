#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class HeritageReelKaratigRelease
{
 const string Root="Assets/MalolosRush/Art/Reels/Resources/ReelModels/karatig_release_v01/";
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Karatig release with game vehicle")]
 public static void Apply()
 {
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Karatig_Reel.fbx");
  var d=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Karatig.asset");
  if(!source||!d)throw new System.Exception("Missing Karatig release or reel");
  var stage=new GameObject("Reel_Karatig_Street");var model=Object.Instantiate(source,stage.transform);
  var jeep=model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="KARATIG_Animated_Root");if(!jeep)throw new System.Exception("Release vehicle not found");Object.DestroyImmediate(jeep.gameObject);
  var shader=Shader.Find("Universal Render Pipeline/Lit");var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"StreetPalette.mat");if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,Root+"StreetPalette.mat");}mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Karatig_Reel.fbm/T_Karatig_Palette.png"));
  foreach(var r in model.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(x=>mat).ToArray();
  PrefabUtility.SaveAsPrefabAsset(stage,Root+"Reel_Karatig_Street.prefab");Object.DestroyImmediate(stage);
  var gameVehicle=Resources.Load<GameObject>("ReelModels/karatig/Reel_Main_05_Malolos_Karatig_Incoming_Game_v01");if(!gameVehicle)throw new System.Exception("Game Karatig reel copy missing");
  var vehicle=new GameObject("Reel_Game_Karatig_Forward");var visual=Object.Instantiate(gameVehicle,vehicle.transform);visual.transform.localRotation=Quaternion.Euler(0,180,0);PrefabUtility.SaveAsPrefabAsset(vehicle,Root+"Reel_Game_Karatig_Forward.prefab");Object.DestroyImmediate(vehicle);
  d.stagePrefab=null;d.stageResource="ReelModels/karatig_release_v01/Reel_Karatig_Street";d.fitSize=0;d.stageOffset=Vector3.zero;d.stageYaw=0;d.stageShots="";d.props=new HeritageReelDefinition.Prop[0];d.actors=new HeritageReelDefinition.Actor[0];d.bigGround=false;d.backdrop=new Color(.53f,.73f,.85f);d.cinematic=true;
  d.ambient=new[]{new HeritageReelDefinition.Ambient{kind=HeritageReelDefinition.Ambient.Kind.PassingProp,resource="ReelModels/karatig_release_v01/Reel_Game_Karatig_Forward",pos=new Vector3(0,0,-5),to=new Vector3(0,0,3),size=3.4f,travelTime=12.8f,shots="1-4"}};
  var starts=new[]{new Vector3(2.2f,3.2f,8.5f),new Vector3(2.3f,1.9f,5.8f),new Vector3(5f,1.9f,.9f),new Vector3(5.7f,3f,9.1f)};var ends=new[]{new Vector3(2.8f,2.7f,8f),new Vector3(2f,1.8f,5.4f),new Vector3(4.9f,1.8f,.6f),new Vector3(5.1f,2.7f,8.3f)};var heights=new[]{1.55f,1.1f,1.15f,1.2f};
  string[] captions={"Meet the Karatig: Malolos's compact jeepney.","Its shorter body carries passengers around the city.","Karatig means nearby places or barangays.","In 2025, Karatig jeepneys also carried visitors to Malolos heritage sites."};
  string[] citations={"Philippine Information Agency, 2025","DOTr Malolos EIS, 2018","DOTr Malolos EIS, 2018","Philippine Information Agency, 2025"};
  d.shots=new HeritageReelDefinition.Shot[4];for(int i=0;i<4;i++){var from=new Vector3(0,0,-5+2*i);var to=from+Vector3.forward*2;d.shots[i]=new HeritageReelDefinition.Shot{duration=3.2f,camFrom=from+starts[i],camTo=to+ends[i],lookFrom=from+Vector3.up*heights[i],lookTo=to+Vector3.up*heights[i],fov=i==2?70:50,caption=captions[i],cite=citations[i],sway=.003f};}
  d.endCaption="A familiar ride connecting Malolos and its heritage.";d.sourceLine="Sources: PIA (2025); DOTr Malolos EIS (2018)";d.sourceUrls=new[]{"https://pia.gov.ph/news/tradisyunal-na-jeep-bilang-tourist-shuttle-sa-malolos/","https://eia.emb.gov.ph/wp-content/uploads/2018/05/MCRP-EISR-DOTr-Malolos.pdf"};d.sourceNotes="Release street is illustrative. Vehicle is the reel copy of the in-game Karatig. PIA describes a 2025 tourism shuttle; DOTr EIS describes local transport and the name.";EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();
 }
}
#endif
