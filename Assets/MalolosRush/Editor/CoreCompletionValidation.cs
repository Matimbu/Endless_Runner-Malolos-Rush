using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Manual, save-restoring checks for skin rewards and the optional Album bonus.</summary>
[InitializeOnLoad]
public static class CoreCompletionValidation
{
    const string Pending = "Codex.CoreCompletionValidation.Pending";
    const string Folder = "C:/Users/DON/Blender Projects/ChatGPT/Capstone_Core_Completion_v01_codex_version/Validation/";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<string> results = new();
    static readonly List<Action> restore = new();
    static SkinCatalog catalog;
    static RelicSetDefinition set;
    static Canvas canvas;
    static IEnumerator scenarios;
    static int ticks, lastFrame = -1;
    static bool failed, originalBackground;
    [Serializable] class RootState { public int id; public bool active; public string name, path; }
    [Serializable] class SceneState { public string path; public bool dirty; }
    [Serializable] class EditorState
    {
        public List<RootState> roots = new();
        public List<SceneState> scenes = new();
        public string activeScene;
        public bool livePreview;
    }

    static CoreCompletionValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += BeginRuntime;
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Pending, false);
                RestoreEditor();
                if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Pending + ".Failed", false) ? 1 : 0);
            }
        };
        EditorApplication.delayCall += () =>
        {
            string cleanup = Folder + "RESTORE_EDITOR.txt";
            if (File.Exists(cleanup))
            {
                File.Delete(cleanup);
                RestoreEditor();
                // Recovery for the known empty test scene from the earlier helper, whose
                // temporary scene name reverted to Untitled when Play Mode stopped.
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.path == "" && scene.name == "Untitled" && scene.rootCount == 0)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }
            string request = Folder + "RUN_REQUESTED.txt";
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(request);
            Run();
        };
    }

    // Batch entry point: Unity -batchmode -executeMethod CoreCompletionValidation.Run.
    [MenuItem("Malolos Rush/Education/Run Core Completion Validation")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                throw new InvalidOperationException("Save your untitled authoring scene before running this additive validation.");
        Directory.CreateDirectory(Folder);
        var importer = AssetImporter.GetAtPath("Assets/MalolosRush/UI/Resources/AlbumBonus_v01/Robinzons_GameArt.png") as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        // Preserve unsaved edits in their own open scenes. Temporarily deactivate roots so their
        // runtime managers cannot start during this isolated additive test session.
        var saved = new EditorState { activeScene = SceneManager.GetActiveScene().path,
            livePreview = SessionState.GetBool("MalolosRush.LiveUIPreview", true) };
        SessionState.SetBool("MalolosRush.LiveUIPreview", false);
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            saved.scenes.Add(new SceneState { path = scene.path, dirty = scene.isDirty });
            foreach (var root in scene.GetRootGameObjects())
            {
                saved.roots.Add(new RootState { id = root.GetInstanceID(), active = root.activeSelf, name = root.name, path = scene.path });
                root.SetActive(false);
            }
        }
        SessionState.SetString(Pending + ".EditorState", JsonUtility.ToJson(saved));
        try
        {
            var testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SessionState.SetInt(Pending + ".TestSceneHandle", testScene.handle);
            SceneManager.SetActiveScene(testScene);
            SessionState.SetBool(Pending, true);
            SessionState.SetBool(Pending + ".Failed", false);
            EditorApplication.isPlaying = true;
        }
        catch { RestoreEditor(); throw; }
    }

    static void RestoreEditor()
    {
        string json = SessionState.GetString(Pending + ".EditorState", "");
        if (string.IsNullOrEmpty(json)) return;
        var saved = JsonUtility.FromJson<EditorState>(json);
        foreach (var state in saved.roots)
        {
            var root = EditorUtility.InstanceIDToObject(state.id) as GameObject;
            if (root != null) root.SetActive(state.active);
        }
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var scene = SceneManager.GetSceneAt(i);
            // Unsaved test scene names revert to Untitled after Play. Identify our own empty
            // additive scene by its handle or by absence from the original saved-scene list.
            if (scene.path == "" && scene.rootCount == 0)
                EditorSceneManager.CloseScene(scene, true);
        }
        foreach (var state in saved.scenes)
        {
            var scene = SceneManager.GetSceneByPath(state.path);
            if (scene.IsValid() && !state.dirty)
                typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                    ?.Invoke(null, new object[] { scene });
        }
        var active = SceneManager.GetSceneByPath(saved.activeScene);
        if (active.IsValid()) SceneManager.SetActiveScene(active);
        SessionState.SetBool("MalolosRush.LiveUIPreview", saved.livePreview);
        SessionState.EraseString(Pending + ".EditorState");
        File.WriteAllText(Folder + "EDITOR_RESTORATION.txt", "Restored original root activation and active scene. Closed the empty temporary test scene. Original scene files were not saved.\n");
    }

    static void BeginRuntime()
    {
        try
        {
            originalBackground = Application.runInBackground;
            Application.runInBackground = true;
            catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalogValidation.CatalogPath);
            set = RelicAlbumCatalog.Load().Find("barasoain_church");
            Check(catalog != null && set != null, "Catalog and existing Barasoain data load");
            SaveString(RunLedger.SaveKey); SaveInt(RelicWallet.SaveKey); SaveInt(GameManager.TOTAL_COINS_KEY); SaveInt("HighScore");
            SaveInt(LearningSettings.ShadowsKey);SaveInt(LearningSettings.PauseShowcaseKey);
            SaveString("EquippedSkin"); SaveString("MalolosRush.Headwear"); SaveString("MalolosRush.FemaleOutfit");
            SaveInt(RelicAlbumProgress.KeyPrefix + set.setId);
            foreach (var skin in catalog.skins) SaveInt("SkinOwned_" + skin.skinId);
            SaveInt("SkinOwned___CodexUpdate02Fixture");
            SaveInt(RelicAlbumProgress.KeyPrefix + "__CodexUpdate02Quiz");
            SaveInt(SkinUnlockRequirements.PhotoCompletionPrefix + "__CodexUpdate02Photo");
            var root = new GameObject("ValidationCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            LegacyChecks();
            DataChecks();
            CoreDataChecks();
            scenarios = SessionState.GetBool(Pending+".LifecycleOnly",false) ? LifecycleChecks()
                : SessionState.GetBool(Pending+".WorldOnly",false) ? WorldSpawnChecks() : RuntimeChecks();
            SessionState.EraseBool(Pending+".WorldOnly");
            SessionState.EraseBool(Pending+".LifecycleOnly");
            ticks = 0;
            EditorApplication.update += Tick;
        }
        catch (Exception error) { Finish(error); }
    }

    static void LegacyChecks()
    {
        string qa = "__CodexLegacyQuizA", qb = "__CodexLegacyQuizB";
        string la = "__CodexLegacyAlbumA", lb = "__CodexLegacyAlbumB";
        foreach (string key in new[] { RelicAlbumProgress.KeyPrefix + qa, RelicAlbumProgress.KeyPrefix + qb,
            RelicAlbumProgress.LegacyPieceMaskPrefix + la, RelicAlbumProgress.LegacyPieceMaskPrefix + lb })
        { SaveInt(key); PlayerPrefs.DeleteKey(key); }
        var requirement = ScriptableObject.CreateInstance<SkinUnlockRequirements>();
        var definition = Object.Instantiate(set);
        var skin = ScriptableObject.CreateInstance<SkinDefinition>();
        var runObject = new GameObject("LegacyCompatibilityRun");
        try
        {
            definition.setId = qa; definition.albumRelicId = la;
            requirement.requiredQuizSetIds = new[] { qa, qb };
            requirement.legacyAlbumRelicIds = new[] { la, lb };
            requirement.requiredPhotoPuzzleIds = new string[0];
            requirement.contentChecklistApproved = true;
            Check(requirement.IsConfigured && !requirement.IsComplete, "Quiz-or-legacy checklist works without photo requirements");
            PlayerPrefs.SetInt(RelicAlbumProgress.LegacyPieceMaskPrefix + la, 255);
            Check(!RelicAlbumProgress.IsUnlocked(definition) && requirement.CompletedLandmarks == 0, "Old 8/9 is not a completed landmark");
            PlayerPrefs.SetInt(RelicAlbumProgress.LegacyPieceMaskPrefix + la, 511);
            int coins = SkinShop.GetCoins(), tokens = RelicWallet.Balance;
            Check(RelicAlbumProgress.IsUnlocked(definition) && !RelicAlbumProgress.HasPassedQuiz(definition), "Old 9/9 reveals the story without recording a quiz pass");
            Check(requirement.CompletedLandmarks == 1 && requirement.CompletedQuizzes == 0 && !requirement.IsComplete,
                "One matching old completion counts once, not as the entire collection");
            Check(!PlayerPrefs.HasKey(RelicAlbumProgress.KeyPrefix + qa) && coins == SkinShop.GetCoins() && tokens == RelicWallet.Balance,
                "Reading old completion does not write quiz rewards or currency");
            PlayerPrefs.SetInt(RelicAlbumProgress.LegacyPieceMaskPrefix + lb, 511);
            Check(requirement.IsComplete && requirement.CompletedQuizzes == 0,
                "Every matching old 9/9 can complete the checklist without any new quiz flags");
            PlayerPrefs.DeleteKey(RelicAlbumProgress.LegacyPieceMaskPrefix + lb);
            PlayerPrefs.SetInt(RelicAlbumProgress.KeyPrefix + qa, 1);
            Check(requirement.CompletedLandmarks == 1, "Quiz and 9/9 for the same landmark are not double-counted");
            PlayerPrefs.DeleteKey(RelicAlbumProgress.KeyPrefix + qa);
            PlayerPrefs.SetInt(RelicAlbumProgress.KeyPrefix + qb, 1);
            Check(requirement.IsComplete && requirement.CompletedLandmarks == 2 && requirement.CompletedQuizzes == 1,
                "Mixed old 9/9 and new quiz milestones complete the explicit checklist");
            skin.skinId = "__CodexLegacyPresidentialFixture"; skin.unlockMethod = SkinDefinition.UnlockMethod.CollectionCompletion;
            skin.unlockRequirements = requirement; SaveInt("SkinOwned_" + skin.skinId); PlayerPrefs.DeleteKey("SkinOwned_" + skin.skinId);
            Check(SkinShop.TryClaimCollection(skin) && SkinShop.IsOwned(skin), "Mixed completion can earn permanent collection ownership");
            PlayerPrefs.DeleteKey(RelicAlbumProgress.KeyPrefix + qb);
            Check(SkinShop.IsOwned(skin) && !SkinShop.TryClaimCollection(skin), "An earned reward is retained and cannot be claimed twice");
            Check(!SkinShop.TryEquip(skin), "Legacy-earned placeholder still cannot equip without a prepared model");
            requirement.legacyAlbumRelicIds = new[] { la, la };
            Check(!requirement.IsConfigured, "One old landmark cannot satisfy two required landmarks");
            requirement.legacyAlbumRelicIds = new[] { la };
            Check(!requirement.IsConfigured, "Mismatched legacy mapping length is rejected");
            requirement.legacyAlbumRelicIds = new[] { la, "" };
            Check(requirement.IsConfigured && !requirement.IsComplete, "Unmapped new landmarks still require their own quiz");
            requirement.requiredQuizSetIds = new string[0]; requirement.legacyAlbumRelicIds = new string[0];
            Check(!requirement.IsConfigured && !requirement.IsComplete, "Empty educational checklist cannot award Presidential");
            var run = runObject.AddComponent<RelicRunProgress>(); Field(run, "definition", definition);
            for (int i = 0; i < 3; i++) run.TryCollect(definition, i);
            run.TryRecordQuizResult(true);
            Check(RelicAlbumProgress.TryUnlock(run) && RelicAlbumProgress.HasPassedQuiz(definition),
                "A real quiz pass is recorded even when old 9/9 already revealed the story");
            Check(!RelicAlbumProgress.TryUnlock(run) && PlayerPrefs.GetInt(RelicAlbumProgress.LegacyPieceMaskPrefix + la) == 511,
                "Repeated story unlock cannot modify the old nine-piece mask");
            Check(tokens == RelicWallet.Balance && coins == SkinShop.GetCoins(), "Legacy compatibility does not itself award tokens or spend coins");
        }
        finally { Object.DestroyImmediate(requirement); Object.DestroyImmediate(definition); Object.DestroyImmediate(skin); Object.DestroyImmediate(runObject); }
    }

    static void DataChecks()
    {
        var setIds = new HashSet<string>(); int maleSets = 0;
        foreach (var skin in catalog.skins)
        {
            if (!string.IsNullOrEmpty(skin.setId)) Check(setIds.Add(skin.setId), "Unique setId " + skin.setId);
            if (WardrobeSelection.IsMaleSet(skin)) maleSets++;
            if (skin.UsesSetRewards)
            {
                int tokens = RelicWallet.Balance, coins = SkinShop.GetCoins(); string equipped = SkinShop.GetEquippedId();
                Check(!SkinShop.TryPurchase(skin), "Pending model cannot charge: " + skin.name);
                Check(!SkinShop.TryEquip(skin), "Pending model cannot equip: " + skin.name);
                Check(tokens == RelicWallet.Balance && coins == SkinShop.GetCoins() && equipped == SkinShop.GetEquippedId(), "Blocked action preserves saves");
            }
        }
        Check(maleSets == 10, "Ten full male sets (three model-pending placeholders), existing Katipunero reused");
        Check(WardrobeSelection.IsFemale(catalog.skins.Find(s => s.skinId == WardrobeSelection.FemaleUniform)), "Unmodified female IDs still classified correctly");
        Check(HeadwearSelection.Supports(WardrobeSelection.FemaleSingkaban) && !HeadwearSelection.Supports("SK_Farmer_M"), "Flowers retain their original support");
        var presidential = catalog.skins.Find(s => s.setId == "presidential");
        Check(presidential.unlockRequirements.requiredQuizSetIds.Length == 7 && presidential.unlockRequirements.requiredPhotoPuzzleIds.Length == 0,
            "Explicit seven-landmark collection; photo puzzles and Robinzons excluded");
        Check(presidential.unlockRequirements.legacyAlbumRelicIds.Length == 7
            && presidential.unlockRequirements.legacyAlbumRelicIds[0] == "barasoain_church"
            && presidential.unlockRequirements.legacyAlbumRelicIds[1] == "casa_real_shrine"
            && presidential.unlockRequirements.legacyAlbumRelicIds[2] == "malolos_cathedral"
            && presidential.unlockRequirements.legacyAlbumRelicIds[3] == "bahay_paaralan"
            && string.IsNullOrEmpty(presidential.unlockRequirements.legacyAlbumRelicIds[4])
            && string.IsNullOrEmpty(presidential.unlockRequirements.legacyAlbumRelicIds[5])
            && presidential.unlockRequirements.legacyAlbumRelicIds[6] == "sti_student_id",
            "Production mapping imports all seven slots with five proven matches and two deliberately unmapped landmarks");
        Check(!presidential.unlockRequirements.IsComplete, "Unfinalized future checklist cannot unlock Presidential from Barasoain alone");

        // A disposable checklist verifies both kinds of milestone and permanent ownership.
        var requirements = ScriptableObject.CreateInstance<SkinUnlockRequirements>();
        var fixture = ScriptableObject.CreateInstance<SkinDefinition>();
        try
        {
            requirements.requiredQuizSetIds = new[] { "__CodexUpdate02Quiz" };
            requirements.requiredPhotoPuzzleIds = new[] { "__CodexUpdate02Photo" };
            requirements.contentChecklistApproved = true;
            fixture.skinId = "__CodexUpdate02Fixture"; fixture.setId = "fixture";
            fixture.unlockMethod = SkinDefinition.UnlockMethod.CollectionCompletion;
            fixture.unlockRequirements = requirements;
            PlayerPrefs.DeleteKey("SkinOwned_" + fixture.skinId);
            PlayerPrefs.DeleteKey(RelicAlbumProgress.KeyPrefix + "__CodexUpdate02Quiz");
            PlayerPrefs.DeleteKey(SkinUnlockRequirements.PhotoCompletionPrefix + "__CodexUpdate02Photo");
            Check(!SkinShop.TryClaimCollection(fixture), "No achievement from an incomplete collection");
            PlayerPrefs.SetInt(RelicAlbumProgress.KeyPrefix + "__CodexUpdate02Quiz", 1);
            Check(!SkinShop.TryClaimCollection(fixture), "All quizzes without photo puzzles is insufficient");
            PlayerPrefs.SetInt(SkinUnlockRequirements.PhotoCompletionPrefix + "__CodexUpdate02Photo", 1);
            int coins = SkinShop.GetCoins(), tokens = RelicWallet.Balance;
            Check(SkinShop.TryClaimCollection(fixture) && SkinShop.IsOwned(fixture), "Both milestone types earn permanent ownership");
            Check(!SkinShop.TryClaimCollection(fixture), "Collection reward cannot be claimed twice");
            requirements.requiredQuizSetIds = new[] { "another_future_set" };
            Check(SkinShop.IsOwned(fixture), "Later checklist changes do not revoke an earned skin");
            Check(!SkinShop.TryEquip(fixture) && coins == SkinShop.GetCoins() && tokens == RelicWallet.Balance,
                "Earned model-less reward stays safe and spends neither currency");
            fixture.unlockMethod = SkinDefinition.UnlockMethod.RelicTokens;
            fixture.relicTokenCost = 0;
            PlayerPrefs.DeleteKey("SkinOwned_" + fixture.skinId);
            Check(!SkinShop.CanAfford(fixture) && !SkinShop.TryPurchase(fixture), "Unset token price cannot become a free purchase");
            // Reuse a prepared real Humanoid only on this disposable definition; no asset edits.
            var ready = catalog.skins.Find(s => s.visualPrefab != null && s.motorcycleFit != null &&
                s.visualPrefab.GetComponentInChildren<Animator>(true) != null &&
                s.visualPrefab.GetComponentInChildren<Animator>(true).avatar != null &&
                s.visualPrefab.GetComponentInChildren<Animator>(true).avatar.isHuman);
            Check(ready != null, "Prepared real Humanoid available for purchase validation");
            fixture.visualPrefab = ready.visualPrefab; fixture.motorcycleFit = ready.motorcycleFit;
            fixture.needsRiderRefit = false; fixture.relicTokenCost = 2;
            PlayerPrefs.SetInt(RelicWallet.SaveKey, 5);
            Check(SkinShop.TryPurchase(fixture) && RelicWallet.Balance == 3 && SkinShop.GetCoins() == coins,
                "Configured full set spends tokens, earns ownership, and preserves coins");
            Check(!SkinShop.TryPurchase(fixture) && RelicWallet.Balance == 3, "Repeated token purchase cannot double-charge");
            PlayerPrefs.DeleteKey("SkinOwned_" + fixture.skinId);
            tokens = RelicWallet.Balance;
            fixture.unlockMethod = SkinDefinition.UnlockMethod.LegacyCoins;
            fixture.price = 5; PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, 20);
            Check(SkinShop.TryPurchase(fixture) && SkinShop.GetCoins() == 15, "Legacy coin purchasing still works");
            Check(RelicWallet.Balance == tokens, "Legacy purchase never spends relic tokens");
            PlayerPrefs.SetInt("SkinOwned_Skin_Katipunero", 1);
            Check(SkinShop.IsOwned(catalog.skins.Find(s => s.skinId == "Skin_Katipunero")), "Existing Katipunero ownership survives acquisition change");
        }
        finally { Object.DestroyImmediate(fixture); Object.DestroyImmediate(requirements); }
    }

    static IEnumerator RuntimeChecks()
    {
        yield return CoreRuntimeChecks();
        foreach (int outcome in new[] { 1, 0, 2 }) // correct, wrong, incomplete
        {
            var runObject = new GameObject("TestRun");
            var run = runObject.AddComponent<RelicRunProgress>();
            Field(run, "definition", set);
            for (int i = 0; i < (outcome == 2 ? 2 : 3); i++) { run.TryCollect(set, i); run.RecordFactPresented(i); }
            int tokens = RelicWallet.Balance;
            Check(!RelicWallet.TryAwardQuiz(run), "No token before a quiz is passed");
            var managerObject = new GameObject("TestManager");
            var manager = managerObject.AddComponent<GameManager>();
            var over = new GameObject("TestGameOver", typeof(RectTransform)); over.transform.SetParent(canvas.transform, false); over.SetActive(false);
            Field(manager, "gameOverPanel", over); Field(manager, "gameOverDelay", 0f); Field(manager, "showLeaderboard", false);
            PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, 100); PlayerPrefs.SetInt("HighScore", 0);
            typeof(GameManager).GetMethod("FinishGameOver", Any).Invoke(manager, new object[] { 120, true });
            for (int i = 0; i < 4; i++) yield return null;
            if (outcome != 2)
            {
                var quiz = manager.ActiveQuiz;
                Check(quiz != null && !quiz.IsTeaching, "Quiz opens after fully taught 3/3 set");
                Check(RelicWallet.Balance == tokens && !manager.HasFinalizedScore, "Quiz rewards and final scoring wait for Continue");
                Check(quiz.TryAnswer(outcome == 1 ? quiz.Question.correctChoice : (quiz.Question.correctChoice + 1) % 3), "Quiz answer accepted");
                Check(RelicWallet.Balance == tokens, "Selecting an answer alone gives no token");
                Check(quiz.ContinueAfterAnswer(), "Continue accepted");
                for (int i = 0; i < 4; i++) yield return null;
            }
            Check(manager.HasFinalizedScore && manager.LastQuizBonus == (outcome == 1 ? 500 : 0), "Final score bonus correct for outcome " + outcome);
            Check(RelicWallet.Balance == tokens + (outcome == 1 ? 1 : 0), "Token award correct for outcome " + outcome);
            Check(SkinShop.GetCoins() == 100, "Token reward does not change coin bank");
            Check(!RelicWallet.TryAwardQuiz(run), "Duplicate/stale award is rejected");
            if (outcome == 1)
            {
                run.ResetForNewRun(); Check(!run.TokenRewarded && run.CollectedCount == 0, "Fresh run resets pieces and per-run award guard");
                for (int i = 0; i < 3; i++) run.TryCollect(set, i);
                run.TryRecordQuizResult(true);
                Check(RelicWallet.TryAwardQuiz(run) && RelicWallet.Balance == tokens + 2, "A later successful run can earn another token");
            }
            Object.Destroy(managerObject); Object.Destroy(runObject); Object.Destroy(over);
            Time.timeScale = 1;
            yield return null;
        }
        yield return WorldSpawnChecks();
        yield return CaptureScreens();
        yield return LifecycleChecks();
    }


    static void CoreDataChecks()
    {
        int[] expected={100,200,500,1000,2000,3000,4000,5000};
        for(int i=0;i<expected.Length;i++) Check(GameManager.GetReviveCost(i)==expected[i],"Revive cost " + i + " = " + expected[i]);
        Check(GameManager.GetReviveCost(int.MaxValue)==int.MaxValue,"Extreme revive count saturates safely");
        Check(!PowerUpUpgrades.IsUpgradeable(PowerUpType.CrowdEvasion) && !PowerUpUpgrades.CanAfford(PowerUpType.CrowdEvasion),"Untimed Shield has no duration purchase");
        var album=RelicAlbumCatalog.Load(); Check(album.sets.Length==7,"Seven educational Album entries");
        int pending=0;
        foreach(var definition in album.sets)
        {
            Check(definition.IsConfigured && definition.quizQuestions.Length==2,"Three taught facts and two questions: "+definition.landmarkName);
            foreach(var question in definition.quizQuestions) Check(question.IsConfigured(definition),"Quiz validates: "+question.questionId);
            if(definition.roadZoneIndex<0)pending++;
        }
        Check(pending==2,"Santa Isabel and Marcelo world pickups remain explicitly pending");
        Check(Resources.Load<GameObject>("KalesaCore/Kalesa_Ride_v01")!=null,"Supplied mobile Kalesa rig loads");
    }
    static IEnumerator CoreRuntimeChecks()
    {
        var pipeline=QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        Check(pipeline!=null&&pipeline.name=="Malolos_Shadow_Runtime","Shadow setting uses an isolated render-pipeline copy");
        LearningSettings.SetShadows(false);Check(pipeline.shadowDistance==0,"Shadows OFF takes effect without editing the authored pipeline");
        LearningSettings.SetShadows(true);Check(pipeline.shadowDistance>0,"Shadows ON restores the pipeline distance");
        bool previousPause=LearningSettings.PauseShowcase;
        LearningSettings.SetPauseShowcase(true);
        var showcase=new GameObject("PausedShowcaseCheck").AddComponent<LandmarkShowcaseManager>();
        Field(showcase,"easeInDuration",.04f);Field(showcase,"holdDuration",.15f);Field(showcase,"easeOutDuration",.04f);
        showcase.Play("Test landmark","VERIFY fixture",showcase.transform,.2f);
        float realStart=Time.realtimeSinceStartup;bool sawFrozen=false;
        while(Time.realtimeSinceStartup-realStart<1 && showcase.IsShowcasing)
        { sawFrozen|=Time.timeScale==0;yield return null; }
        Check(sawFrozen&&!showcase.IsShowcasing&&Time.timeScale==1,"Pause-at-landmark freezes the run and resumes after the real-time showcase");
        Object.Destroy(showcase.gameObject);LearningSettings.SetPauseShowcase(previousPause);yield return null;
        var managerRoot=new GameObject("CoreEconomyManager");var manager=managerRoot.AddComponent<GameManager>();
        yield return null;
        manager.AddCoinPickup(3,5);
        Check(manager.CoinsThisRun==3 && manager.CurrentPowerUpBonus==15,"Inipit awards points without multiplying bank coins");
        Check(!manager.GuardEnabled && manager.CurrentGuardBonus==0,"Guard mode off and no guard score");
        var guardRoot=new GameObject("DisabledGuardFixture");guardRoot.AddComponent<GuardController>();
        Check(!guardRoot.activeSelf && GuardController.Instance==null,"Guard cannot activate while disabled");
        Object.Destroy(guardRoot);Object.Destroy(managerRoot);yield return null;
        var powerRoot=new GameObject("CorePowerManager");var powers=powerRoot.AddComponent<PowerUpManager>();
        powers.ActivatePowerUp(PowerUpType.CrowdEvasion);
        float start=Time.time;while(Time.time-start<.35f)yield return null;
        Check(powers.HasShield && powers.GetRemainingDuration(PowerUpType.CrowdEvasion)==0,"Shield persists with no countdown");
        Check(powers.TryAbsorbObstacle() && !powers.HasShield,"Shield absorbs exactly one contact");
        start=Time.time;while(Time.time-start<.2f)yield return null;
        Check(!powers.TryAbsorbObstacle(),"Spent shield cannot block another obstacle after contact grace");
        var firstObstacle=new GameObject("FirstShieldObstacle",typeof(BoxCollider));var secondObstacle=new GameObject("SecondShieldObstacle",typeof(BoxCollider));
        powers.ActivatePowerUp(PowerUpType.CrowdEvasion);
        Check(powers.TryAbsorbObstacle(firstObstacle.GetComponent<Collider>())&&!powers.TryAbsorbObstacle(secondObstacle.GetComponent<Collider>()),"Shield contact grace never protects a different obstacle");
        Object.Destroy(firstObstacle);Object.Destroy(secondObstacle);
        var protectedPlayer=new GameObject("ShieldStumblePlayer",typeof(CharacterController)).AddComponent<PlayerController>();protectedPlayer.enabled=false;
        var pothole=new GameObject("ShieldStumble",typeof(BoxCollider),typeof(StumbleHazard));
        powers.ActivatePowerUp(PowerUpType.CrowdEvasion);
        typeof(PlayerController).GetMethod("HandleStumble",Any).Invoke(protectedPlayer,new object[]{pothole.GetComponent<Collider>()});
        Check(!powers.HasShield&&(float)typeof(PlayerController).GetField("stumbleTimer",Any).GetValue(protectedPlayer)==0,"Shield also blocks a pothole trip without applying slow-down");
        Object.Destroy(protectedPlayer.gameObject);Object.Destroy(pothole);
        powers.ActivatePowerUp(PowerUpType.CobraEnergyDrink);powers.ActivatePowerUp(PowerUpType.CoinMagnet);powers.ActivatePowerUp(PowerUpType.Motorcycle);
        Check(powers.IsCobraActive && powers.IsCoinMagnetActive && powers.IsMotorcycleActive,"Timed effects coexist");
        Check(powers.GetBaseDurationFor(PowerUpType.Motorcycle)==10,"Kalesa base duration is ten seconds");
        {var menu=Object.FindFirstObjectByType<MainMenuManager>(FindObjectsInactive.Include);var ups=menu!=null?(List<PowerUpType>)typeof(MainMenuManager).GetField("upgradeablePowerUps",Any).GetValue(menu):null;int k=ups!=null?ups.IndexOf(PowerUpType.Motorcycle):-1;Check(menu==null||(k>=0&&menu.ShopBaseDurations()[k]==powers.GetBaseDurationFor(PowerUpType.Motorcycle)),"Shop Kalesa duration matches gameplay");}
        powers.ClearActivePowerUps();Check(!powers.IsCobraActive&&!powers.IsCoinMagnetActive&&!powers.IsMotorcycleActive&&!powers.HasShield,"Power-up cleanup clears all effects");
        Object.Destroy(powerRoot);yield return null;
        PlayerPrefs.DeleteKey(RunLedger.SaveKey);
        RunLedger.RecordQuiz(true);Check(RunLedger.DelicacyMultiplier==1,"First correct quiz: delicacy x1");
        RunLedger.RecordQuiz(true);Check(RunLedger.DelicacyMultiplier==2,"Second consecutive correct: delicacy x2");
        RunLedger.RecordQuiz(true);RunLedger.RecordQuiz(true);Check(RunLedger.DelicacyMultiplier==3,"Knowledge multiplier caps at x3");
        RunLedger.RecordQuiz(false);Check(RunLedger.DelicacyMultiplier==1 && RunLedger.Load().correctStreak==0,"Wrong quiz resets knowledge streak");
        RunLedger.RecordRun(550,2,3,true);var ledger=RunLedger.Load();
        Check(ledger.runs==1&&ledger.laps==2&&ledger.distance==550&&ledger.completedSet&&ledger.ran500WithRelic,"Ledger run, lap and educational mission milestones persist");
        var zoneRoot=new GameObject("LapFixture");var zones=zoneRoot.AddComponent<LandmarkZoneManager>();
        var playerRoot=new GameObject("LapPlayer",typeof(CharacterController));var pc=playerRoot.AddComponent<PlayerController>();pc.enabled=false;
        Field(zones,"player",playerRoot.transform);yield return null;
        zones.StartNewLap();Check(zones.CompletedLaps==0,"Spawn/start trigger is not a lap");
        zones.EnterZone(zones.ZoneCount-1);
        // Set the real movement accumulator rather than awarding a lap merely by entering a zone.
        Field(pc,"totalDistanceTraveled",4000f);
        zones.StartNewLap();Check(zones.CompletedLaps==1&&zones.CurrentLap==2,"A full circuit advances to LAP 02");
        zones.StartNewLap();Check(zones.CompletedLaps==1,"Repeated start-trigger crossing cannot duplicate a lap");
        Object.Destroy(playerRoot);Object.Destroy(zoneRoot);yield return null;

        var riderPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/PowerUps/MotorcycleGameplay/Validation/Configured_Player_Test.prefab");
        var rider=Object.Instantiate(riderPrefab);rider.name="KalesaActualRiderCheck";
        var riderPlayer=rider.GetComponent<PlayerController>();riderPlayer.enabled=false;
        for(int wait=0;wait<3;wait++)yield return null;
        var ride=rider.GetComponent<MotorcycleRideController>();var skins=rider.GetComponent<PlayerSkinController>();
        Check(ride.BeginRide()&&ride.IsRiding,"Supplied Kalesa seats the actual selected prepared skin");
        for(int wait=0;wait<3;wait++)yield return null;
        Check(ride.bikeRig.MaxContactError<.06f,"Kalesa rider hands and feet reach their targets: "+ride.bikeRig.MaxContactError.ToString("F3"));
        foreach(var candidate in catalog.skins)
        {
            if(candidate==null||!SkinShop.IsVisualReady(candidate)||candidate.motorcycleFit==null)continue;
            PlayerPrefs.SetInt("SkinOwned_"+candidate.skinId,1);
            Check(skins.TryApplySkin(candidate)&&ride.IsRiding,"Prepared skin swaps as a complete outfit on Kalesa: "+candidate.displayName);
            Check(ride.bikeRig.MaxContactError<.06f,"Prepared Kalesa contact fit: "+candidate.displayName+" ("+ride.bikeRig.MaxContactError.ToString("F3")+")");
        }
        var view=new GameObject("KalesaEvidenceCamera").AddComponent<Camera>();view.enabled=false;
        view.transform.position=rider.transform.position+new Vector3(4,2.5f,4);view.transform.LookAt(rider.transform.position+Vector3.up);
        view.orthographic=true;view.orthographicSize=2.8f;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=MalolosUI.Ink;
        var rt=new RenderTexture(1100,850,24);view.targetTexture=rt;view.Render();
        var image=new Texture2D(1100,850,TextureFormat.RGB24,false);var previous=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1100,850),0,0);image.Apply();
        File.WriteAllBytes(Folder+"Kalesa_Rider.png",image.EncodeToPNG());RenderTexture.active=previous;view.targetTexture=null;
        Object.Destroy(image);Object.Destroy(rt);Object.Destroy(view.gameObject);
        ride.EndRide();Check(!ride.IsRiding&&skins.CurrentBinding.transform.parent==skins.visualMount,"Kalesa ends and returns the skin to its running parent");
        Object.Destroy(rider);yield return null;

        var runs=new List<RelicRunProgress>();var clones=new List<RelicSetDefinition>();
        for(int n=0;n<3;n++)
        {
            var definition=Object.Instantiate(set);definition.setId="__CoreQuiz"+n;definition.albumRelicId="__CoreAlbum"+n;clones.Add(definition);
            SaveInt(RelicAlbumProgress.KeyPrefix+definition.setId);PlayerPrefs.DeleteKey(RelicAlbumProgress.KeyPrefix+definition.setId);
            var run=new GameObject("MultiSet"+n).AddComponent<RelicRunProgress>();run.Configure(definition);
            for(int i=0;i<3;i++){run.TryCollect(definition,i);run.RecordFactPresented(i);}runs.Add(run);
        }
        int bank=SkinShop.GetCoins(),tokens=RelicWallet.Balance;
        var root=new GameObject("MultiQuizManager");manager=root.AddComponent<GameManager>();
        var over=new GameObject("MultiQuizGameOver",typeof(RectTransform));over.transform.SetParent(canvas.transform,false);over.SetActive(false);
        Field(manager,"gameOverPanel",over);Field(manager,"gameOverDelay",0f);Field(manager,"showLeaderboard",false);
        typeof(GameManager).GetMethod("FinishGameOver",Any).Invoke(manager,new object[]{200,true});
        for(int n=0;n<3;n++)
        {
            for(int wait=0;wait<4;wait++)yield return null;
            Check(manager.ActiveQuiz!=null&&!manager.HasFinalizedScore,"Completed set "+(n+1)+" receives its quiz before scoring");
            var quiz=manager.ActiveQuiz;quiz.TryAnswer(n==1?(quiz.Question.correctChoice+1)%3:quiz.Question.correctChoice);quiz.ContinueAfterAnswer();
        }
        for(int wait=0;wait<4;wait++)yield return null;
        Check(manager.HasFinalizedScore&&manager.LastQuizBonus==1000&&manager.LastFinalScore==1200,"All three quizzes resolve, then two correct answers add 1000 once");
        Check(RelicWallet.Balance==tokens+2&&SkinShop.GetCoins()==bank,"Multi-set rewards give two tokens and no extra bank coins");
        foreach(var run in runs)Object.Destroy(run.gameObject);foreach(var clone in clones)Object.Destroy(clone);Object.Destroy(root);Object.Destroy(over);Time.timeScale=1;yield return null;
    }

    static IEnumerator WaitForScene(string sceneName)
    {
        float started=Time.realtimeSinceStartup;
        while(SceneManager.GetActiveScene().name!=sceneName)
        {
            if(Time.realtimeSinceStartup-started>40)throw new Exception("Scene transition timeout: "+sceneName);
            yield return null;
        }
        float settle=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-settle<1)yield return null;
    }
    static IEnumerator LifecycleChecks()
    {
        // Unity reloads open scenes from its unsaved Play Mode snapshot. Undo only the
        // fixture's temporary isolation flags in newly loaded runtime copies of those scenes.
        var editorState=JsonUtility.FromJson<EditorState>(SessionState.GetString(Pending+".EditorState",""));
        UnityEngine.Events.UnityAction<Scene,LoadSceneMode> activate=(scene,mode)=>
        {
            foreach(var root in scene.GetRootGameObjects())foreach(var saved in editorState.roots)
                if(saved.path==scene.path&&saved.name==root.name) { root.SetActive(saved.active);break; }
        };
        SceneManager.sceneLoaded+=activate;restore.Add(()=>SceneManager.sceneLoaded-=activate);
        SceneLoader.Go("GamePlay");yield return WaitForScene("GamePlay");
        for(int cycle=0;cycle<3;cycle++)
        {
            var players=Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            Check(players.Length==1,"Menu/play cycle "+cycle+": exactly one active player");
            var player=players[0];player.enabled=false;
            var manager=GameManager.Instance;Check(manager!=null&&!manager.IsGameOver,"Menu/play cycle "+cycle+": fresh run state");
            foreach(var run in Object.FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None))Check(run.CollectedCount==0,"New run resets relic set: "+run.Definition.landmarkName);
            Field(manager,"showLeaderboard",false);Field(manager,"gameOverDelay",0f);
            typeof(GameManager).GetMethod("FinishGameOver",Any).Invoke(manager,new object[]{0,true});
            for(int wait=0;wait<4;wait++)yield return null;
            Check(manager.HasFinalizedScore,"Game Over finalizes before menu transition");
            manager.OnMenuButtonPressed();yield return WaitForScene("MainMenu");
            Check(Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length==0,"Game Over/menu removes the old gameplay character");
            var menu=Object.FindFirstObjectByType<MainMenuManager>();Check(menu!=null,"Main Menu is usable after Game Over");
            menu.OnPlayButtonPressed();yield return WaitForScene("GamePlay");
        }
        var active=Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        Check(active.Length==1&&!GameManager.Instance.IsGameOver,"Three Game Over/menu/play cycles leave one fresh character");
        active[0].enabled=false;
    }
    static IEnumerator WorldSpawnChecks()
    {
        var load=SceneManager.LoadSceneAsync("GamePlay",LoadSceneMode.Additive);
        while(!load.isDone)yield return null;
        var scene=SceneManager.GetSceneByName("GamePlay");
        PlayerController player=null;RoadSpawner spawner=null;LandmarkZoneManager zones=null;
        foreach(var root in scene.GetRootGameObjects())
        {
            if(player==null)player=root.GetComponentInChildren<PlayerController>(true);
            if(spawner==null)spawner=root.GetComponentInChildren<RoadSpawner>(true);
            if(zones==null)zones=root.GetComponentInChildren<LandmarkZoneManager>(true);
        }
        Check(player!=null&&spawner!=null&&zones!=null,"Real GamePlay scene loads existing player, spawner and zone managers");
        player.enabled=false;player.SetInvincible(true);spawner.enabled=false;
        var runs=new List<RelicRunProgress>();
        foreach(var root in scene.GetRootGameObjects())runs.AddRange(root.GetComponentsInChildren<RelicRunProgress>(true));
        Check(runs.Count==5,"Real spawner creates exactly five placed learning sets without a parallel manager");
        results.Add("WORLD DIAGNOSTIC templates="+((List<GameObject>)typeof(RoadSpawner).GetField("learningTemplates",Any).GetValue(spawner)).Count
            +" zone="+zones.CurrentZoneIndex+" paused="+GameManager.Instance.IsPaused+" over="+GameManager.Instance.IsGameOver+" pcOver="+player.IsGameOver);
        foreach(var root in scene.GetRootGameObjects())foreach(var guard in root.GetComponentsInChildren<GuardController>(true))Check(!guard.gameObject.activeInHierarchy,"Real scene guard remains inactive");
        var zoneData=new SerializedObject(zones).FindProperty("zones");
        float offset=new SerializedObject(zones).FindProperty("firstLapOffset").floatValue;
        var ordered=new List<RelicRunProgress>(runs);ordered.Sort((a,b)=>a.Definition.roadZoneIndex.CompareTo(b.Definition.roadZoneIndex));
        foreach(var run in ordered)
        {
            var definition=run.Definition;var zone=zoneData.GetArrayElementAtIndex(definition.roadZoneIndex);
            var anchor=zone.FindPropertyRelative("testStartAnchor").objectReferenceValue as Transform;
            float zoneDistance=zone.FindPropertyRelative("startDistance").floatValue;
            PathTurnTrigger southCorner=null;
            if(definition.roadZoneIndex==6)foreach(var root in scene.GetRootGameObjects())foreach(var turn in root.GetComponentsInChildren<PathTurnTrigger>(true))if(turn.name=="Turn_C5_SouthStreet")southCorner=turn;
            zones.EnterZone(definition.roadZoneIndex);
            // Sample valid route positions around the authored relic window. Native movement is stopped;
            // this exercises the real pool/NoSpawn checks without completing or saving a live run.
            bool spawned=false;
            for(int attempt=0;attempt<40;attempt++)
            {
                float along=12+attempt*12;
                Vector3 position=anchor.position+anchor.forward*along;position.y=.1f;
                Vector3 forward=anchor.forward;
                float distance=zoneDistance-offset+along;
                if(southCorner!=null&&attempt>=2)
                {
                    var corner=(Vector3)typeof(PathTurnTrigger).GetMethod("GetCornerPoint",Any).Invoke(southCorner,null);
                    forward=Quaternion.Euler(0,new SerializedObject(southCorner).FindProperty("turnAngle").floatValue,0)*anchor.forward;
                    position=corner+forward*(12+(attempt-2)*12);position.y=.1f;
                    distance=zoneDistance-offset+Vector3.Distance(anchor.position,corner)+12+(attempt-2)*12;
                }
                player.TeleportToPathStart(position,forward,Mathf.Max(0,distance));
                Field(spawner,"nextCollectionDistance",-1f);
                typeof(RoadSpawner).GetMethod("UpdateLandmarkCollections",Any).Invoke(spawner,null);
                if(attempt<12)results.Add("SLOT "+definition.landmarkName+" at="+position+" zone="+zones.CurrentZoneIndex+" next="+zones.DistanceToNextZone+" status="+spawner.CollectionDebugStatus);
                foreach(var pickup in Object.FindObjectsByType<RelicSetPiecePickup>(FindObjectsSortMode.None))
                    if(pickup.gameObject.scene==scene&&pickup.Progress==run&&pickup.isActiveAndEnabled)
                    {
                        Vector3 delta=pickup.transform.position-definition.collectionCenter;delta.y=0;
                        Check(delta.magnitude<=definition.collectionRadius+.01f,"Random relic stays near "+definition.landmarkName);
                        spawned=true;
                        int count=run.CollectedCount;
                        Check(pickup.TryCollect(player)&&run.CollectedCount==count+1,"Pooled relic collects once for "+definition.landmarkName);
                        Check(!pickup.TryCollect(player),"Disabled pooled pickup cannot award a duplicate");
                    }
                if(run.IsComplete)break;
            }
            Check(spawned&&run.IsComplete,"All three pieces are available in the real "+definition.landmarkName+" zone");
        }
        var unload=SceneManager.UnloadSceneAsync(scene);while(!unload.isDone)yield return null;
        Time.timeScale=1;
    }
    static IEnumerator CaptureScreens()
    {
        // Pause the live game while presentation fixtures are captured; none write progress.
        foreach (int height in new[] { 1350, 1688 })
        {
            // A camera-target canvas gives real pixel dimensions even when the Editor Game view
            // uses a fixed aspect ratio. Screen.SetResolution does not resize that Editor view.
            var layoutCameraObject = new GameObject("ValidationLayoutCamera");
            var layoutCamera = layoutCameraObject.AddComponent<Camera>(); layoutCamera.enabled = false;
            var layoutTexture = new RenderTexture(760, height, 24);
            layoutCamera.targetTexture = layoutTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = layoutCamera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 6; i++) yield return null;
            var wardrobe = MenuScreen.Open<WardrobeScreen>(canvas, s => { s.Skins = catalog.skins; s.Catalog = catalog; s.PreviewMaleSets = true; });
            // PreviewMaleSets is intentionally Editor-only and read by non-Play previews. Select male draft here without persistence.
            Field(wardrobe, "draftSkin", WardrobeSelection.MaleStudent);
            typeof(WardrobeScreen).GetMethod("Draw", Any).Invoke(wardrobe, null);
            for (int i = 0; i < 16; i++) yield return null;
            Check(wardrobe.transform.Find("Screen/Design/Content/WardrobePage/WardrobeContent/MaleSetGrid") != null, "Native male set grid built");
            Check(wardrobe.GetComponentsInChildren<Button>(true).Length>0 && FindButton(wardrobe.gameObject,"Tab3")==null && FindButton(wardrobe.gameObject,"Tab4")==null && FindButton(wardrobe.gameObject,"Tab5")==null,"Unused wardrobe categories removed");
            Capture(wardrobe.gameObject, "Wardrobe_" + height + ".png", height);
            Object.Destroy(wardrobe.gameObject); yield return null;
            var shop = MenuScreen.Open<ShopScreen>(canvas, s => s.Skins = catalog.skins);
            for (int i = 0; i < 16; i++) yield return null;
            Capture(shop.gameObject, "Shop_" + height + ".png", height);
            Object.Destroy(shop.gameObject); yield return null;
            var route = AlbumRouteScreen.Open(canvas, null);
            for (int i = 0; i < 4; i++) yield return null;
            var bonusButton = FindButton(route.gameObject, "AroundMalolos");
            Check(bonusButton != null, "Album optional bonus entry exists");
            Capture(route.gameObject, "Album_" + height + ".png", height);
            int tokens = RelicWallet.Balance;
            bonusButton.onClick.Invoke();
            for (int i = 0; i < 16; i++) yield return null;
            var bonus = Object.FindFirstObjectByType<BonusAlbumScreen>();
            Check(bonus != null && Resources.Load<Sprite>("AlbumBonus_v01/Robinzons_GameArt") != null, "Bonus opens with existing mall art");
            Capture(bonus.gameObject, "Robinzons_" + height + ".png", height);
            bonus.Close(); yield return null;
            Check(Object.FindFirstObjectByType<BonusAlbumScreen>() == null && route != null && tokens == RelicWallet.Balance,
                "Bonus Back returns to Album without rewards");
            route.Close(); yield return null;
            var legacyCard = RelicAlbumCard.Preview(canvas, set, true, true);
            for (int i = 0; i < 4; i++) yield return null;
            Check(legacyCard.IsUnlocked && legacyCard.IsLegacyUnlock, "Legacy Album preview shows its truthful unlock source");
            Capture(legacyCard.gameObject, "Legacy_Album_" + height + ".png", height);
            legacyCard.Close(); yield return null;
            var ledgerScreen=MenuScreen.Open<LedgerScreen>(canvas);for(int wait=0;wait<12;wait++)yield return null;
            Capture(ledgerScreen.gameObject,"Ledger_"+height+".png",height);ledgerScreen.Close();yield return null;
            var settings=MenuScreen.Open<SettingsScreen>(canvas);for(int wait=0;wait<12;wait++)yield return null;
            Capture(settings.gameObject,"Settings_"+height+".png",height);settings.Close();yield return null;
            var fixture=new GameObject("HudSet");var run=fixture.AddComponent<RelicRunProgress>();run.Configure(set);run.TryCollect(set,0);run.TryCollect(set,1);
            var powers=new GameObject("HudPowerUps").AddComponent<PowerUpManager>();
            var hud=canvas.gameObject.AddComponent<RelicSetHUD>();Field(hud,"progress",run);
            for(int wait=0;wait<4;wait++)yield return null;
            powers.ActivatePowerUp(PowerUpType.CobraEnergyDrink);powers.ActivatePowerUp(PowerUpType.CoinMagnet);powers.ActivatePowerUp(PowerUpType.CrowdEvasion);
            for(int wait=0;wait<4;wait++)yield return null;
            Capture(canvas.gameObject,"GoalHUD_"+height+".png",height);
            var toasts=canvas.GetComponent<RelicToastUI>();Check(toasts!=null&&toasts.PendingCount>=3,"Pickup facts and simultaneous power-ups queue without overlap");
            Object.Destroy(hud);Object.Destroy(powers.gameObject);Object.Destroy(fixture);
            if(toasts!=null)Object.Destroy(toasts);
            foreach(Transform child in canvas.transform)if(child.name=="RelicSetHUD"||child.name=="DiscoveryToast")Object.Destroy(child.gameObject);
            yield return null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
            Object.Destroy(layoutTexture); Object.Destroy(layoutCameraObject);
        }
        string[] menus = { "Malolos Rush/UI Preview/Wardrobe/Full Male Sets", "Malolos Rush/UI Preview/Album Bonus/Robinzons Spotlight", "Malolos Rush/UI Preview/Album Story/Legacy 9 of 9" };
        foreach (string menu in menus) { bool found = false; foreach (var method in typeof(MalolosRush.EditorTools.UIPreview).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) foreach (MenuItem item in method.GetCustomAttributes(typeof(MenuItem), false)) if (item.menuItem == menu) found = true; Check(found, "Preview menu registered: " + menu); }
    }

    static Button FindButton(GameObject root, string name)
    {
        foreach (var button in root.GetComponentsInChildren<Button>(true)) if (button.name == name) return button;
        return null;
    }
    static void Capture(GameObject screen, string file, int height)
    {
        foreach (var label in screen.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!label.gameObject.activeInHierarchy) continue;
            label.ForceMeshUpdate();
            if (label.isTextOverflowing) results.Add("TEXT REVIEW " + file + ": " + label.text.Replace('\n', ' '));
        }
        var cameraObject = new GameObject("CaptureCamera");
        var camera = cameraObject.AddComponent<Camera>(); camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = MalolosUI.Ink;
        camera.cullingMask = 1 << 5; camera.nearClipPlane = .1f; camera.farClipPlane = 100;
        camera.transform.position = new Vector3(0,0,-50);
        var layers = new Dictionary<GameObject,int>();
        foreach (var t in canvas.GetComponentsInChildren<Transform>(true)) { layers[t.gameObject] = t.gameObject.layer; t.gameObject.layer = 5; }
        var rt = new RenderTexture(760,height,24); var texture = new Texture2D(760,height,TextureFormat.RGB24,false);
        var active = RenderTexture.active;
        var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera;
        try
        {
            camera.targetTexture = rt; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0,0,760,height),0,0); texture.Apply();
            File.WriteAllBytes(Folder + file, texture.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = oldMode; canvas.worldCamera = oldCamera;
            foreach (var pair in layers) if (pair.Key != null) pair.Key.layer = pair.Value;
            RenderTexture.active = active; Object.Destroy(texture); Object.Destroy(rt); Object.Destroy(cameraObject);
        }
    }
    static void Tick()
    {
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            if (++ticks > 8000) throw new Exception("Validation timeout");
            if (!scenarios.MoveNext()) Finish(null);
            // Editor ticks are independent of scaled game time. Nested captures need explicit iteration.
            else if (scenarios.Current is IEnumerator nested) scenarios = Flatten(scenarios, nested);
        }
        catch (Exception error) { Finish(error); }
    }
    static IEnumerator Flatten(IEnumerator parent, IEnumerator nested)
    {
        while (nested.MoveNext()) yield return nested.Current;
        while (parent.MoveNext()) yield return parent.Current;
    }
    static void Finish(Exception error)
    {
        EditorApplication.update -= Tick;
        try
        {
            foreach (var action in restore) action();
            PlayerPrefs.Save(); Time.timeScale = 1; Application.runInBackground = originalBackground;
            results.Add(error == null ? "COMPLETE: checks passed; original saved values restored." : "FAIL: " + error);
            File.WriteAllLines(Folder + "RESULTS.txt", results);
        }
        finally
        {
            failed = error != null;
            SessionState.SetBool(Pending + ".Failed", failed);
            if (failed) Debug.LogError("Update02 validation: " + error); else Debug.Log("Update02 validation complete.");
            EditorApplication.isPlaying = false;
        }
    }
    static void Field(object target, string name, object value) => target.GetType().GetField(name, Any).SetValue(target, value);
    static void Check(bool pass, string message)
    {
        if (!pass) throw new Exception(message);
        results.Add("PASS " + message);
    }
    static void SaveInt(string key)
    {
        bool exists = PlayerPrefs.HasKey(key); int value = PlayerPrefs.GetInt(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetInt(key,value); else PlayerPrefs.DeleteKey(key); });
    }
    static void SaveString(string key)
    {
        bool exists = PlayerPrefs.HasKey(key); string value = PlayerPrefs.GetString(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetString(key,value); else PlayerPrefs.DeleteKey(key); });
    }
}

