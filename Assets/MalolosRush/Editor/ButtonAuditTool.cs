#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Play-mode test helper (10 Nov 2026): opens every menu screen, lists every button and whether anything is wired to it,
/// and (click mode) presses the safe ones, recording any error or exception. Risky buttons (exit, sign-in/out, reset,
/// purchases, email, play/scene loads) are only checked for wiring, never pressed. Test only; changes no game code.
/// </summary>
public static class ButtonAuditTool
{
    static readonly Regex Risky = new Regex("Exit|Quit|Sign|Google|Reset|Delete|Clear|Buy|Purchase|Admin|Unlock|Report|Email|Sync|Import|Fresh|Restore|Associate|Reactivate|Retry|Credit|Link|Url|Play|Watch|Start|Run", RegexOptions.IgnoreCase);

    public static int Listeners(UnityEngine.Events.UnityEventBase e)
    {
        var calls = typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(e);
        var rt = calls.GetType().GetField("m_RuntimeCalls", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(calls) as IList;
        return rt.Count + e.GetPersistentEventCount();
    }

    static string PathOf(Transform t, Transform stop)
    {
        var s = t.name;
        while (t.parent != null && t.parent != stop) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static bool Wired(Button b) => Listeners(b.onClick) > 0 || b.GetComponents<MonoBehaviour>().Any(m => m != b && m is IPointerClickHandler);

    public static Canvas MenuCanvas()
    {
        var home = UnityEngine.Object.FindAnyObjectByType<MainMenuHome>();
        if (home != null) return home.GetComponentInParent<Canvas>().rootCanvas;
        return UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).OrderByDescending(c => c.sortingOrder).FirstOrDefault();
    }

    static string ScanUnder(Transform root, string label, bool click, List<string> problems)
    {
        var sb = new StringBuilder();
        var buttons = root.GetComponentsInChildren<Button>(false);
        int dead = 0, clicked = 0;
        foreach (var b in buttons)
        {
            string p = PathOf(b.transform, root);
            if (!Wired(b)) { dead++; problems.Add(label + ": NO LISTENER " + p); continue; }
            if (!click || Risky.IsMatch(p) || p.Contains("Back")) continue;
            if (b == null || !b.isActiveAndEnabled || !b.interactable) continue;
            var canvas = root.GetComponentInParent<Canvas>().rootCanvas.transform;
            var before = new HashSet<Transform>(canvas.Cast<Transform>());
            string err = null;
            Application.LogCallback cb = (msg, st, type) => { if (type == LogType.Exception || type == LogType.Error) err = err ?? msg; };
            Application.logMessageReceived += cb;
            try { b.onClick.Invoke(); clicked++; }
            catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
            finally { Application.logMessageReceived -= cb; }
            if (err != null) problems.Add(label + ": ERROR clicking " + p + " -> " + err);
            foreach (Transform c in canvas.Cast<Transform>().ToList())
                if (!before.Contains(c) && c != root) UnityEngine.Object.Destroy(c.gameObject);
            if (root == null) break;
        }
        sb.Append(label + ": " + buttons.Length + " buttons, " + dead + " unwired, " + clicked + " pressed\n");
        return sb.ToString();
    }

    /// <summary>Scans the home menu and every MenuScreen page. Run in Play mode in MainMenu.</summary>
    public static string Run(bool click)
    {
        var canvas = MenuCanvas();
        if (canvas == null) return "No menu canvas found.";
        var problems = new List<string>();
        var sb = new StringBuilder();
        sb.Append(ScanUnder(canvas.transform, "HOME (all visible)", false, problems));
        var open = typeof(MenuScreen).GetMethod("Open", BindingFlags.Public | BindingFlags.Static);
        foreach (var t in TypeCache.GetTypesDerivedFrom<MenuScreen>().Where(t => !t.IsAbstract).OrderBy(t => t.Name))
        {
            MenuScreen screen = null;
            try
            {
                screen = (MenuScreen)open.MakeGenericMethod(t).Invoke(null, new object[] { canvas, null, null });
                sb.Append(ScanUnder(screen.transform, t.Name, click, problems));
            }
            catch (Exception ex)
            {
                var inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                problems.Add(t.Name + ": FAILED TO OPEN -> " + inner.GetType().Name + ": " + inner.Message);
            }
            if (screen != null) UnityEngine.Object.Destroy(screen.gameObject);
        }
        sb.Append("\nPROBLEMS (" + problems.Count + "):\n" + string.Join("\n", problems));
        return sb.ToString();
    }

    // ------------------------------------------------------------------ real crawl through the menu, with frames between steps
    public const string ReportPath = "Temp/button_audit.txt";
    static IEnumerator crawl; static int waitUntil; static string action = "start";
    static StringBuilder log; static List<string> errs;
    public static bool Running => crawl != null;

    public static void StartCrawl(string[] home)
    {
        log = new StringBuilder(); errs = new List<string>();
        crawl = Crawl(home); waitUntil = 0;
        Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }
    static void OnLog(string msg, string st, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            errs.Add("[" + action + "] " + type + ": " + msg.Split('\n')[0] + (st != null ? " @ " + st.Split('\n')[0] : ""));
    }
    static void Finish(string why)
    {
        EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog; crawl = null;
        log.Append("\n" + why + "\nERRORS (" + errs.Count + "):\n" + string.Join("\n", errs.Distinct()));
        System.IO.File.WriteAllText(ReportPath, log.ToString());
    }
    static void Tick()
    {
        if (crawl == null) return;
        if (!EditorApplication.isPlaying) { Finish("Play mode stopped early."); return; }
        if (Time.frameCount < waitUntil) return;
        try { if (crawl.MoveNext()) waitUntil = Time.frameCount + (crawl.Current is int f ? f : 1); else Finish("DONE"); }
        catch (Exception ex) { errs.Add("[" + action + "] CRAWLER: " + ex); Finish("Crawler crashed."); }
    }

    static Transform Root => MenuCanvas().transform;
    static List<Transform> Layers(HashSet<Transform> baseline) => Root.Cast<Transform>().Where(t => !baseline.Contains(t) && t.gameObject.activeInHierarchy).ToList();
    static Button Find(Transform layer, string path) => layer == null ? null : layer.GetComponentsInChildren<Button>(false).FirstOrDefault(b => PathOf(b.transform, layer) == path);
    static Button HomeButton(string name) => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name && b.isActiveAndEnabled);
    static bool OpenTarget(string h)
    {
        var hb = HomeButton(h);
        if (hb != null) { hb.onClick.Invoke(); return true; }
        var t = TypeCache.GetTypesDerivedFrom<MenuScreen>().FirstOrDefault(x => x.Name == h);
        if (t == null) return false;
        typeof(MenuScreen).GetMethod("Open", BindingFlags.Public | BindingFlags.Static).MakeGenericMethod(t).Invoke(null, new object[] { MenuCanvas(), null, null });
        return true;
    }
    static void Press(Button b) { action = action; b.onClick.Invoke(); }
    static void CloseAll(HashSet<Transform> keep)
    {
        foreach (var t in Root.Cast<Transform>().Reverse().ToList())
        {
            if (keep.Contains(t)) continue;
            var s = t.GetComponent<MenuScreen>();
            if (s != null) s.Close(); else UnityEngine.Object.Destroy(t.gameObject);
        }
    }
    static string Describe(Transform layer)
    {
        var bs = layer.GetComponentsInChildren<Button>(false);
        var dead = bs.Where(b => !Wired(b)).Select(b => PathOf(b.transform, layer)).ToList();
        foreach (var d in dead) errs.Add("[" + action + "] UNWIRED BUTTON " + layer.name + "/" + d);
        return layer.name + " (" + bs.Length + " buttons" + (dead.Count > 0 ? ", " + dead.Count + " UNWIRED" : "") + ")";
    }

