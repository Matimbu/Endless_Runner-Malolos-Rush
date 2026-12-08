using System.Linq;
using UnityEngine;
using UnityEditor;
using R = HeritageReelDefinition;
public static class HeritageReelKatipuneroFarmer
{
 const string Marker="NHCP: Ang Sigaw ng Pugadlawin (1984 marker)";
 const string Ncca="NCCA: Andres Bonifacio and the 1896 Revolution (2003)";
 const string Kat="ReelModels/_cast/Reel_Skin_Katipunero_SK_Katipunero_Mixamo_RideSkin 1";
 const string Farmer="ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";
 static R.Shot Shot(float duration,Vector3 from,Vector3 to,Vector3 look,string caption,string cite,R.Shot.Cut cut=R.Shot.Cut.Hard) => new R.Shot {duration=duration,camFrom=from,camTo=to,lookFrom=look,lookTo=look,fov=43,caption=caption,cite=cite,historic=true,transition=cut,sway=.008f,ease=R.Shot.EaseKind.Smooth};
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Katipunero and Farmer")]
 public static void Apply()
 {
 var r=AssetDatabase.LoadAssetAtPath<R>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Katipunero.asset");
 r.title="Katipunero & Farmer";r.era="August 1896 / symbolic reconstruction";
 r.stageResource="ReelModels/barasoain/Reel_Main_13_Barasoain_Church";r.stageShots="6";r.fitSize=40;r.animatorController=null;r.stageOffset=Vector3.zero;
 r.cinematic=true;r.filmGrain=true;r.bigGround=true;r.nearClip=.03f;
 r.groundColor=new Color(.42f,.47f,.32f);r.backdrop=new Color(.65f,.77f,.81f);
 r.actors=new[]{new R.Actor{label="KATIPUNERO",modelResource=Kat,shots="1,3-5",pos=new Vector3(-.65f,0,0),actions=new[]{new R.ActorAction{kind=R.ActorAction.Kind.RaiseHand,shot=4,at=.4f,duration=2}}},new R.Actor{label="FARMER",modelResource=Farmer,shots="1,3-5",pos=new Vector3(.65f,0,0),actions=new[]{new R.ActorAction{kind=R.ActorAction.Kind.Cheer,shot=5,at=.3f,duration=2.8f}}}};
 const string folder="Assets/MalolosRush/Art/Reels/Resources/ReelModels/katipunero_farmer";
 System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();
 var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.96f,.88f,.68f)};var mp=folder+"/Paper.mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(mp);if(existing!=null){Object.DestroyImmediate(mat);mat=existing;}else AssetDatabase.CreateAsset(mat,mp);
 for(int state=0;state<2;state++){
 var root=new GameObject(state==0?"Cedula":"TornCedula");
 for(int half=0;half<(state==0?1:2);half++){var p=GameObject.CreatePrimitive(PrimitiveType.Cube);p.transform.SetParent(root.transform,false);p.transform.localScale=new Vector3(state==0?.65f:.31f,.42f,.012f);p.transform.localPosition=state==0?Vector3.zero:new Vector3(half==0?-.25f:.25f,half==0?.06f:-.06f,0);p.transform.localRotation=Quaternion.Euler(0,0,state==0?0:half==0?12:-14);p.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(p.GetComponent<Collider>());}
 PrefabUtility.SaveAsPrefabAsset(root,folder+"/"+root.name+".prefab");Object.DestroyImmediate(root);
 }
 r.props=new[]{new R.Prop{resource="ReelModels/katipunero_farmer/Cedula",pos=new Vector3(0,1.2f,0),shots="2"},new R.Prop{resource="ReelModels/katipunero_farmer/TornCedula",pos=new Vector3(0,1.2f,.4f),shots="4-5"}};
 r.shots=new[]{
 Shot(4,new Vector3(-2,1.2f,5),new Vector3(0,1.3f,4),new Vector3(0,1,0),"Two outfits. One story of resistance.","Symbolic figures / not identified eyewitnesses"),
 Shot(4,new Vector3(.3f,1.4f,1.8f),new Vector3(0,1.2f,1.2f),new Vector3(0,1.2f,0),"A small piece of paper became a symbol of defiance.",Marker,R.Shot.Cut.InkWipe),
 Shot(5,new Vector3(2,1.1f,4),new Vector3(-1.3f,1.3f,3.8f),new Vector3(0,1,0),"The NHCP marker dates the decision to revolt to 23 August 1896.",Marker,R.Shot.Cut.TimeShift),
 Shot(4,new Vector3(0,1.2f,2),new Vector3(.2f,1.25f,1.3f),new Vector3(0,1.2f,.4f),"Bonifacio and fellow Katipuneros tore their cedulas.",Marker,R.Shot.Cut.Flash),
 Shot(5,new Vector3(-1.6f,1.1f,3.5f),new Vector3(1.8f,1.8f,4.5f),new Vector3(0,1,0),"Armed Katipunan groups also fought in Bulacan.",Ncca,R.Shot.Cut.Whip),
 Shot(5,new Vector3(0,8,37),new Vector3(5,12,48),new Vector3(0,5,0),"Continue the story at Barasoain in Malolos.","NHCP: Barasoain Church",R.Shot.Cut.TimeShift)};
 r.shots[0].historic=false;r.shots[2].dateCard="AUGUST 1896";r.shots[5].historic=false;
 r.endTitle="KATIPUNERO & FARMER";r.endCaption="Symbolic figures, shared resistance. Explore the history of Malolos.";
 r.sourceUrls=new[]{"https://philhistoricsites.nhcp.gov.ph/registry_database/ang-sigaw-ng-pugadlawin-1896/","https://ncca.gov.ph/about-culture-and-arts/in-focus/andres-bonifacio-and-the-1896-revolution/"};
 r.sourceLine="NHCP Pugadlawin marker; NCCA (2003)";
 r.sourceNotes="Generic Katipunero and farmer outfits symbolize participation, not named witnesses or verified Cry uniforms. Marker attribution used for 23 August; other historical accounts differ on date/location. Paper is an unlettered symbolic prop, not a facsimile. Cry is not relocated to Malolos. Existing Katipunero unlock retained; both playable skins untouched.";
 EditorUtility.SetDirty(r);
 var catalog=HeritageMuseumCatalog.Load();var e=catalog.entries.First(x=>x.id=="katipunero");e.displayName="Katipunero & Farmer";e.gridArt="Combined/KatipuneroFarmer_Square";e.featureArt=e.gridArt;e.wideArt="Combined/KatipuneroFarmer_Wide";e.teaser="Two outfits / shared resistance";
 catalog.entries=catalog.entries.Where(x=>x.id!="farmer"&&x.id!="macarthur").ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
 }
}
