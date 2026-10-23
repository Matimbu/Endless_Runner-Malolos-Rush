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
                if (s == PlayModeStateChange.ExitingEditMode) Clear();
                if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RestoreLive;
            };
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.update += Tick;
            EditorApplication.delayCall += RestoreLive;
        }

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
                s.BaseDurations = Get<List<float>>(m, "powerUpBaseDurations") ?? s.BaseDurations;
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
