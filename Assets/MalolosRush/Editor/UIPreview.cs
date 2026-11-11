using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Shows the "Takbo" UI in the Game view without entering Play mode. The screens are built by code at
    /// runtime, so the scenes only hold the old placeholder UI. This runs the real build code
    /// (MainMenuHome, MenuScreen.Open, GameplaySkin) on a temporary canvas.
    /// The preview is never saved: everything is DontSave, and it is cleared on save, Play and script reload.
    /// Menu: Malolos Rush > UI Preview.
    /// </summary>
    [InitializeOnLoad]
    static class UIPreview
    {
        const string Root = "__UI_PREVIEW (not saved)";
        const string LiveKey = "MalolosRush.LiveUIPreview";
        const string ScreenKey = "MalolosRush.LiveUIPreview.Screen";
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static Canvas hiddenCanvas;                     // the GamePlay canvas we hide while the HUD preview is up
        static bool sourceEnabled, sourceHidden;
        static bool frameAfterBuild;
        static System.Action last;                      // the menu item shown, re-run when the Game view is resized
        static GameObject pendingRoot;
        static System.Action<GameObject> pendingBuild;
        static int waited;
        static Vector2 builtFor;

        static UIPreview()
        {
            EditorSceneManager.sceneSaving += (s, p) => Clear();
            EditorSceneManager.sceneSaved += s => EditorApplication.delayCall += RestoreLive;
            EditorSceneManager.sceneOpened += (s, mode) => EditorApplication.delayCall += RestoreLive;
            EditorSceneManager.activeSceneChangedInEditMode += (a, b) => EditorApplication.delayCall += RestoreLive;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.ExitingEditMode) Clean(PrepareForPlay);
                if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RestoreLive;
            };
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.update += Tick;
            EditorApplication.delayCall += RestoreLive;
        }

        [MenuItem("Malolos Rush/UI Preview/Education/My Ledger", false, 100)]
        static void Ledger() => Menu(Ledger, c => MenuScreen.Open<LedgerScreen>(c));

        [MenuItem("Malolos Rush/UI Preview/Education/Stamp Book", false, 101)]
        static void StampBook() => Menu(StampBook, c => MenuScreen.Open<StampBookScreen>(c));

        [MenuItem("Malolos Rush/UI Preview/Goal HUD/Power-ups", false, 101)]
        static void GoalEffects() => Education(GoalEffects, 2, -1, false, false, false, true);

        [MenuItem("Malolos Rush/UI Preview/Live in Editor", false, 30)]
        static void ToggleLive()
        {
            bool enabled = !SessionState.GetBool(LiveKey, true);
            SessionState.SetBool(LiveKey, enabled);
            if (enabled) RestoreLive(); else { last = null; Clean(Clear); }
        }

        [MenuItem("Malolos Rush/UI Preview/Live in Editor", true)]
        static bool ValidateLive()
        {
            UnityEditor.Menu.SetChecked("Malolos Rush/UI Preview/Live in Editor", SessionState.GetBool(LiveKey, true));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem("Malolos Rush/UI Preview/Frame Live Canvas", false, 31)]
        static void FrameLiveCanvas()
        {
            var root = GameObject.Find(Root);
            if (root != null && pendingRoot == null) { Frame(root); return; }
            frameAfterBuild = true;
            SessionState.SetBool(LiveKey, true);
            RestoreLive();
        }

        static void RestoreLive()
        {
            if (!SessionState.GetBool(LiveKey, true) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            // Educational previews work in either scene and retain the chosen state after resize/reload.
            switch (SessionState.GetString(ScreenKey, ""))
            {
                case "GoalEffects": GoalEffects(); return;
                case "RelicEmpty": RelicEmpty(); return;
                case "RelicPartial": RelicPartial(); return;
                case "RelicComplete": RelicComplete(); return;
                case "QuizQuestion": QuizQuestion(); return;
                case "QuizCorrect": QuizCorrect(); return;
                case "QuizWrong": QuizWrong(); return;
                case "QuizRecap": QuizRecap(); return;
                case "QuizRelaxed": QuizRelaxed(); return;
                case "QuizTimeout": QuizTimeout(); return;
                case "GameOverIncomplete": GameOverIncomplete(); return;
                case "GameOverPassed": GameOverPassed(); return;
                case "AlbumLocked": AlbumLocked(); return;
                case "AlbumUnlocked": AlbumUnlocked(); return;
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name == "MainMenu" && Object.FindFirstObjectByType<MainMenuHome>(FindObjectsInactive.Include) != null)
            {
                switch (SessionState.GetString(ScreenKey, "Home"))
                {
                    case "Shop": Shop(); break;
                    case "Relics": Relics(); break;
                    case "AlbumRoute": AlbumRoute(); break;
                    case "Settings": Settings(); break;
                    case "HowTo": HowTo(); break;
                    case "Ledger": Ledger(); break;
                    case "StampBook": StampBook(); break;
                    case "Profile": Profile(); break;
                    default: Home(); break;
                }
            }
            else if (scene.name == "GamePlay" && Object.FindFirstObjectByType<GameplaySkin>(FindObjectsInactive.Include) != null) Hud();
        }

        static void HideSource(Canvas source)
        {
            hiddenCanvas = source;
            sourceEnabled = source.enabled;
            sourceHidden = SceneVisibilityManager.instance.IsHidden(source.gameObject);
            source.enabled = false;
            SceneVisibilityManager.instance.Hide(source.gameObject, true);
        }

        // A preview can survive a domain reload with its source reference lost, or
        // capture an already-hidden source as disabled. Never copy that editor-only
        // state into Play mode: Game Over and Pause use this same real Canvas.
        internal static void PrepareForPlay()
        {
            Clear();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || (scene.name != "GamePlay" && scene.name != "MainMenu")) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name != "Canvas" || !root.TryGetComponent<Canvas>(out var canvas)) continue;
                    canvas.enabled = true;
                    SceneVisibilityManager.instance.Show(root, true);
                }
            }
        }

        static void Frame(GameObject root)
        {
            var view = SceneView.lastActiveSceneView;
            if (view == null) view = EditorWindow.GetWindow<SceneView>();
            var rect = root.GetComponent<RectTransform>();
            Selection.activeGameObject = root;
            view.in2DMode = true;
            view.LookAt(rect.TransformPoint(rect.rect.center), Quaternion.identity, rect.rect.height * .58f, true, true);
            view.Repaint();
        }

        [MenuItem("Malolos Rush/UI Preview/Home", false, 0)] static void Home() => Menu(Home, null);
        [MenuItem("Malolos Rush/UI Preview/Shop", false, 1)] static void Shop() => Menu(Shop, c =>
        {
            var m = Manager(); MenuScreen.Open<ShopScreen>(c, s =>
            {
                s.Skins = m.CatalogSkins ?? s.Skins;
                s.PowerUps = Get<List<PowerUpType>>(m, "upgradeablePowerUps") ?? s.PowerUps;
                s.BaseDurations = m != null ? m.ShopBaseDurations() : s.BaseDurations;
            });
        });
        [MenuItem("Malolos Rush/UI Preview/Relics", false, 2)] static void Relics() => Menu(Relics, c =>
            MenuScreen.Open<RelicsScreen>(c, s => s.Relics = Get<List<RelicDefinition>>(Manager(), "allRelics") ?? s.Relics));
        [MenuItem("Malolos Rush/UI Preview/Album Route", false, 8)]
        static void AlbumRoute() => Menu(AlbumRoute, c => AlbumRouteScreen.Open(c,
            Get<List<RelicDefinition>>(Manager(), "allRelics") ?? new List<RelicDefinition>(),
            () => MenuScreen.Open<RelicsScreen>(c, s =>
                s.Relics = Get<List<RelicDefinition>>(Manager(), "allRelics") ?? s.Relics)));

        [MenuItem("Malolos Rush/UI Preview/Settings", false, 3)] static void Settings() => Menu(Settings, c => MenuScreen.Open<SettingsScreen>(c));
        [MenuItem("Malolos Rush/UI Preview/How to Play", false, 4)] static void HowTo() => Menu(HowTo, c => MenuScreen.Open<HowToPlayScreen>(c));

        [MenuItem("Malolos Rush/UI Preview/Gameplay HUD", false, 20)]
        static void Hud() => Clean(HudNow);
        static void HudNow()
        {
            Clear();
            var skin = Object.FindFirstObjectByType<GameplaySkin>(FindObjectsInactive.Include);
            if (skin == null) { Warn("Open the GamePlay scene first (no GameplaySkin found)."); return; }
            var canvas = skin.GetComponentInParent<Canvas>().rootCanvas;
            var clone = Object.Instantiate(canvas.gameObject);
            clone.name = Root;
            clone.GetComponent<Canvas>().sortingOrder = canvas.sortingOrder + 100;
            // only the visuals: strip behaviours other than UI and the skin, so no game logic wakes up
            foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>(true))
                if (!(mb is UIBehaviour) && !(mb is GameplaySkin))
                    Object.DestroyImmediate(mb);
            HideSource(canvas);
            Queue(Hud, clone, root => Invoke(root.GetComponentInChildren<GameplaySkin>(true), "Start"));
        }

        [MenuItem("Malolos Rush/UI Preview/Relic Set/HUD - 0 of 3", false, 10)]
        static void RelicEmpty() => Education(RelicEmpty, 0, -1, false, false);
        [MenuItem("Malolos Rush/UI Preview/Relic Set/HUD + Fact - 2 of 3", false, 11)]
        static void RelicPartial() => Education(RelicPartial, 2, -1, false, false);
        [MenuItem("Malolos Rush/UI Preview/Relic Set/HUD + Fact - 3 of 3", false, 12)]
        static void RelicComplete() => Education(RelicComplete, 3, -1, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Question", false, 13)]
        static void QuizQuestion() => Education(QuizQuestion, 3, 0, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Correct Answer", false, 14)]
        static void QuizCorrect() => Education(QuizCorrect, 3, 1, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Wrong Answer", false, 15)]
        static void QuizWrong() => Education(QuizWrong, 3, 2, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Teach First Recap", false, 16)]
        static void QuizRecap() => Education(QuizRecap, 3, 3, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Relaxed - No Timer", false, 17)]
        static void QuizRelaxed() => Education(QuizRelaxed, 3, 4, false, false);
        [MenuItem("Malolos Rush/UI Preview/Quiz/Timeout", false, 18)]
        static void QuizTimeout() => Education(QuizTimeout, 3, 5, false, false);
        [MenuItem("Malolos Rush/UI Preview/Game Over/Incomplete Relics", false, 21)]
        static void GameOverIncomplete() => Education(GameOverIncomplete, 2, 6, false, false);
        [MenuItem("Malolos Rush/UI Preview/Game Over/Quiz Passed", false, 22)]
        static void GameOverPassed() => Education(GameOverPassed, 3, 7, false, false);

        [MenuItem("Malolos Rush/UI Preview/Album Story/Locked", false, 17)]
        static void AlbumLocked() => Education(AlbumLocked, 0, -1, true, false);
        [MenuItem("Malolos Rush/UI Preview/Album Story/Unlocked", false, 18)]
        static void AlbumUnlocked() => Education(AlbumUnlocked, 0, -1, true, true);

        [MenuItem("Malolos Rush/UI Preview/Wardrobe/Full Male Sets", false, 23)]
        static void MaleSets() => Menu(MaleSets, c => MenuScreen.Open<WardrobeScreen>(c, s =>
        {
            s.Catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalogValidation.CatalogPath);
            s.Skins = s.Catalog.skins;
            s.PreviewMaleSets = true;
        }));

        [MenuItem("Malolos Rush/UI Preview/Profile (ME)", false, 5)]
        static void Profile() => Menu(Profile, c => MenuScreen.Open<PlayerProfileScreen>(c, s =>
        {
            var m = Manager();
            s.Catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalogValidation.CatalogPath);
            s.Skins = s.Catalog.skins;
            if (m != null) { s.RelicsFound = m.RelicsFound; s.RelicsTotal = m.RelicsTotal; }
        }));

        [MenuItem("Malolos Rush/UI Preview/Album Bonus/Robinzons Spotlight", false, 24)]
        static void BonusMall() => Menu(BonusMall, c => MenuScreen.Open<BonusAlbumScreen>(c));

        [MenuItem("Malolos Rush/UI Preview/Album Story/Legacy 9 of 9", false, 19)]
        static void AlbumLegacy() => Education(AlbumLegacy, 0, -1, true, true, true);

        // Disposable run state only. No GameManager, saving, real pickups or scene switching.
        static void Education(System.Action again, int pieces, int quizState, bool album, bool unlocked, bool legacy = false, bool effects = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Clean(() =>
            {
                Clear();
                var catalog = RelicAlbumCatalog.Load();
                var set = catalog != null ? catalog.Find("barasoain_church") : null;
                if (set == null) { Warn("Barasoain set is missing from RelicAlbumCatalog."); return; }
                var source = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
                var root = new GameObject(Root, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = source != null ? source.sortingOrder + 100 : 100;
                if (source != null)
                {
                    var scaler = source.GetComponent<CanvasScaler>();
                    if (scaler != null) EditorUtility.CopySerialized(scaler, root.GetComponent<CanvasScaler>());
                    HideSource(source.rootCanvas);
                }
                Queue(again, root, r =>
                {
                    if (album) { RelicAlbumCard.Preview(canvas, set, unlocked, legacy); return; }
                    var state = new GameObject("PreviewRunState");
                    state.transform.SetParent(r.transform, false);
                    var run = state.AddComponent<RelicRunProgress>();
                    typeof(RelicRunProgress).GetField("definition", Any).SetValue(run, set);
                    for (int i = 0; i < pieces; i++) run.TryCollect(set, i);
                    if (quizState >= 6)
                    {
                        GameOverCard.Preview(canvas, set, pieces, quizState == 7);
                    }
                    else if (quizState >= 0)
                    {
                        if (quizState != 3) for (int i = 0; i < pieces; i++) run.RecordFactPresented(i);
                        var randomState = Random.state;
                        Random.InitState(3703);
                        var quiz = RelicQuizCard.Preview(canvas, run, quizState == 4);
                        Random.state = randomState;
                        if (quiz != null && (quizState == 1 || quizState == 2))
                            quiz.TryAnswer(quizState == 1 ? quiz.Question.correctChoice : (quiz.Question.correctChoice + 1) % RelicSetDefinition.QuizChoiceCount);
                        if (quiz != null && quizState == 5) quiz.PreviewTimeout();
                    }
                    else
                    {
                        var hud = r.AddComponent<RelicSetHUD>();
                        typeof(RelicSetHUD).GetField("progress", Any).SetValue(hud, run);
                        Invoke(hud, "Start");
                        if (effects)
                        {
                            var manager = state.AddComponent<PowerUpManager>();
                            manager.ActivatePowerUp(PowerUpType.CobraEnergyDrink);
                            manager.ActivatePowerUp(PowerUpType.CoinMagnet);
                            manager.ActivatePowerUp(PowerUpType.CrowdEvasion);
                            typeof(RelicSetHUD).GetField("powers", Any).SetValue(hud, manager);
                            var zone = state.AddComponent<LandmarkZoneManager>();
                            typeof(LandmarkZoneManager).GetField("<CompletedLaps>k__BackingField", Any).SetValue(zone, 1);
                            typeof(RelicSetHUD).GetField("zones", Any).SetValue(hud, zone);
                        }
                        Invoke(hud, "Update");
                    }
                });
            });
        }

        [MenuItem("Malolos Rush/UI Preview/Clear", false, 40)]
        static void ClearMenu() { SessionState.SetBool(LiveKey, false); last = null; Clean(Clear); }

        static void Clear()
        {
            pendingRoot = null; pendingBuild = null;
            var go = GameObject.Find(Root);
            while (go != null) { Object.DestroyImmediate(go); go = GameObject.Find(Root); }
            if (hiddenCanvas != null)
            {
                hiddenCanvas.enabled = sourceEnabled;
                if (!sourceHidden) SceneVisibilityManager.instance.Show(hiddenCanvas.gameObject, true);
            }
            hiddenCanvas = null;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        // ------------------------------------------------------------------

        /// <summary>Builds the home screen on a preview canvas, then optionally opens a menu screen over it.</summary>
        static void Menu(System.Action again, System.Action<Canvas> screen) => Clean(() => MenuNow(again, screen));
        static void MenuNow(System.Action again, System.Action<Canvas> screen)
        {
            Clear();
            if (MalolosUI.Art == null) { Warn("MalolosUIArt not found in Resources."); return; }
            var home = Object.FindFirstObjectByType<MainMenuHome>(FindObjectsInactive.Include);
            if (home == null) { Warn("Open the MainMenu scene first (no MainMenuHome found)."); return; }
            var source = home.GetComponentInParent<Canvas>().rootCanvas;

            var root = new GameObject(Root, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = source.sortingOrder + 100;
            var scaler = source.GetComponent<CanvasScaler>();
            if (scaler != null) EditorUtility.CopySerialized(scaler, root.GetComponent<CanvasScaler>());
            HideSource(source);

            Queue(again, root, r =>
            {
                var panel = new GameObject("Home", typeof(RectTransform));
                panel.transform.SetParent(r.transform, false);
                MalolosUI.Stretch((RectTransform)panel.transform);
                var copy = panel.AddComponent<MainMenuHome>();
                EditorUtility.CopySerialized(home, copy);
                Invoke(copy, "Build");
                copy.Refresh();
                screen?.Invoke(r.GetComponent<Canvas>());
            });
        }

        /// <summary>The screens lay themselves out from the canvas size, and a new overlay canvas only gets its
        /// size from the Game view on a later editor tick, so the build waits for that.</summary>
        static void Queue(System.Action again, GameObject root, System.Action<GameObject> build)
        {
            last = again;
            SessionState.SetBool(LiveKey, true);
            SessionState.SetString(ScreenKey, again.Method.Name);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            pendingRoot = root; pendingBuild = build; waited = 0;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (pendingRoot != null)
            {
                var rt = (RectTransform)pendingRoot.transform;
                if (rt.rect.width < 2f && ++waited < 120) { UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); return; }
                var root = pendingRoot; var build = pendingBuild;
                pendingRoot = null; pendingBuild = null;
                Clean(() => { build(root); Finish(root); });
                builtFor = Handles.GetMainGameViewSize();
                return;
            }
            if (last != null && GameObject.Find(Root) != null && Handles.GetMainGameViewSize() != builtFor) last();
        }

        static void Finish(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            Canvas.ForceUpdateCanvases();
            if (frameAfterBuild) { frameAfterBuild = false; Frame(root); }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            Debug.Log($"[UI Preview] {root.GetComponent<RectTransform>().rect.size} in the Game view. Malolos Rush > UI Preview > Clear removes it (it is never saved).");
        }

        /// <summary>Runs a preview step and, if the open scenes were clean just before it, keeps them clean:
        /// the preview objects are DontSave, so the dirty flag they raise is not a real change.</summary>
        static void Clean(System.Action step)
        {
            var clean = new List<UnityEngine.SceneManagement.Scene>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (sc.isLoaded && !sc.isDirty) clean.Add(sc);
            }
            step();
            var reset = typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (reset != null) foreach (var sc in clean) if (sc.isDirty) reset.Invoke(null, new object[] { sc });
        }

        static MainMenuManager Manager() => Object.FindFirstObjectByType<MainMenuManager>(FindObjectsInactive.Include);

        static T Get<T>(object o, string field) where T : class
            => o == null ? null : o.GetType().GetField(field, Any)?.GetValue(o) as T;

        static void Invoke(object o, string method)
        {
            if (o == null) return;
            o.GetType().GetMethod(method, Any)?.Invoke(o, null);
        }

        static void Warn(string msg) => EditorUtility.DisplayDialog("UI Preview", msg, "OK");
    }
}