    static IEnumerator Crawl(string[] home)
    {
        var baseline = new HashSet<Transform>(Root.Cast<Transform>());
        foreach (var h in home)
        {
            action = "HOME>" + h;
            if (!OpenTarget(h)) { errs.Add("[" + action + "] home button / screen missing"); continue; }
            yield return 30;
            var opened = Layers(baseline);
            if (opened.Count == 0) { errs.Add("[" + action + "] pressing it opened nothing"); continue; }
            var screen = opened.Last();
            log.Append("\n== " + h + " -> " + string.Join(", ", opened.Select(Describe)) + "\n");
            var after = new HashSet<Transform>(Root.Cast<Transform>());
            var paths = screen.GetComponentsInChildren<Button>(false).Where(Wired).Select(b => PathOf(b.transform, screen)).Distinct().ToList();
            int pressed = 0, skipped = 0, closedScreen = 0;
            foreach (var p in paths)
            {
                bool back = p.Contains("Back");
                if (Risky.IsMatch(string.Join("/", p.Split('/').Reverse().Take(2)))) { skipped++; log.Append("   skip (risky, wiring OK): " + p + "\n"); continue; }
                if (screen == null || !screen.gameObject.activeInHierarchy)
                {
                    CloseAll(baseline); yield return 10;
                    action = "HOME>" + h + " (reopen)"; if (!OpenTarget(h)) break; yield return 30;
                    opened = Layers(baseline); if (opened.Count == 0) break; screen = opened.Last(); after = new HashSet<Transform>(Root.Cast<Transform>());
                }
                var b = Find(screen, p);
                if (b == null || !b.interactable) { log.Append("   not pressable now: " + p + "\n"); continue; }
                action = h + ">" + p;
                b.onClick.Invoke(); pressed++; yield return 20;
                var extra = Layers(after).Where(t => t != screen).ToList();
                string res = screen == null || !screen.gameObject.activeInHierarchy ? "closed the screen" : extra.Count > 0 ? "opened " + string.Join(", ", extra.Select(Describe)) : "ok";
                if (res == "closed the screen") closedScreen++;
                if (back && res != "closed the screen") errs.Add("[" + action + "] Back button did not close the screen");
                log.Append("   pressed " + p + " -> " + res + "\n");
                foreach (var t in extra) { var s = t.GetComponent<MenuScreen>(); if (s != null) s.Close(); else UnityEngine.Object.Destroy(t.gameObject); }
                yield return 5;
            }
            log.Append("   summary: " + paths.Count + " wired, " + pressed + " pressed, " + skipped + " skipped as risky\n");
            CloseAll(baseline); yield return 15;
        }
    }
}
#endif
