using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static class CodexCoreContentSetup
{
    public static void BindExistingWindows()
    {
        string path="Assets/Scenes/GamePlay.unity";
        var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened=!scene.isLoaded;
        if(opened)scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            var catalog=RelicAlbumCatalog.Load();
            foreach(var root in scene.GetRootGameObjects()) foreach(var pickup in root.GetComponentsInChildren<RelicPickup>(true))
            {
                var data=new SerializedObject(pickup).FindProperty("relicData").objectReferenceValue as RelicDefinition;
                if(data==null)continue;var set=catalog.Find(data.relicId);if(set==null||set.roadZoneIndex<0)continue;
                Undo.RecordObject(set,"Bind existing landmark collection window");
                set.hasCollectionWindow=true;set.collectionCenter=pickup.transform.position;set.collectionRadius=120;EditorUtility.SetDirty(set);
                Debug.Log("Learning window: "+set.landmarkName+" at "+set.collectionCenter);
            }
            AssetDatabase.SaveAssets();
        }
        finally { if(opened)UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true); }
    }
    public static void Install()
    {
        var catalog = RelicAlbumCatalog.Load();
        if (catalog == null) throw new System.InvalidOperationException("Existing Album catalog required.");
        var sets = new List<RelicSetDefinition>();
        var barasoain = catalog.Find("barasoain_church");
        if (barasoain == null) throw new System.InvalidOperationException("Existing Barasoain data required.");
        Undo.RecordObject(barasoain,"Bind Barasoain to its existing road zone");
        barasoain.roadZoneIndex=3; EditorUtility.SetDirty(barasoain); sets.Add(barasoain);
        sets.Add(Create("casa_real","Casa Real Shrine","casa_real_shrine",4,new[]{"Printing Press Letter Block","Republic Newspaper Page","Old Ink Roller"},new[]{new RelicSetDefinition.PieceFact { text="Casa Real served as the gobernadorcillo's office during Spanish rule.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/casa-real-shrine/" },
new RelicSetDefinition.PieceFact { text="Republic-era newspapers, including La Independencia, were printed at Casa Real.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/casa-real-shrine/" },
new RelicSetDefinition.PieceFact { text="Casa Real is listed by the NHCP as a National Shrine and museum.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/casa-real-shrine/" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="casa_real_q0", factIndex=0, requiredFactIndices=new[]{0}, prompt="What was Casa Real used for during Spanish rule?", choices=new[]{"A railway station","The gobernadorcillo's office","A cinema"}, correctChoice=1 },
new RelicSetDefinition.QuizQuestion { questionId="casa_real_q1", factIndex=1, requiredFactIndices=new[]{1}, prompt="Which activity took place at Casa Real?", choices=new[]{"Printing newspapers","Building aircraft","Making glass bottles"}, correctChoice=0 }},"Casa Real was used for local administration during Spanish rule. Its historical marker also records the printing of newspapers associated with the struggle for independence. It is now listed as a National Shrine and NHCP museum.","The building had several civic roles over time; its Spanish-era office use and its printing role belong to different parts of its story."));
sets.Add(Create("cathedral","Malolos Cathedral","malolos_cathedral",5,new[]{"Bell Tower Brick","Presidential Desk Plaque","Immaculate Conception Medal"},new[]{new RelicSetDefinition.PieceFact { text="The cathedral is dedicated to the Immaculate Conception.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/katedral-ng-malolos/" },
new RelicSetDefinition.PieceFact { text="Aguinaldo used the convent as a presidential headquarters in 1898-1899.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/katedral-ng-malolos/" },
new RelicSetDefinition.PieceFact { text="The church became the cathedral of the Diocese of Malolos in 1962.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/katedral-ng-malolos/" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="cathedral_q0", factIndex=1, requiredFactIndices=new[]{1}, prompt="Whose presidential headquarters was at the convent?", choices=new[]{"Jose Rizal's","Emilio Aguinaldo's","Andres Bonifacio's"}, correctChoice=1 },
new RelicSetDefinition.QuizQuestion { questionId="cathedral_q1", factIndex=0, requiredFactIndices=new[]{0}, prompt="To whom is Malolos Cathedral dedicated?", choices=new[]{"The Immaculate Conception","Saint Elizabeth of Hungary","Saint Joseph the Worker"}, correctChoice=0 }},"Malolos Cathedral is dedicated to the Immaculate Conception. Its convent served Aguinaldo and the revolutionary government during the Malolos period. The church became the diocesan cathedral in 1962.","The cathedral and Barasoain played different roles in the Malolos government: this convent was associated with the presidency."));
sets.Add(Create("women_malolos","Bahay Paaralan ng Kababaihan","bahay_paaralan",6,new[]{"Spanish Lesson Book","Women's Petition Letter","Night School Lamp"},new[]{new RelicSetDefinition.PieceFact { text="In 1888, women of Malolos petitioned for a night school.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/site-of-the-schoolhouse-of-the-women-of-malolos/" },
new RelicSetDefinition.PieceFact { text="The proposed night school would teach Spanish.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/site-of-the-schoolhouse-of-the-women-of-malolos/" },
new RelicSetDefinition.PieceFact { text="Jose Rizal wrote to the women from London in February 1889.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/site-of-the-schoolhouse-of-the-women-of-malolos/" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="women_malolos_q0", factIndex=0, requiredFactIndices=new[]{0}, prompt="What did the women petition to open?", choices=new[]{"A night school","A railway","A market"}, correctChoice=0 },
new RelicSetDefinition.QuizQuestion { questionId="women_malolos_q1", factIndex=2, requiredFactIndices=new[]{2}, prompt="Who sent the women a letter from London?", choices=new[]{"Emilio Aguinaldo","Jose Rizal","Antonio Luna"}, correctChoice=1 }},"The women of Malolos sought permission to open a night school where they could learn Spanish. Their initiative drew praise from Jose Rizal, who wrote to them from London in 1889. The schoolhouse site preserves that educational legacy.","Their story connects education with initiative and civic courage. Historical markers disagree on the number of petitioners, so this game does not quiz that number."));
sets.Add(Create("marcelo_del_pilar","Marcelo H. del Pilar","marcelo_del_pilar",-1,new[]{"Plaridel Pen","La Solidaridad Page","Diariong Tagalog Sheet"},new[]{new RelicSetDefinition.PieceFact { text="Marcelo H. del Pilar used the pen name Plaridel.", sourceUrl="https://pia.gov.ph/news/luzon/cl/gob-ng-bulacan-ipagtanggol-ang-mga-ipinaglaban-ni-plaridel/" },
new RelicSetDefinition.PieceFact { text="He edited La Solidaridad, a reform newspaper published in Spain.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/birthplace-of-marcelo-h-del-pilar/" },
new RelicSetDefinition.PieceFact { text="He was born in Bulakan, Bulacan, not in Malolos.", sourceUrl="https://philhistoricsites.nhcp.gov.ph/registry_database/birthplace-of-marcelo-h-del-pilar/" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="marcelo_del_pilar_q0", factIndex=0, requiredFactIndices=new[]{0}, prompt="Which pen name did Marcelo H. del Pilar use?", choices=new[]{"Dimasalang","Plaridel","Laong Laan"}, correctChoice=1 },
new RelicSetDefinition.QuizQuestion { questionId="marcelo_del_pilar_q1", factIndex=1, requiredFactIndices=new[]{1}, prompt="Which newspaper did he edit in Spain?", choices=new[]{"La Solidaridad","La Independencia","Kalayaan"}, correctChoice=0 }},"Marcelo H. del Pilar was a writer and reformist associated with La Solidaridad. He came from Bulakan, a separate town in Bulacan. This Album entry celebrates a Bulakenyo figure without claiming that his birthplace was in Malolos.","Bulakan and Malolos are different places. The in-game collectible location is pending an approved route placement."));
sets.Add(Create("santa_isabel","Santa Isabel Church","santa_isabel",-1,new[]{"Parish Bell Token","Santa Isabel Nameplate","Church Window Fragment"},new[]{new RelicSetDefinition.PieceFact { text="Santa Isabel is the Saint Elizabeth of Hungary parish.", sourceUrl="https://dioceseofmalolos.ph/vicariate-of-malolos/" },
new RelicSetDefinition.PieceFact { text="The parish is in Bagong Bayan, also called Sta. Isabel, in Malolos.", sourceUrl="https://dioceseofmalolos.ph/vicariate-of-malolos/" },
new RelicSetDefinition.PieceFact { text="The Diocese of Malolos lists the parish as established in 1859.", sourceUrl="https://dioceseofmalolos.ph/vicariate-of-malolos/" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="santa_isabel_q0", factIndex=0, requiredFactIndices=new[]{0}, prompt="Which saint is associated with Santa Isabel parish?", choices=new[]{"Elizabeth of Hungary","Joseph the Worker","Francis of Assisi"}, correctChoice=0 },
new RelicSetDefinition.QuizQuestion { questionId="santa_isabel_q1", factIndex=1, requiredFactIndices=new[]{1}, prompt="Where is the parish located?", choices=new[]{"Bagong Bayan, Malolos","Intramuros, Manila","Baguio City"}, correctChoice=0 }},"The Diocese of Malolos identifies the Santa Isabel church as Saint Elizabeth of Hungary Parish in Bagong Bayan, Malolos. Its official parish directory records an establishment year of 1859. World pickup placement remains pending.","The official parish directory connects the place names Bagong Bayan and Sta. Isabel. These facts still need the team's final content review."));
sets.Add(Create("sti_malolos","STI Malolos","sti_student_id",0,new[]{"Student ID Lanyard","Campus Gate Key","Graduation Cap Tassel"},new[]{new RelicSetDefinition.PieceFact { text="STI began as Systems Technology Institute.", sourceUrl="https://www.sti.edu/about/stihistory.asp" },
new RelicSetDefinition.PieceFact { text="The first STI campuses opened in 1983; this is not the Malolos opening year.", sourceUrl="https://www.sti.edu/about/stihistory.asp" },
new RelicSetDefinition.PieceFact { text="STI Malolos is on MacArthur Highway in Barangay Dakila.", sourceUrl="https://www.sti.edu/campuses-details.asp?campus_id=TUxM" }},new[]{new RelicSetDefinition.QuizQuestion { questionId="sti_malolos_q0", factIndex=0, requiredFactIndices=new[]{0}, prompt="What was STI's original name?", choices=new[]{"Systems Technology Institute","Science and Trade Institute","Special Training Institute"}, correctChoice=0 },
new RelicSetDefinition.QuizQuestion { questionId="sti_malolos_q1", factIndex=2, requiredFactIndices=new[]{2}, prompt="In which barangay is STI Malolos?", choices=new[]{"Dakila","Barasoain","Bagong Bayan"}, correctChoice=0 }},"STI started as Systems Technology Institute in 1983. That network founding date is distinct from the still-unverified opening year of STI Malolos. The official campus page locates STI Malolos on MacArthur Highway in Barangay Dakila.","A network founding year and a campus opening year are different facts. The game avoids inventing the Malolos campus opening year."));
        Undo.RecordObject(catalog,"Add educational landmark catalog");
        catalog.sets=sets.ToArray();
        catalog.completionRequirements=AssetDatabase.LoadAssetAtPath<SkinUnlockRequirements>("Assets/MalolosRush/Data/Skins/Presidential_RequiredCollections_v01.asset");
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Debug.Log("Core educational catalog: 7 entries, 5 world zones, 2 placements pending. Facts remain VERIFY.");
    }
    static RelicSetDefinition Create(string id,string name,string legacy,int zone,string[] relics,RelicSetDefinition.PieceFact[] facts,RelicSetDefinition.QuizQuestion[] questions,string history,string fun)
    {
        string path="Assets/MalolosRush/Data/RelicSets/RelicSet_"+id+"_Core_v01.asset";
        var existing=AssetDatabase.LoadAssetAtPath<RelicSetDefinition>(path); if(existing!=null)return existing;
        var set=ScriptableObject.CreateInstance<RelicSetDefinition>();set.setId=id+"_three_piece_v1";set.landmarkName=name;set.albumRelicId=legacy;set.roadZoneIndex=zone;
        set.relicNames=relics;set.facts=facts;set.quizQuestions=questions;set.albumHistory=history;set.albumFunFact=fun;set.albumHistorySourceUrl=facts[0].sourceUrl;
        set.albumPhotoCredit="Real photo pending a credited source from the team.";
        set.icon=MalolosUI.Art.relic;
        AssetDatabase.CreateAsset(set,path);return set;
    }
}
