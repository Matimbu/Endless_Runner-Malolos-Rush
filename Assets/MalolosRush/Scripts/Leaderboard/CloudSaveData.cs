using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Raw, explicitly approved progression only. No ownership getter or device setting is read here.</summary>
public static class CloudSaveData
{
    public const int Version = 1, MaxSnapshotLength = 131072;
    [Serializable] public sealed class Key { public string key, kind; }
    [Serializable] public sealed class Skin { public string id; public bool free, female; }
    [Serializable] public sealed class Catalog { public Key[] keys; public Skin[] skins; }
    [Serializable] public sealed class Value { public string key, text; public int number; }
    [Serializable] public sealed class Progress { public List<Value> values = new List<Value>(); }
    [Serializable] public sealed class Snapshot
    {
        public int schemaVersion = Version;
        public long revision, sessionGeneration, lastConfirmedRevision, updatedAt;
        public string activeDevice, sessionId, operationId;
        public Progress progress = new Progress();
    }
    [Serializable] public sealed class Envelope { public int version = Version; public long updatedAt; public string snapshot; }
    static Catalog catalog;
    public static Catalog Whitelist => catalog ?? (catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("CloudSaveWhitelist").text));
    static bool IsText(Key k) => k.kind == "Selection" || k.kind == "Headwear" || k.kind == "RunId" || k.kind == "Ledger";
    public static string BestKey(string uid) => string.IsNullOrEmpty(uid) ? "HighScore" : "OnlineBest_" + uid;
    public static Progress Capture(string uid)
    {
        var p = new Progress();
        foreach (var k in Whitelist.keys)
        {
            string local = k.key == "HighScore" ? BestKey(uid) : k.key;
            if (!PlayerPrefs.HasKey(local)) continue;
            var v = new Value { key = k.key };
            if (IsText(k)) v.text = PlayerPrefs.GetString(local, "");
            else v.number = PlayerPrefs.GetInt(local, 0);
            // Normalize supported level/mask ranges, never infer developer ownership.
            if (k.kind == "Level") v.number = Mathf.Clamp(v.number, 1, PowerUpUpgrades.MaxLevel);
            if (k.kind == "Mask") v.number &= 511;
            p.values.Add(v);
        }
        RepairSelections(p);
        if (!ValidProgress(p)) throw new InvalidDataException("Local progression needs recovery.");
        return p;
    }
    public static Progress Copy(Progress p) => JsonUtility.FromJson<Progress>(JsonUtility.ToJson(p));
    public static bool Equal(Progress a, Progress b) => JsonUtility.ToJson(a) == JsonUtility.ToJson(b);
    public static int Number(Progress p, string key) => p.values.FirstOrDefault(v => v.key == key)?.number ?? 0;
    public static string Text(Progress p, string key) => p.values.FirstOrDefault(v => v.key == key)?.text ?? "";
    public static void Set(Progress p, string key, int value)
    {
        var v = p.values.FirstOrDefault(x => x.key == key);
        if (v == null) { v = new Value { key = key }; p.values.Add(v); }
        v.number = value;
    }
    public static void Apply(Progress source, string uid)
    {
        var p = Copy(source);
        if (!ValidProgress(p)) throw new InvalidDataException("Invalid progression.");
        RepairSelections(p);
        // All approved keys are replaced, including absent keys, so accounts never inherit each other's data.
        // Developer Mode rule (see AdminMode): while it is on, a cloud restore never overwrites or repairs the local selections
        // (equipped skin, female outfit, headwear), because those may be unowned items chosen through the unlock-all switch.
        bool developer = AdminMode.UnlockAll;
        foreach (var k in Whitelist.keys)
        {
            if (developer && (k.kind == "Selection" || k.kind == "Headwear")) continue;
            var v = p.values.FirstOrDefault(x => x.key == k.key);
            string local = k.key == "HighScore" ? BestKey(uid) : k.key;
            if (v == null) PlayerPrefs.DeleteKey(local);
            else if (IsText(k)) PlayerPrefs.SetString(local, v.text ?? "");
            else PlayerPrefs.SetInt(local, v.number);
        }
        PlayerPrefs.Save();
    }
    // The authoritative wallet, ledger, equipped choices and run-award ID always come from the first argument.
    // Only callers with an approved SAME-account or explicit guest-import source may call this.
    public static Progress MergePermanent(Progress authoritative, Progress approved)
    {
        var p = Copy(authoritative);
        foreach (var k in Whitelist.keys)
        {
            int a = Number(p, k.key), b = Number(approved, k.key);
            if (k.kind == "Flag") Set(p, k.key, a == 1 || b == 1 ? 1 : 0);
            else if (k.kind == "Mask") Set(p, k.key, (a | b) & 511);
            else if (k.kind == "Level") Set(p, k.key, Mathf.Clamp(Math.Max(a, b), 1, PowerUpUpgrades.MaxLevel));
            else if (k.kind == "Best") Set(p, k.key, Math.Max(a, b));
        }
        Sort(p); RepairSelections(p);
        return p;
    }
    static void Sort(Progress p) => p.values = p.values.OrderBy(v => v.key, StringComparer.Ordinal).ToList();
    static bool Owned(Progress p, string id, bool femaleOnly = false)
    {
        var skin = Whitelist.skins.FirstOrDefault(s => s.id == id);
        return skin != null && (!femaleOnly || skin.female) && (skin.free || Number(p, "SkinOwned_" + id) == 1);
    }
    static void RepairSelections(Progress p)
    {
        foreach (var v in p.values)
        {
            if (v.key == "EquippedSkin" && !Owned(p, v.text)) v.text = WardrobeSelection.MaleStudent;
            if (v.key == "MalolosRush.FemaleOutfit" && !Owned(p, v.text, true)) v.text = WardrobeSelection.FemaleUniform;
            if (v.key == "MalolosRush.Headwear" && v.text != HeadwearSelection.None && v.text != HeadwearSelection.SingkabanFlowers)
                v.text = HeadwearSelection.None;
        }
        Sort(p);
    }
    public static bool ValidProgress(Progress p)
    {
        if (p == null || p.values == null || p.values.Count > Whitelist.keys.Length) return false;
        var seen = new HashSet<string>();
        foreach (var v in p.values)
        {
            if (v == null || v.key == null || !seen.Add(v.key)) return false;
            var k = Whitelist.keys.FirstOrDefault(x => x.key == v.key);
            if (k == null) return false;
            if (IsText(k))
            {
                if (v.text == null || v.text.Length > (k.kind == "Ledger" ? 32768 : 128)) return false;
                if (k.kind == "Ledger" && !ValidLedger(v.text)) return false;
            }
            else if (v.number < 0 || (k.kind == "Flag" && v.number > 1) || (k.kind == "Mask" && v.number > 511)
                || (k.kind == "Level" && (v.number < 1 || v.number > PowerUpUpgrades.MaxLevel))) return false;
        }
        return true;
    }
    static JObject ParseObject(string json)
    {
        using (var reader = new JsonTextReader(new StringReader(json)) { MaxDepth = 12, DateParseHandling = DateParseHandling.None })
        {
            var obj = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new InvalidDataException("Trailing JSON.");
            return obj;
        }
    }
    static bool Fields(JObject o, params string[] fields) => o != null && o.Properties().Count() == fields.Length
        && fields.All(f => o.Property(f) != null);
    static bool Integer(JToken t, long min, long max) => t?.Type == JTokenType.Integer && (decimal)t >= min && (decimal)t <= max;
    static bool String(JToken t, int max) => t?.Type == JTokenType.String && ((string)t).Length <= max;
    public static bool ValidLedger(string json)
    {
        try
        {
            var o = ParseObject(json);
            var r = JsonUtility.FromJson<RunLedger.Records>(json);
            if (r == null || r.routeStops == null || r.routeStops.Length > 31 || r.lastRun == null) return false;
            // Accept absent legacy fields, but reject unknown fields/types and non-finite/negative counts.
            var integers = new HashSet<string>(new[] { "runs", "laps", "quizAttempts", "quizCorrect", "correctStreak", "bestStreak", "bestRelicRun", "foodCollected", "exploredMask" });
            foreach (var field in o.Properties())
            {
                if (integers.Contains(field.Name)) { if (!Integer(field.Value, 0, int.MaxValue)) return false; }
                else if (field.Name == "distance" || field.Name == "bestDistance")
                { if (!FiniteNonnegative(field.Value)) return false; }
                else if (field.Name == "ran500WithRelic" || field.Name == "completedSet")
                { if (field.Value.Type != JTokenType.Boolean) return false; }
                else if (field.Name == "routeStops")
                { if (!(field.Value is JArray stops) || stops.Count > 31 || stops.Any(s => !String(s, 160))) return false; }
                else if (field.Name == "lastRun")
                {
                    if (!(field.Value is JObject last)) return false;
                    foreach (var f in last.Properties())
                    {
                        if (new[] { "valid", "newBestDistance", "newHighScore" }.Contains(f.Name)) { if (f.Value.Type != JTokenType.Boolean) return false; }
                        else if (f.Name == "sets") { if (!String(f.Value, 4096)) return false; }
                        else if (f.Name == "distance") { if (!FiniteNonnegative(f.Value)) return false; }
                        else if (new[] { "laps", "pieces", "quizzesTaken", "quizzesPassed", "score", "newStops", "stopsReached" }.Contains(f.Name))
                        { if (!Integer(f.Value, 0, int.MaxValue)) return false; }
                        else return false;
                    }
                }
                else return false;
            }
            long validMask = (1L << r.routeStops.Length) - 1;
            return (r.exploredMask & ~validMask) == 0 && r.quizCorrect <= r.quizAttempts && r.correctStreak <= r.bestStreak
                && r.lastRun.quizzesPassed <= r.lastRun.quizzesTaken;
        }
        catch { return false; }
    }
    static bool FiniteNonnegative(JToken v)
    {
        if (v.Type != JTokenType.Integer && v.Type != JTokenType.Float) return false;
        double d = (double)v;
        return !double.IsNaN(d) && !double.IsInfinity(d) && d >= 0 && d <= float.MaxValue;
    }
    public static string Encode(Snapshot s)
    {
        string snapshot = JsonUtility.ToJson(s);
        if (snapshot.Length > MaxSnapshotLength || !ValidProgress(s.progress)) throw new InvalidDataException("Save is too large or invalid.");
        return JsonUtility.ToJson(new Envelope { snapshot = snapshot, updatedAt = s.updatedAt });
    }
    public static bool TryDecode(string body, out Snapshot snapshot)
    {
        snapshot = null;
        if (body == null || body.Length > MaxSnapshotLength * 2 + 1024) return false;
        try
        {
            var e = ParseObject(body);
            if (!Fields(e, "version", "updatedAt", "snapshot") || !Integer(e["version"], Version, Version)
                || !Integer(e["updatedAt"], 0, long.MaxValue) || !String(e["snapshot"], MaxSnapshotLength)) return false;
            string json = (string)e["snapshot"];
            var s = ParseObject(json);
            if (!Fields(s, "schemaVersion", "revision", "sessionGeneration", "lastConfirmedRevision", "updatedAt", "activeDevice", "sessionId", "operationId", "progress")
                || !Integer(s["schemaVersion"], Version, Version) || !Integer(s["revision"], 1, 9007199254740990L)
                || !Integer(s["sessionGeneration"], 1, 9007199254740990L) || !Integer(s["lastConfirmedRevision"], 0, 9007199254740990L)
                || !Integer(s["updatedAt"], 0, long.MaxValue) || (long)s["updatedAt"] != (long)e["updatedAt"]
                || (long)s["lastConfirmedRevision"] >= (long)s["revision"]
                || !GuidString(s["activeDevice"]) || !GuidString(s["sessionId"]) || !GuidString(s["operationId"])) return false;
            if (!(s["progress"] is JObject p) || !Fields(p, "values") || !(p["values"] is JArray values) || values.Count > Whitelist.keys.Length) return false;
            foreach (var v in values)
                if (!(v is JObject value) || !Fields(value, "key", "text", "number") || !String(value["key"], 160)
                    || (value["text"].Type != JTokenType.Null && !String(value["text"], 32768)) || !Integer(value["number"], 0, int.MaxValue)) return false;
            snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (!ValidProgress(snapshot.progress)) { snapshot = null; return false; }
            RepairSelections(snapshot.progress);
            return true;
        }
        catch { return false; }
    }
    static bool GuidString(JToken t) => String(t, 32) && Guid.TryParseExact((string)t, "N", out _);
    public static bool OwnsSession(Snapshot remote, string device, string session, long generation) => remote != null
        && remote.activeDevice == device && remote.sessionId == session && remote.sessionGeneration == generation;
}
