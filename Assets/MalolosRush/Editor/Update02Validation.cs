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
public static class Update02Validation
{
    const string Pending = "Codex.Update02Validation.Pending";
    const string Folder = "C:/Users/DON/Blender Projects/ChatGPT/Presidential_Legacy9_Correction_v01_codex_version/Validation/";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<string> results = new();
    static readonly List<Action> restore = new();
    static SkinCatalog catalog;
    static RelicSetDefinition set;
    static Canvas canvas;
    static IEnumerator scenarios;
    static int ticks, lastFrame = -1;
    static bool failed, originalBackground;
    [Serializable] class RootState { public int id; public bool active; }
    [Serializable] class SceneState { public string path; public bool dirty; }
    [Serializable] class EditorState
    {
        public List<RootState> roots = new();
        public List<SceneState> scenes = new();
        public string activeScene;
        public bool livePreview;
    }

    static Update02Validation()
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

    // Batch entry point: Unity -batchmode -executeMethod Update02Validation.Run.
    [MenuItem("Malolos Rush/Skins/Run Update 2 Validation")]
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
                saved.roots.Add(new RootState { id = root.GetInstanceID(), active = root.activeSelf });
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
            SaveInt(RelicWallet.SaveKey); SaveInt(GameManager.TOTAL_COINS_KEY); SaveInt("HighScore");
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
            scenarios = RuntimeChecks();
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
        yield return CaptureScreens();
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

