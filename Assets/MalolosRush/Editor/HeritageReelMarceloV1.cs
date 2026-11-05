#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HeritageReelMarceloV1
{
 const string Root="Assets/MalolosRush/Art/Reels/Resources/ReelModels/marcelo_statue/";
 static Material Mat(string name,Color color,float metal=0) { var p=Root+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.color=color;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.28f);return m; }
 static void Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());}
 static HeritageReelDefinition.Shot S(float seconds,Vector3 from,Vector3 to,Vector3 look, float fov,string caption,HeritageReelDefinition.Shot.Cut cut=HeritageReelDefinition.Shot.Cut.Hard) => new HeritageReelDefinition.Shot {duration=seconds,camFrom=from,camTo=to,lookFrom=look,lookTo=look,fov=fov,caption=caption,transition=cut,ease=HeritageReelDefinition.Shot.EaseKind.Smooth,sway=.006f};
 [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Marcelo Statue v1")]
 public static void Apply()
 {
 var school=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(t=>t.name=="HighSchool");if(school==null)throw new System.Exception("Open GamePlay scene first.");
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Marcelo_Static.fbx");
 var bronze=Mat("Bronze",new Color(.26f,.19f,.105f),.5f);
 var statue=Object.Instantiate(model);statue.name="Marcelo_Static";
 foreach(var a in statue.GetComponentsInChildren<Animator>(true))Object.DestroyImmediate(a);
 foreach(var r in statue.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(_=>bronze).ToArray();
 var renderers=statue.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);statue.transform.localScale*=2.3f/b.size.y;
 b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);statue.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
 var statuePrefab=PrefabUtility.SaveAsPrefabAsset(statue,Root+"Marcelo_Static.prefab");Object.DestroyImmediate(statue);
 var pedestal=school.Find("Pedestal");var origin=new Vector3(pedestal.position.x,0,pedestal.position.z);
 var copy=Object.Instantiate(school.gameObject);copy.name="School_Monument_Reel";copy.transform.position=Vector3.zero; foreach(Transform child in copy.transform) child.position-=origin;
 foreach(var mb in copy.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(mb);
 foreach(var col in copy.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(col);
 foreach(var t in copy.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Statue_Body"||t.name=="Statue_Head").ToArray())Object.DestroyImmediate(t.gameObject);
 var schoolStatue=(GameObject)PrefabUtility.InstantiatePrefab(statuePrefab);schoolStatue.transform.SetParent(copy.transform,true);schoolStatue.transform.localPosition=new Vector3(0,2.8f,0);
 Box(copy.transform,"School_Sky",new Vector3(0,20,-45),new Vector3(250,80,.3f),Mat("School_Sky",new Color(.32f,.45f,.6f))); PrefabUtility.SaveAsPrefabAsset(copy,Root+"School_Monument_Reel.prefab");Object.DestroyImmediate(copy);
 var set=new GameObject("Portrait_Set");var stone=Mat("Pedestal",new Color(.28f,.23f,.19f));var dark=Mat("Backdrop",new Color(.018f,.024f,.035f));
 Box(set.transform,"Pedestal",new Vector3(0,.6f,0),new Vector3(1.55f,1.2f,1.35f),stone);
 Box(set.transform,"Foot",new Vector3(0,.1f,0),new Vector3(2,.2f,1.7f),stone);
 Box(set.transform,"Backdrop",new Vector3(0,5,-3),new Vector3(22,12,.3f),dark);
 Box(set.transform,"Floor",new Vector3(0,-.08f,0),new Vector3(25,.15f,25),dark);
 var hero=(GameObject)PrefabUtility.InstantiatePrefab(statuePrefab);hero.transform.SetParent(set.transform,false);hero.transform.localPosition=new Vector3(0,1.2f,0);
 for(int i=0;i<2;i++){var lamp=new GameObject("Portrait_Light");lamp.transform.SetParent(set.transform,false);lamp.transform.localPosition=i==0?new Vector3(-2,4,2):new Vector3(1.5f,3,-1);var l=lamp.AddComponent<Light>();l.type=LightType.Point;l.range=9;l.intensity=i==0?15:12;l.color=i==0?new Color(1,.76f,.45f):new Color(.35f,.55f,1);}
 PrefabUtility.SaveAsPrefabAsset(set,Root+"Portrait_Set.prefab");Object.DestroyImmediate(set);
 const string asset="Assets/MalolosRush/UI/Resources/HeritageReels/Reel_MarceloStatue.asset";var reel=AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(asset);if(reel==null){reel=ScriptableObject.CreateInstance<HeritageReelDefinition>();AssetDatabase.CreateAsset(reel,asset);}else System.IO.File.Copy(asset,"_Backups/2026-11-04_Marcelo_reel/Reel_MarceloStatue.asset.bak",true);
 reel.reelId="marcelo_statue";reel.title="The Figure at the School";reel.era="A statue portrait";reel.cinematic=true;reel.nearClip=.03f;reel.backdrop=new Color(.025f,.03f,.045f);reel.groundColor=new Color(.04f,.045f,.05f);reel.stageResource="ReelModels/marcelo_statue/School_Monument_Reel";reel.stageShots="1,6";reel.fitSize=0;
 reel.props=new[]{new HeritageReelDefinition.Prop{resource="ReelModels/marcelo_statue/Portrait_Set",pos=new Vector3(0,0,-100),shots="2-5"}};
 var h=new Vector3(0,0,-100);
 reel.shots=new[]{S(4,new Vector3(5,3,15),new Vector3(1.1f,3.7f,6),new Vector3(0,3.8f,0),43,"Look closer."),S(4,h+new Vector3(-2,1.7f,5.5f),h+new Vector3(-.8f,2,4.5f),h+new Vector3(0,2.35f,0),38,"",HeritageReelDefinition.Shot.Cut.Dissolve),S(4,h+new Vector3(.8f,2.15f,2.2f),h+new Vector3(.55f,2.2f,1.4f),h+new Vector3(.42f,2.1f,.05f),28,"The scroll.",HeritageReelDefinition.Shot.Cut.InkWipe),S(4,h+new Vector3(-.4f,2.9f,1.8f),h+new Vector3(.2f,3.35f,1.3f),h+new Vector3(0,3.28f,0),28,"The face."),S(5,h+new Vector3(2,2.2f,5),h+new Vector3(-2,2.7f,5),h+new Vector3(0,2.5f,0),40,"MARCELO H. DEL PILAR"),S(4,new Vector3(-2,4.5f,7),new Vector3(-5,3.5f,14),new Vector3(0,3.5f,0),45,"Back at the school.",HeritageReelDefinition.Shot.Cut.Dissolve)};
 reel.endTitle="Look closer.";reel.endCaption="A monument portrait";reel.sourceNotes="Visual reconstruction directed from DON's school screenshot and monument photograph, 4 Nov 2026. References only; not shipped. Stylized Meshy scroll-holding character used as a static statue at DON's request. No biographical claims. Preview only; verify likeness and composition before catalog integration.";reel.sourceLine="Stylized visual reconstruction";EditorUtility.SetDirty(reel);
 var catalog=HeritageMuseumCatalog.Load(); if(catalog!=null && !catalog.entries.Any(e=>e.id=="marcelo_statue"||e.reelId=="marcelo_statue")) { System.IO.File.Copy(AssetDatabase.GetAssetPath(catalog),"_Backups/2026-11-04_Marcelo_reel/HeritageMuseumCatalog.asset.bak",true); var list=catalog.entries.ToList();list.Add(new HeritageMuseumCatalog.Entry{id="marcelo_statue",displayName="Marcelo Statue",category=HeritageMuseumCatalog.Category.Landmarks,reelId="marcelo_statue",teaser="A cinematic monument portrait",moreShelf=true});catalog.entries=list.ToArray();EditorUtility.SetDirty(catalog); }
 AssetDatabase.SaveAssets();
 }
}
#endif


