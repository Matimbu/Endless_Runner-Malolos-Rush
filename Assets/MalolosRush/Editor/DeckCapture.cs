#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>Editor-only: grabs defense-deck screenshots (Museum fully shown, flyover run, Barasoain showcase) into Logs/DeckShots.
    /// Writes no save data; the runner is made invincible only for this Play session.</summary>
    public static class DeckCapture
    {
        public const string Folder = "Logs/DeckShots";
        public static string Log = "";
        static int phase;
        static double t0;
        static int flyShots, baraShots;
        static double baraStart = -1;

        public static void Museum()
        {
            UserGuideCapture.SetGameViewSize(1080, 1920);
            foreach (var o in Object.FindObjectsByType<DevFpsOverlay>(FindObjectsSortMode.None)) o.enabled = false;
            var menu = Object.FindFirstObjectByType<MainMenuManager>(FindObjectsInactive.Include);
            if (menu == null) { Log = "no MainMenuManager"; return; }
            menu.OnMuseumButtonPressed();
            t0 = EditorApplication.timeSinceStartup; phase = 1;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Log = "museum opened";
        }

        public static void Run()
        {
            UserGuideCapture.SetGameViewSize(1080, 1920);
            flyShots = 0; baraShots = 0; baraStart = -1; phase = 10;
            SceneManager.LoadScene("GamePlay");
            t0 = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Log = "loading GamePlay";
        }

        public static void Watch()
        {
            UserGuideCapture.SetGameViewSize(1080, 1920);
            flyShots = 0; baraShots = 0; baraStart = -1; phase = 10;
            t0 = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            var pc = Object.FindFirstObjectByType<PlayerController>();
            Log = "watching, distance " + (pc != null ? pc.CurrentDistance.ToString("0") : "no player");
        }

        public static void MuseumOnCanvas()
        {
            UserGuideCapture.SetGameViewSize(1080, 1920);
            Canvas best = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && (best == null || c.sortingOrder > best.sortingOrder)) best = c;
            if (best == null) { Log = "no canvas"; return; }
            MenuScreen.Open<HeritageReelsScreen>(best, null, null);
            t0 = EditorApplication.timeSinceStartup; phase = 1;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            Log = "museum opened on " + best.name;
        }

        static void Shot(string name)
        {
            Directory.CreateDirectory(Folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder, name + ".png"), 1);
            Log += "\nshot " + name;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
            foreach (var o in Object.FindObjectsByType<DevFpsOverlay>(FindObjectsSortMode.None)) o.enabled = false;
            double t = EditorApplication.timeSinceStartup - t0;
            if (phase == 1 && t > 3) { Shot("museum_full"); phase = 2; }
            else if (phase == 2 && t > 5) { Log += "\nmuseum done"; EditorApplication.update -= Tick; }
            else if (phase >= 10)
            {
                var pc = Object.FindFirstObjectByType<PlayerController>();
                if (pc == null) return;
                pc.SetInvincible(true);
                float d = pc.CurrentDistance;
                if (flyShots < 4 && d > 330 + flyShots * 35) { Shot($"flyover_{flyShots}_{(int)d}m"); flyShots++; }
                var mgr = LandmarkShowcaseManager.Instance;
                if (mgr != null && mgr.IsShowcasing)
                {
                    var f = typeof(LandmarkShowcaseManager).GetField("landmarkNameText", BindingFlags.NonPublic | BindingFlags.Instance);
                    var label = f?.GetValue(mgr) as TMPro.TMP_Text;
                    string n = label != null ? label.text : "";
                    if (n.ToLower().Contains("barasoain"))
                    {
                        if (baraStart < 0) baraStart = EditorApplication.timeSinceStartup;
                        double bt = EditorApplication.timeSinceStartup - baraStart;
                        if (baraShots < 6 && bt > 0.8 + baraShots * 0.9) { Shot($"barasoain_{baraShots}"); baraShots++; }
                        if (baraShots >= 6) { Log += "\nrun done at " + (int)d + "m"; EditorApplication.update -= Tick; }
                    }
                }
                if (t > 240) { Log += "\ntimeout at " + (int)d + "m"; EditorApplication.update -= Tick; }
            }
        }
    }
}
#endif
