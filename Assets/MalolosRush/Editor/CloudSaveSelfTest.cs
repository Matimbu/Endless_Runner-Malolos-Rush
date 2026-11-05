#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using SQLite;
using UnityEditor;
using UnityEngine;

/// <summary>Runs the production save state machine with isolated mocked Firebase and exact save restoration.</summary>
public static class CloudSaveSelfTest
{
    const string A = "cloud_selftest_A", B = "cloud_selftest_B";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] sealed class SavedPref { public string key, text, kind; public bool exists; public int number; }
    [Serializable] sealed class Backup { public List<SavedPref> prefs = new List<SavedPref>(); }
    static readonly Dictionary<string, SavedPref> prefs = new Dictionary<string, SavedPref>();
    static readonly List<GameObject> objects = new List<GameObject>();
    static readonly List<string> report = new List<string>();
    static string backupPath;
    static void Preserve(string key, string kind = "string")
    {
        if (prefs.ContainsKey(key)) return;
        prefs[key] = new SavedPref { key = key, kind = kind, exists = PlayerPrefs.HasKey(key),
            text = kind == "string" ? PlayerPrefs.GetString(key, "") : null, number = kind == "int" ? PlayerPrefs.GetInt(key, 0) : 0 };
        File.WriteAllText(backupPath, JsonUtility.ToJson(new Backup { prefs = prefs.Values.ToList() }, true));
    }
    static void Check(bool condition, string text)
    {
        if (!condition) throw new Exception("CLOUD SAVE FAIL: " + text);
        report.Add("PASS " + text);
    }
    static void Drain(IEnumerator operation)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(operation); int budget = 10000;
        try
        {
            while (stack.Count > 0 && budget-- > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                if (top.Current is IEnumerator nested) stack.Push(nested);
            }
            if (budget <= 0) throw new Exception("Unbounded save retry.");
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }
    sealed class Server
    {
        public readonly Dictionary<string, CloudSaveData.Snapshot> saves = new Dictionary<string, CloudSaveData.Snapshot>();
        public int writes, reads, tag;
        public bool denyRead, timeoutWrite, loseAck, conflict;
        public string invalidBody;
        public Action duringWrite;
        public IEnumerator Transport(string uid, string method, string body, string match, Action<bool, string, string, long> done)
        {
            if (method == "GET")
            {
                reads++;
                done(!denyRead, invalidBody ?? (saves.TryGetValue(uid, out var s) ? CloudSaveData.Encode(s) : "null"), "\"v" + tag + "\"", denyRead ? 403 : 200);
            }
            else
            {
                Check(reads > 0 && match == "\"v" + tag + "\"", "PUT uses a downloaded ETag");
                writes++;
                if (timeoutWrite) { done(false, null, null, 0); yield break; }
                if (conflict) { conflict = false; tag++; done(false, null, null, 412); yield break; }
                Check(CloudSaveData.TryDecode(body, out var candidate), "PUT contains a valid bounded snapshot");
                saves[uid] = candidate; tag++;
                duringWrite?.Invoke(); duringWrite = null;
                done(!loseAck, null, null, loseAck ? 0 : 200); loseAck = false;
            }
            yield break;
        }
    }
    static CloudSave New(string uid, Server server, string installation = null)
    {
        var go = new GameObject("IsolatedCloudSaveTest"); objects.Add(go);
        var service = go.AddComponent<CloudSave>();
        service.TransportForTests = server.Transport; service.LocalKeyWrittenForTests = key => Preserve(key);
        service.Initialize(uid, installation ?? Guid.NewGuid().ToString("N"));
        return service;
    }
    static void Capture(CloudSave s) => typeof(CloudSave).GetMethod("CaptureChanges", Private).Invoke(s, null);
    static CloudSaveData.Progress Empty() => new CloudSaveData.Progress();
    static CloudSaveData.Progress Progress(int coins = 2000, int relics = 35)
    {
        var p = Empty();
        CloudSaveData.Set(p, "TotalCoins", coins); CloudSaveData.Set(p, RelicWallet.SaveKey, relics);
        CloudSaveData.Set(p, "SkinOwned_Skin_Katipunero", 1);
        CloudSaveData.Set(p, "MuseumUnlocked_v1_barasoain_church", 1);
        CloudSaveData.Set(p, "PowerUpLevel_CoinMagnet", 3);
        CloudSaveData.Set(p, "HighScore", 12345);
        return p;
    }
    static CloudSaveData.Snapshot Remote(CloudSaveData.Progress p) => new CloudSaveData.Snapshot
    {
        revision = 4, sessionGeneration = 2, lastConfirmedRevision = 3,
        activeDevice = Guid.NewGuid().ToString("N"), sessionId = Guid.NewGuid().ToString("N"), operationId = Guid.NewGuid().ToString("N"), progress = p
    };
    static void Clear(string uid = A) => CloudSaveData.Apply(Empty(), uid);
    static void RunCases()
    {
        // A: a new installation cannot PUT before downloading/restoring existing data.
        Clear(); var server = new Server(); server.saves[A] = Remote(Progress());
        string backendA = Guid.NewGuid().ToString("N");
        var a = New(A, server, backendA);
        var singleton = typeof(CloudSave).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        singleton.SetValue(null, a);
        try { Check(!CloudSave.CanMutate && !RelicWallet.TryBuy("SkinOwned_SK_Festival_M", 1) && !PowerUpUpgrades.TryUpgrade(PowerUpType.CoinMagnet),
            "A account purchases stay blocked before restoration completes"); }
        finally { singleton.SetValue(null, null); }
        Drain(a.Synchronize());
        Check(PlayerPrefs.GetInt("TotalCoins") == 2000 && RelicWallet.Balance == 35 && a.Profile.verified && !a.Profile.dirty, "A new device restores authoritative wallets before activation");
        Check(PlayerPrefs.GetInt("SkinOwned_Skin_Katipunero") == 1 && PlayerPrefs.GetInt("MuseumUnlocked_v1_barasoain_church") == 1
            && PowerUpUpgrades.GetLevel(PowerUpType.CoinMagnet) == 3, "A restores owned outfits, Museum purchases and upgrades");
        Check(PlayerPrefs.GetInt(CloudSaveData.BestKey(A)) == 12345, "A maps account best score without changing guest scores or SQLite");

        // B: approved same-account permanent data uses OR, not a wallet merge.
        var approved = Progress(9999, 100); CloudSaveData.Set(approved, "SkinOwned_SK_Festival_M", 1);
        CloudSaveData.Set(approved, "AlbumPieceMask_v1_barasoain_church", 4);
        var authoritative = Progress(2000, 20); CloudSaveData.Set(authoritative, "AlbumPieceMask_v1_barasoain_church", 3);
        var merged = CloudSaveData.MergePermanent(authoritative, approved);
        Check(CloudSaveData.Number(merged, "SkinOwned_SK_Festival_M") == 1 && CloudSaveData.Number(merged, "SkinOwned_Skin_Katipunero") == 1, "B retains different permanent ownership flags");
        Check(CloudSaveData.Number(merged, "AlbumPieceMask_v1_barasoain_church") == 7, "B collection masks use bitwise OR");
        Check(CloudSaveData.Number(merged, RelicWallet.SaveKey) == 20 && CloudSaveData.Number(merged, "TotalCoins") == 2000, "C stale wallet cannot regenerate spent coins or relics");
        PlayerPrefs.SetInt("PowerUpLevel_Motorcycle", 999);
        Check(CloudSaveData.Number(CloudSaveData.Capture(A), "PowerUpLevel_Motorcycle") == PowerUpUpgrades.MaxLevel, "B power-up capture clamps to implemented maximum level");
        PlayerPrefs.DeleteKey("PowerUpLevel_Motorcycle");

        // D: offline local reward and a real wallet purchase, restart, reconnect. No double charge.
        PlayerPrefs.SetInt(RelicWallet.SaveKey, 100);
        Check(RelicWallet.TryBuy("SkinOwned_Skin_Singkaban_F_Test", 85) && !RelicWallet.TryBuy("SkinOwned_Skin_Singkaban_F_Test", 85), "D offline purchase charges exactly once");
        Check(RelicWallet.TryAwardRun("cloud-selftest-run", 5) && !RelicWallet.TryAwardRun("cloud-selftest-run", 5), "I run rewards bank once across repeated finalization calls");
        PlayerPrefs.SetInt("TotalCoins", 2100); Capture(a); server.timeoutWrite = true;
        Drain(a.Synchronize());
        Check(a.Profile.dirty && RelicWallet.Balance == 20, "D timeout preserves dirty local rewards and purchase");
        UnityEngine.Object.DestroyImmediate(a.gameObject);
        a = New(A, server, backendA);
        Check(a.Profile.dirty && a.Profile.verified && CloudSaveData.Number(a.Profile.progress, "TotalCoins") == 2100,
            "D dirty active profile survives service destruction and startup restoration");
        server.timeoutWrite = false; server.conflict = true; Drain(a.Synchronize());
        Check(!a.Profile.dirty && CloudSaveData.Number(server.saves[A].progress, RelicWallet.SaveKey) == 20, "D reconnect verifies session and retries 412 after rereading");

        // A lost acknowledgment is reconciled by operation ID; mutations during flight remain dirty.
        PlayerPrefs.SetInt("TotalCoins", 2200); Capture(a); server.loseAck = true; Drain(a.Synchronize());
        int lostWrites = server.writes; Check(a.Profile.dirty, "D lost acknowledgment does not clear dirty");
        Drain(a.Synchronize()); Check(!a.Profile.dirty && server.writes == lostWrites, "D acknowledged operation is recovered by GET without a duplicate write");
        PlayerPrefs.SetInt("TotalCoins", 2300); Capture(a);
        server.duringWrite = () => PlayerPrefs.SetInt("TotalCoins", 2400);
        Drain(a.Synchronize()); Check(a.Profile.dirty, "D old response cannot clear a newer mutation");
        Drain(a.Synchronize()); Check(!a.Profile.dirty && CloudSaveData.Number(server.saves[A].progress, "TotalCoins") == 2400, "D newer mutation uploads on the next serialized operation");

        // E: Phone B activates while Phone A has pending offline rewards.
        PlayerPrefs.SetInt(RelicWallet.SaveKey, 100); Capture(a);
        var pendingA = CloudSaveData.Copy(a.Profile.progress);
        Clear(); var b = New(A, server); Drain(b.Synchronize());
        Check(RelicWallet.Balance == 20, "C new device restores 20 after an 80-relic spend rather than stale 100");
        CloudSaveData.Apply(pendingA, A); int oldWrites = server.writes;
        Drain(a.Synchronize());
        Check(a.NeedsAttention == CloudSave.Attention.AnotherDevice && server.writes == oldWrites && a.Profile.dirty
            && CloudSaveData.Number(a.Profile.progress, RelicWallet.SaveKey) == 100, "E stale device stops writes and preserves its pending wallet");
        UnityEngine.Object.DestroyImmediate(a.gameObject); a = New(A, server, backendA);
        Check(a.Profile.requiresReactivation && a.Profile.dirty, "E known device takeover and pending wallet survive restart");
        a.ApproveReactivation(); Drain(a.Synchronize());
        Check(a.Profile.verified && RelicWallet.Balance == 20, "E deliberate reactivation restores cloud wallet and retains a local recovery copy");

        // A pending paid item must not be OR-ed into an older, unspent cloud wallet during takeover recovery.
        Clear(); var paidServer = new Server(); paidServer.saves[A] = Remote(Progress(1000, 100));
        var paid = New(A, paidServer); Drain(paid.Synchronize());
        Check(RelicWallet.TryBuy("SkinOwned_SK_Festival_M", 80), "C offline purchase spends 100 to 20 before takeover");
        Capture(paid); var offlinePurchase = CloudSaveData.Copy(paid.Profile.progress);
        Clear(); var paidOther = New(A, paidServer); Drain(paidOther.Synchronize());
        CloudSaveData.Apply(offlinePurchase, A); Drain(paid.Synchronize()); paid.ApproveReactivation(); Drain(paid.Synchronize());
        string paidScope = (string)typeof(CloudSave).GetField("scope", Private).GetValue(paid);
        bool recovery = prefs.Keys.Where(k => k.StartsWith(paidScope + "Recovery_")).Any(k =>
        {
            var local = JsonUtility.FromJson<CloudSave.LocalProfile>(PlayerPrefs.GetString(k));
            return CloudSaveData.Number(local.progress, RelicWallet.SaveKey) == 20 && CloudSaveData.Number(local.progress, "SkinOwned_SK_Festival_M") == 1;
        });
        Check(RelicWallet.Balance == 100 && PlayerPrefs.GetInt("SkinOwned_SK_Festival_M", 0) == 0 && recovery,
            "C restoring unspent cloud wallet does not make an unuploaded purchase free; paid item and spent wallet remain together in recovery");
        // Return to A's independent simulated installation before the account-isolation checks.
        CloudSaveData.Apply(a.Profile.progress, A);

        Clear(); CloudSaveData.Apply(offlinePurchase, A); var legacy = New(A, paidServer);
        int legacyWrites = paidServer.writes; Drain(legacy.Synchronize());
        Check(legacy.NeedsAttention == CloudSave.Attention.RevisionConflict && paidServer.writes == legacyWrites,
            "C legacy local paid progress without a confirmed baseline requires recovery instead of a silent ownership/wallet merge");
        var beforeRollback = paidServer.saves[A];
        paidServer.saves[A] = Remote(Progress(1000, 100));
        CloudSaveData.Apply(paid.Profile.progress, A); int rollbackWrites = paidServer.writes;
        Drain(paid.Synchronize()); paid.ApproveReactivation(); Drain(paid.Synchronize());
        Check(paid.NeedsAttention == CloudSave.Attention.RevisionConflict && paidServer.writes == rollbackWrites,
            "C a cloud revision moving backward cannot be accepted even by reactivation");
        paidServer.saves[A] = beforeRollback;
        CloudSaveData.Apply(a.Profile.progress, A);

        // F: the same installation switches UIDs, never using the outgoing account as an import source.
        server.saves[B] = Remote(Progress(50, 2)); server.saves[B].progress.values.RemoveAll(v => v.key.StartsWith("SkinOwned_") || v.key.StartsWith("MuseumUnlocked_"));
        a.SwitchProfile(B); Drain(a.Synchronize());
        Check(PlayerPrefs.GetInt("TotalCoins") == 50 && RelicWallet.Balance == 2 && PlayerPrefs.GetInt("SkinOwned_Skin_Katipunero", 0) == 0, "F account B cannot inherit A currency or purchases");
        a.SwitchProfile(A); Drain(a.Synchronize());
        Check(PlayerPrefs.GetInt("TotalCoins") == 2400 && RelicWallet.Balance == 20 && PlayerPrefs.GetInt("SkinOwned_Skin_Katipunero") == 1, "F switching back restores UID-scoped A progress");

        // G: toggling the real developer flag cannot alter captured gameplay data.
        PlayerPrefs.SetInt(AdminMode.Key, 0); string off = JsonUtility.ToJson(CloudSaveData.Capture(A));
        PlayerPrefs.SetInt(AdminMode.Key, 1); string on = JsonUtility.ToJson(CloudSaveData.Capture(A));
        Check(off == on && !on.Contains(AdminMode.Key), "G developer OFF/ON produces identical gameplay data, without admin keys");
        PlayerPrefs.SetInt(AdminMode.Key, 0); CloudSaveData.Apply(a.Profile.progress, A);
        Check(!HeritageMuseumCatalog.IsReelBought("katipunero") && PlayerPrefs.GetInt("SkinOwned_SK_Presidential_M", 0) == 0, "G disabling developer mode retains only raw legitimate purchases");

        // H: malformed snapshots fail closed. None can reset local progress or cause a PUT.
        string valid = CloudSaveData.Encode(server.saves[A]);
        var unsupported = JObject.Parse(valid); unsupported["version"] = 99;
        var malformedLedger = Progress(); malformedLedger.values.Add(new CloudSaveData.Value { key = RunLedger.SaveKey, text = "{\"runs\":-1}" });
        Check(!CloudSaveData.ValidProgress(malformedLedger), "H invalid Ledger rejected before application");
        foreach (var bad in new[] { "{", unsupported.ToString(), new string('x', CloudSaveData.MaxSnapshotLength * 2 + 1025), "{\"version\":1,\"version\":1}" })
        {
            server.invalidBody = bad; oldWrites = server.writes; int coins = PlayerPrefs.GetInt("TotalCoins");
            a.Retry(); Drain(a.Synchronize());
            Check(a.NeedsAttention == CloudSave.Attention.InvalidData && server.writes == oldWrites && PlayerPrefs.GetInt("TotalCoins") == coins, "H corrupt/unsupported/oversized/duplicate JSON cannot overwrite local or cloud save");
        }
        server.invalidBody = null; server.denyRead = true; oldWrites = server.writes; a.Retry(); Drain(a.Synchronize());
        Check(server.writes == oldWrites, "H permission denied is never treated as an absent cloud save");
        server.denyRead = false;

        // Explicit first association and guest imports; wallets remain authoritative for existing saves.
        Clear(); var guestServer = new Server(); var guest = New("", guestServer);
        PlayerPrefs.SetInt("TotalCoins", 900); PlayerPrefs.SetInt(RelicWallet.SaveKey, 90); PlayerPrefs.SetInt("SkinOwned_SK_Festival_M", 1); Capture(guest);
        guest.SwitchProfile(B); Drain(guest.Synchronize());
        Check(guest.NeedsAttention == CloudSave.Attention.NewAccount && guestServer.writes == 0, "Guest initial association waits for an explicit decision");
        // Existing leaderboard profile loading can write an account-best key before the cloud-save decision.
        PlayerPrefs.SetInt(CloudSaveData.BestKey(B), 450); Capture(guest);
        guest.ApproveInitialProgress(true); Drain(guest.Synchronize());
        Check(PlayerPrefs.GetInt("TotalCoins") == 900 && RelicWallet.Balance == 90 && !guest.CanImportGuest, "Guest approved first association preserves wallets and cannot repeat");
        Clear(); var imports = new Server(); imports.saves[A] = Remote(Progress(50, 2));
        var importer = New("", imports); PlayerPrefs.SetInt("TotalCoins", 900); PlayerPrefs.SetInt(RelicWallet.SaveKey, 90); PlayerPrefs.SetInt("SkinOwned_SK_Festival_M", 1); Capture(importer);
        importer.SwitchProfile(A); Drain(importer.Synchronize()); importer.ApproveGuestImport(); Drain(importer.Synchronize());
        Check(PlayerPrefs.GetInt("TotalCoins") == 50 && RelicWallet.Balance == 2 && PlayerPrefs.GetInt("SkinOwned_SK_Festival_M") == 1 && !importer.CanImportGuest,
            "Guest import retains permanent items once without transferring guest wallet");
        importer.SwitchProfile(""); Check(PlayerPrefs.GetInt("TotalCoins") == 900 && RelicWallet.Balance == 90, "Guest conflicting wallet remains in its isolated local profile");

        // A late old-account response cannot acknowledge, apply or upload the new account's raw profile.
        Clear(); var racing = new Server(); racing.saves[A] = Remote(Progress());
        var switching = New(A, racing); Drain(switching.Synchronize());
        PlayerPrefs.SetInt("TotalCoins", 2500); Capture(switching);
        racing.duringWrite = () => switching.SwitchProfile(B);
        Drain(switching.Synchronize());
        Check(!switching.Profile.verified && PlayerPrefs.GetInt("TotalCoins", 0) == 0 && !racing.saves.ContainsKey(B),
            "F late account A acknowledgment cannot affect account B or write A progress under B");

        // Simulate process death after replacing raw cache but before committing the identity change.
        Clear(); var crashServer = new Server(); crashServer.saves[A] = Remote(Progress(321, 12));
        string crashBackend = Guid.NewGuid().ToString("N"); var crash = New(A, crashServer, crashBackend); Drain(crash.Synchronize());
        crash.SwitchProfile(B); // journal remains; PlayerAccount still A at the simulated crash point
        UnityEngine.Object.DestroyImmediate(crash.gameObject); crash = New(A, crashServer, crashBackend);
        Check(PlayerPrefs.GetInt("TotalCoins") == 321 && RelicWallet.Balance == 12, "F interrupted switch restores A from its saved profile instead of assigning B raw data to A");

        PlayerPrefs.SetInt(AdminMode.Key, 0);
        PlayerPrefs.SetInt("TotalCoins", 1000); PlayerPrefs.SetInt("PowerUpLevel_CoinMagnet", 1);
        Check(PowerUpUpgrades.TryUpgrade(PowerUpType.CoinMagnet) && PlayerPrefs.GetInt("TotalCoins") == 800
            && PowerUpUpgrades.GetLevel(PowerUpType.CoinMagnet) == 2, "I real power-up upgrade deducts the expected coin price");
        var defaultSkin = AssetDatabase.LoadAssetAtPath<SkinDefinition>("Assets/MalolosRush/Data/Skins/Skin_Student.asset");
        Check(SkinShop.TryEquip(defaultSkin) && SkinShop.GetEquippedId() == WardrobeSelection.MaleStudent, "I existing skin equip remains functional");
        PlayerPrefs.SetString("EquippedSkin", "SK_Presidential_M");
        PlayerPrefs.SetString("MalolosRush.FemaleOutfit", WardrobeSelection.FemaleUniform);
        PlayerPrefs.SetString("MalolosRush.Headwear", HeadwearSelection.SingkabanFlowers);
        var selections = CloudSaveData.Capture(A); CloudSaveData.Apply(selections, A);
        Check(SkinShop.GetEquippedId() == WardrobeSelection.MaleStudent && PlayerPrefs.GetString("MalolosRush.FemaleOutfit") == WardrobeSelection.FemaleUniform
            && HeadwearSelection.IsFlowersEquipped, "G unowned outfit falls back while valid independent female and headwear choices survive");

        // Ensure the shipping manifest covers all real content definitions and excludes editor fixtures/settings.
        var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>("Assets/MalolosRush/Data/Skins/SkinCatalog.asset");
        Check(catalog.skins.All(s => s == null || CloudSaveData.Whitelist.keys.Any(k => k.key == "SkinOwned_" + s.skinId)), "Whitelist covers shipping SkinCatalog");
        Check(HeritageMuseumCatalog.Load().entries.All(e => e == null || string.IsNullOrEmpty(e.id)
            || CloudSaveData.Whitelist.keys.Any(k => k.key == HeritageMuseumCatalog.BoughtPrefix + e.id)), "Whitelist covers every Museum catalog purchase");
        Check(RelicAlbumCatalog.Load().sets.All(s => s == null || CloudSaveData.Whitelist.keys.Any(k => k.key == RelicAlbumProgress.KeyPrefix + s.setId)
            && (string.IsNullOrEmpty(s.albumRelicId) || CloudSaveData.Whitelist.keys.Any(k => k.key == RelicAlbumProgress.LegacyPieceMaskPrefix + s.albumRelicId))),
            "Whitelist covers all Album stories and supported legacy set masks");
        Check(CloudSaveData.Whitelist.keys.All(k => !k.key.Contains("Admin") && !k.key.Contains("Validation") && !k.key.Contains("Token_v") && !k.key.StartsWith("Online")), "Whitelist excludes identity, settings and editor fixtures");
        GameplayCases();
    }
    static void GameplayCases()
    {
        // The existing methods search globally for live players/spawners, so never run this against a loaded gameplay scene.
        if (UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length != 0
            || UnityEngine.Object.FindObjectsByType<RoadSpawner>(FindObjectsSortMode.None).Length != 0 || OnlineAccounts.Existing != null)
        { report.Add("SKIP isolated GameManager checks: close gameplay scene/online service first."); return; }
        var connectionField = typeof(ScoreDatabase).GetField("connection", BindingFlags.Static | BindingFlags.NonPublic);
        var oldConnection = connectionField.GetValue(null); var uploader = ScoreDatabase.Uploader;
        var onlineField = typeof(OnlineAccounts).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        var oldOnline = onlineField.GetValue(null); float time = Time.timeScale;
        string dbPath = Path.Combine(Path.GetDirectoryName(backupPath), "temporary-gameplay.db");
        var go = new GameObject("IsolatedGameManagerSaveTest");
        var onlineGo = new GameObject("IsolatedNoNetworkAccounts"); SQLiteConnection db = null;
        try
        {
            PlayerPrefs.SetString("OnlineUserId_v1", A); PlayerPrefs.SetString("OnlineUsername_v1", "CloudTest");
            var online = onlineGo.AddComponent<OnlineAccounts>(); onlineField.SetValue(null, online);
            db = new SQLiteConnection(dbPath); db.CreateTable<ScoreEntry>(); connectionField.SetValue(null, db); ScoreDatabase.Uploader = null;
            var gm = go.AddComponent<GameManager>();
            PlayerPrefs.SetInt("TotalCoins", 500); PlayerPrefs.SetInt(RelicWallet.SaveKey, 0);
            PlayerPrefs.DeleteKey(RelicWallet.LastAwardedRunKey);
            typeof(GameManager).GetField("coinsThisRun", Private).SetValue(gm, 40);
            typeof(GameManager).GetField("offeringRevive", Private).SetValue(gm, true);
            var revive = typeof(GameManager).GetMethod("AcceptRevive", Private);
            revive.Invoke(gm, null); revive.Invoke(gm, null);
            Check(PlayerPrefs.GetInt("TotalCoins") == 400 && gm.CoinsThisRun == 40, "I real revive callback deducts 100 only once");
            typeof(GameManager).GetField("relicsThisRun", Private).SetValue(gm, 5);
            var finalize = typeof(GameManager).GetMethod("FinalizeScoreAndShowGameOver", Private);
            finalize.Invoke(gm, new object[] { 100, 0 }); finalize.Invoke(gm, new object[] { 100, 0 });
            Check(PlayerPrefs.GetInt("TotalCoins") == 440 && RelicWallet.Balance == 5 && db.Table<ScoreEntry>().Count() == 1,
                "I real Game Over finalization banks coins/relics and inserts one score across repeat calls");
        }
        finally
        {
            Time.timeScale = time; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(onlineGo);
            onlineField.SetValue(null, oldOnline); db?.Close(); connectionField.SetValue(null, oldConnection); ScoreDatabase.Uploader = uploader;
        }
    }
    [MenuItem("Tools/Malolos Rush/Cloud Save Self-Test")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || CloudSave.Existing != null) throw new Exception("Stop Play before isolated save checks.");
        prefs.Clear(); objects.Clear(); report.Clear();
        string folder = "Library/CloudSaveTests/" + Guid.NewGuid().ToString("N"); Directory.CreateDirectory(folder);
        backupPath = folder + "/save-backup.json";
        // Back up every approved key, exact existence/type, signed-in bests, developer flag and real SQLite files FIRST.
        foreach (var key in CloudSaveData.Whitelist.keys)
            Preserve(key.key, new[] { "Selection", "Headwear", "RunId", "Ledger" }.Contains(key.kind) ? "string" : "int");
        Preserve(CloudSaveData.BestKey(A), "int"); Preserve(CloudSaveData.BestKey(B), "int"); Preserve(AdminMode.Key, "int");
        Preserve("OnlineUserId_v1"); Preserve("OnlineUsername_v1");
        var dbFiles = Directory.GetFiles(Application.persistentDataPath, "malolosrush_scores.db*");
        foreach (var file in dbFiles) File.Copy(file, folder + "/" + Path.GetFileName(file));
        Exception failure = null;
        try { RunCases(); }
        catch (Exception e) { failure = e; report.Add("FAIL " + e.Message); }
        finally
        {
            foreach (var go in objects) UnityEngine.Object.DestroyImmediate(go);
            foreach (var p in prefs.Values)
            {
                if (!p.exists) PlayerPrefs.DeleteKey(p.key);
                else if (p.kind == "string") PlayerPrefs.SetString(p.key, p.text);
                else PlayerPrefs.SetInt(p.key, p.number);
            }
            PlayerPrefs.Save();
            int mismatch = prefs.Values.Count(p => PlayerPrefs.HasKey(p.key) != p.exists || p.exists &&
                (p.kind == "string" ? PlayerPrefs.GetString(p.key) != p.text : PlayerPrefs.GetInt(p.key) != p.number));
            foreach (var file in dbFiles)
                if (!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(folder + "/" + Path.GetFileName(file))))
                    File.Copy(folder + "/" + Path.GetFileName(file), file, true);
            report.Add("Restoration: " + prefs.Count + " keys checked, " + mismatch + " mismatches; SQLite files backed up/preserved=" + dbFiles.Length + ". No network calls.");
            File.WriteAllLines(folder + "/results.txt", report);
            File.WriteAllLines("docs/CLOUD_SAVE_TEST_RESULTS_2026-11-05.txt", report);
            Debug.Log("CLOUD SAVE TESTS: " + (failure == null && mismatch == 0 ? "PASS" : "FAIL") + "; assertions=" + report.Count + "; backup/results=" + folder + "; restoration mismatches=" + mismatch);
            if (mismatch > 0) throw new Exception("Save restoration mismatch.");
        }
        if (failure != null) throw failure;
    }
}
#endif
