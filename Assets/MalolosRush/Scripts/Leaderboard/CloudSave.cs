using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>Offline-first UID profiles and one active cloud session. All writes are conditional and serialized.</summary>
public sealed class CloudSave : MonoBehaviour
{
    [Serializable] public sealed class LocalProfile
    {
        public CloudSaveData.Progress progress = new CloudSaveData.Progress();
        public CloudSaveData.Progress confirmedProgress = new CloudSaveData.Progress();
        public long confirmedRevision, generation, mutation;
        public string session;
        public bool dirty, verified, everActive, importedGuest, legacyLocal, requiresReactivation;
        // Durable write intent lets a lost HTTP acknowledgment be recognized on the next GET.
        public CloudSaveData.Snapshot inFlight;
        public bool inFlightActivation;
        public long inFlightMutation;
    }
    public enum Attention { None, NewAccount, AnotherDevice, InvalidData, RevisionConflict }
    static CloudSave instance;
    public static CloudSave Existing => instance;
    public static bool CanMutate => instance == null || (instance.ready && !instance.identityChanging);
    public static event Action Changed;
    public string Status { get; private set; } = "Saved on This Device — Offline";
    public Attention NeedsAttention { get; private set; }
    public bool IsSynced { get; private set; }
    public bool Working { get; private set; }
    public bool CanImportGuest => ready && uid.Length > 0 && !profile.importedGuest && !PlayerPrefs.HasKey(scope + "GuestAssociated");
    public LocalProfile Profile => profile;
    string scope, uid = "", device;
    LocalProfile profile;
    bool ready, identityChanging, initialized, requested = true, reactivate, createApproved;
    float nextPoll, nextAttempt, nextAutoTakeover;
    int epoch, failures;
#if UNITY_EDITOR
    // Explicit test transport only. Production cloud/save-profile automation is disabled in the Editor.
    public Func<string, string, string, string, Action<bool, string, string, long>, IEnumerator> TransportForTests;
    public Action<string> LocalKeyWrittenForTests;
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
#if !UNITY_EDITOR
        if (instance == null) new GameObject("CloudSave").AddComponent<CloudSave>();
#endif
    }
    void Awake()
    {
#if !UNITY_EDITOR
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this; DontDestroyOnLoad(gameObject);
        var config = Resources.Load<TextAsset>("OnlineServices");
        var settings = config != null ? JsonUtility.FromJson<OnlineAccounts.Settings>(config.text) : null;
        try { Initialize(PlayerAccount.UserId, (settings?.databaseUrl ?? "unconfigured") + "|" + (settings?.googleWebClientId ?? "")); }
        catch { Fail(Attention.InvalidData, "Cloud Save Needs Attention — local save preserved"); }
        RelicWallet.Changed += MarkDirty;
        UnityEngine.SceneManagement.SceneManager.activeSceneChanged += SceneChanged;
#endif
    }
    void OnDestroy()
    {
        RelicWallet.Changed -= MarkDirty;
        UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= SceneChanged;
        if (instance == this) instance = null;
    }
    void SceneChanged(UnityEngine.SceneManagement.Scene a, UnityEngine.SceneManagement.Scene b) { MarkDirty(); RequestSync(); }
    static string Hash(string value)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
    }
    string ProfileKey(string owner) => scope + "Profile_" + Hash(owner.Length == 0 ? "guest" : owner);
    void PutLocal(string key, string value)
    {
#if UNITY_EDITOR
        LocalKeyWrittenForTests?.Invoke(key);
#endif
        PlayerPrefs.SetString(key, value);
    }
    public void Initialize(string owner, string backend)
    {
        scope = "CloudSave_v1_" + Hash(backend) + "_";
        device = PlayerPrefs.GetString(scope + "Installation", "");
        if (!Guid.TryParseExact(device, "N", out _)) { device = Guid.NewGuid().ToString("N"); PutLocal(scope + "Installation", device); }
        uid = owner ?? "";
        string active = PlayerPrefs.GetString(scope + "Active", uid);
        // First install of this feature: assign existing raw values to the current identity exactly once.
        if (!PlayerPrefs.HasKey(scope + "Active"))
        {
            profile = new LocalProfile { progress = CloudSaveData.Capture(uid), dirty = uid.Length > 0, legacyLocal = uid.Length > 0 };
            Persist(); PutLocal(scope + "Active", uid); PlayerPrefs.Save();
        }
        else if (PlayerPrefs.HasKey(scope + "SwitchPending"))
        {
            // A crash between replacing global prefs and changing identity must never assign that cache
            // to the wrong UID. The outgoing profile was saved before the switch journal was written.
            profile = Load(uid);
            CloudSaveData.Apply(profile.progress, uid);
            PutLocal(scope + "Active", uid);
            PlayerPrefs.DeleteKey(scope + "SwitchPending"); PlayerPrefs.Save();
        }
        else
        {
            // Recover the active raw cache before replacing it after a process interruption/account switch.
            var previous = Load(active);
            var raw = CloudSaveData.Capture(active);
            if (!CloudSaveData.Equal(raw, previous.progress)) { previous.progress = raw; previous.dirty = true; previous.mutation++; Save(active, previous); }
            profile = active == uid ? previous : Load(uid);
            if (active != uid) CloudSaveData.Apply(profile.progress, uid);
            PutLocal(scope + "Active", uid); PlayerPrefs.Save();
        }
        ready = uid.Length == 0 || (profile.verified && !profile.requiresReactivation);
        NeedsAttention = profile.requiresReactivation && profile.inFlight == null ? Attention.AnotherDevice : Attention.None;
        initialized = true;
        SetStatus(NeedsAttention == Attention.AnotherDevice ? "Another Device Is Active — pending progress kept on this device"
            : ready ? "Saved on This Device — Offline" : "Syncing Progress...");
    }
    LocalProfile Load(string owner)
    {
        string key = ProfileKey(owner);
        if (!PlayerPrefs.HasKey(key)) return new LocalProfile();
        var saved = JsonUtility.FromJson<LocalProfile>(PlayerPrefs.GetString(key));
        if (saved == null || !CloudSaveData.ValidProgress(saved.progress) || saved.confirmedRevision < 0 || saved.generation < 0)
            throw new System.IO.InvalidDataException("Local cloud profile needs recovery.");
        // Unity serializes an inline null class as an empty object. It is not an outstanding write.
        if (saved.inFlight != null && string.IsNullOrEmpty(saved.inFlight.operationId)) saved.inFlight = null;
        if (!CloudSaveData.ValidProgress(saved.confirmedProgress)) throw new System.IO.InvalidDataException("Invalid confirmed save baseline.");
        return saved;
    }
    void Save(string owner, LocalProfile saved) { PutLocal(ProfileKey(owner), JsonUtility.ToJson(saved)); PlayerPrefs.Save(); }
    void Persist() => Save(uid, profile);
    void Archive()
    {
        // Immutable local recovery copy. It is never an automatic upload source or part of a cloud snapshot.
        PutLocal(scope + "Recovery_" + Hash(uid) + "_" + Guid.NewGuid().ToString("N"), JsonUtility.ToJson(profile));
        PlayerPrefs.Save();
    }
    public static void BeforeIdentityChange(string target)
    {
        if (instance != null) instance.SwitchProfile(target ?? "");
    }
    public void SwitchProfile(string target)
    {
        if (target == uid) return;
        if (!initialized) throw new System.IO.InvalidDataException("Recover the current local save before switching accounts.");
        CaptureChanges(); Persist();
        epoch++; StopAllCoroutines(); Working = false;
        // Durable pointer changes only after the outgoing profile is backed up.
        var incoming = Load(target);
        PutLocal(scope + "SwitchPending", target); PlayerPrefs.Save();
        CloudSaveData.Apply(incoming.progress, target);
        uid = target; profile = incoming;
        PutLocal(scope + "Active", uid); PlayerPrefs.Save();
        ready = uid.Length == 0 || (profile.verified && !profile.requiresReactivation);
        reactivate = createApproved = false;
        NeedsAttention = profile.requiresReactivation && profile.inFlight == null ? Attention.AnotherDevice : Attention.None;
        failures = 0; nextAttempt = 0; requested = true;
        SetStatus(NeedsAttention == Attention.AnotherDevice ? "Another Device Is Active — pending progress kept on this device"
            : ready ? "Saved on This Device — Offline" : "Syncing Progress...");
    }
    public static void AfterIdentityChange()
    {
        if (instance == null || !instance.initialized) return;
        PlayerPrefs.DeleteKey(instance.scope + "SwitchPending"); PlayerPrefs.Save();
        Changed?.Invoke();
    }
    public static void IdentityChanging(bool changing)
    {
        if (instance == null) return;
        if (instance.identityChanging == changing) return;
        instance.identityChanging = changing;
        if (changing) instance.CaptureChanges();
        else instance.RequestSync();
        Changed?.Invoke();
    }
    public static void ProgressChanged()
    {
        if (instance != null) instance.MarkDirty();
    }
    void MarkDirty()
    {
        if (!initialized) return;
        try { CaptureChanges(); requested = true; nextAttempt = Mathf.Max(nextAttempt, Time.realtimeSinceStartup + 2); }
        catch { Fail(Attention.InvalidData, "Cloud Save Needs Attention — local save preserved"); }
    }
    void CaptureChanges()
    {
        var progress = CloudSaveData.Capture(uid);
        if (CloudSaveData.Equal(progress, profile.progress)) return;
        PlayerPrefs.Save(); // local progression always precedes the durable cloud dirty state
        profile.progress = progress; profile.dirty = true; profile.mutation++; Persist(); IsSynced = false;
    }
    public void RequestSync() { requested = true; nextAttempt = 0; }
    static bool RunInProgress => GameManager.Instance != null && GameManager.Instance.isActiveAndEnabled
        && GameManager.Instance.HasRunStarted && !GameManager.Instance.HasFinalizedScore;
    void Update()
    {
#if UNITY_EDITOR
        if (TransportForTests == null) return;
#endif
        if (!initialized || Working || identityChanging || Time.realtimeSinceStartup < nextPoll) return;
        nextPoll = Time.realtimeSinceStartup + 2;
        try { CaptureChanges(); }
        catch { Fail(Attention.InvalidData, "Cloud Save Needs Attention — local save preserved"); return; }
        // Auto-sync: the two safe approvals no longer wait for a button. A brand-new account takes this device's progress, and a
        // switch to another device restores the cloud save (this device's unconfirmed changes go to the recovery archive).
        // Conflicts and invalid data still need the player. Takeovers are rate-limited so two open devices cannot ping-pong.
        if (uid.Length > 0 && !RunInProgress && !Working)
        {
            if (NeedsAttention == Attention.NewAccount) { ApproveInitialProgress(true); return; }
            if (NeedsAttention == Attention.AnotherDevice && Time.realtimeSinceStartup >= nextAutoTakeover)
            { nextAutoTakeover = Time.realtimeSinceStartup + 120f; ApproveReactivation(); return; }
        }
        if (uid.Length == 0 || RunInProgress || NeedsAttention != Attention.None) return;
        if (Application.internetReachability == NetworkReachability.NotReachable)
        { SetStatus("Saved on This Device — Offline"); return; }
        if (Time.realtimeSinceStartup < nextAttempt || (!requested && !profile.dirty)) return;
        if (OnlineAccounts.Instance.Busy) return;
        StartCoroutine(SafeSync());
    }
    IEnumerator SafeSync()
    {
        Working = true; requested = false;
        var stack = new System.Collections.Generic.Stack<IEnumerator>(); stack.Push(Synchronize());
        try
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek(); bool moved = false, error = false; object value = null;
                try { moved = top.MoveNext(); if (moved) value = top.Current; } catch (Exception e) { error = true; Debug.LogException(e); }
                if (error) { Fail(Attention.InvalidData, "Cloud Save Needs Attention — local save preserved"); yield break; }
                if (!moved) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                if (value is IEnumerator nested) stack.Push(nested); else yield return value;
            }
        }
        finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); Working = false; }
    }
    void OnApplicationPause(bool paused)
    {
        if (!initialized) return;
        MarkDirty(); RequestSync();
        if (paused && !Working && uid.Length > 0 && !RunInProgress && NeedsAttention == Attention.None && !identityChanging)
            StartCoroutine(SafeSync());
    }
    void OnApplicationFocus(bool focused) { if (focused && initialized) RequestSync(); }
    void OnApplicationQuit() { if (initialized) MarkDirty(); }
    void SetStatus(string value) { Status = value; Changed?.Invoke(); }
    void Fail(Attention attention, string message)
    {
        NeedsAttention = attention; IsSynced = false;
        if (profile != null && (attention == Attention.AnotherDevice || attention == Attention.RevisionConflict))
        { profile.requiresReactivation = true; Persist(); }
        if (attention != Attention.None) ready = false;
        SetStatus(message);
    }
    void RetryLater()
    {
        failures = Math.Min(failures + 1, 6);
        nextAttempt = Time.realtimeSinceStartup + Math.Min(300, 5 * (1 << failures)); requested = true;
        IsSynced = false; SetStatus("Saved on This Device — Offline / sync pending");
    }
    IEnumerator Request(string owner, string method, string body, string etag, Action<bool, string, string, long> done)
    {
#if UNITY_EDITOR
        if (TransportForTests != null) { yield return TransportForTests(owner, method, body, etag, done); yield break; }
        done(false, null, null, 0); yield break;
#else
        yield return OnlineAccounts.Instance.RequestSave(owner, method, body, etag, done);
#endif
    }
    /// <summary>One bounded operation. A 412 always causes a new GET and a new ownership/revision decision.</summary>
    public IEnumerator Synchronize()
    {
        int started = epoch; string owner = uid;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (owner.Length == 0 || started != epoch || identityChanging || RunInProgress) yield break;
            bool read = false; string body = null, etag = null;
            SetStatus("Syncing Progress...");
            yield return Request(owner, "GET", null, null, (ok, data, tag, code) => { read = ok; body = data; etag = tag; });
            if (started != epoch) yield break;
            if (!read || string.IsNullOrEmpty(etag)) { RetryLater(); yield break; }
            bool absent = body == "null";
            CloudSaveData.Snapshot remote = null;
            if (!absent && !CloudSaveData.TryDecode(body, out remote))
            { Fail(Attention.InvalidData, "Cloud Save Needs Attention — cloud data could not be restored"); yield break; }
            CaptureChanges();
            if (profile.inFlight != null && remote != null && remote.operationId == profile.inFlight.operationId)
            {
                Accept(remote, profile.inFlightActivation, profile.inFlightMutation);
                if (!profile.dirty) yield break;
            }
            bool owns = profile.verified && CloudSaveData.OwnsSession(remote, device, profile.session, profile.generation);
            if (profile.everActive && !owns && !reactivate)
            {
                Fail(Attention.AnotherDevice, "Another Device Is Active — pending progress kept on this device"); yield break;
            }
            if (owns && remote.revision != profile.confirmedRevision)
            {
                Fail(Attention.RevisionConflict, "Cloud Save Needs Attention — conflicting revision; local progress kept"); yield break;
            }
            bool activating = !owns;
            if (remote != null && profile.everActive && remote.revision < profile.confirmedRevision)
            {
                Fail(Attention.RevisionConflict, "Cloud Save Needs Attention — cloud revision moved backward; manual recovery required"); yield break;
            }
            if (activating && remote != null && !reactivate && !profile.everActive && HasUnconfirmedProgress(profile.progress, remote.progress))
            {
                Archive();
                Fail(Attention.RevisionConflict, "Cloud Save Needs Attention — unconfirmed local progress kept for recovery"); yield break;
            }
            if (absent && !createApproved)
            {
                Fail(Attention.NewAccount, "Cloud Save Needs Attention — choose initial progress in Settings"); yield break;
            }
            if (owns && !profile.dirty)
            { failures = 0; IsSynced = true; ready = true; SetStatus("Cloud Save Synced"); yield break; }
            var progress = remote == null ? CloudSaveData.Copy(profile.progress) : activating
                ? CloudSaveData.MergePermanent(remote.progress, profile.confirmedProgress)
                : CloudSaveData.MergePermanent(profile.progress, remote.progress);
            if (remote != null) CloudSaveData.Set(progress, "HighScore", Math.Max(CloudSaveData.Number(progress, "HighScore"), CloudSaveData.Number(profile.progress, "HighScore")));
            if (activating) Archive();
            var candidate = new CloudSaveData.Snapshot
            {
                revision = (remote?.revision ?? 0) + 1,
                lastConfirmedRevision = remote?.revision ?? 0,
                activeDevice = device,
                sessionId = activating ? Guid.NewGuid().ToString("N") : profile.session,
                sessionGeneration = activating ? (remote?.sessionGeneration ?? 0) + 1 : profile.generation,
                operationId = Guid.NewGuid().ToString("N"), updatedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), progress = progress
            };
            profile.inFlight = candidate; profile.inFlightActivation = activating; profile.inFlightMutation = profile.mutation;
            Persist();
            bool written = false; long status = 0;
            yield return Request(owner, "PUT", CloudSaveData.Encode(candidate), etag, (ok, data, tag, code) => { written = ok; status = code; });
            if (started != epoch) yield break;
            if (written)
            {
                // Capture any mutations that occurred while the request was in flight BEFORE acknowledging its counter.
                CaptureChanges(); Accept(candidate, activating, profile.inFlightMutation); yield break;
            }
            if (status != 412) { RetryLater(); yield break; }
            // Keep the rejected intent until the new read. It cannot clear any pending state.
        }
        RetryLater();
    }
    void Accept(CloudSaveData.Snapshot accepted, bool activation, long sentMutation)
    {
        if (activation)
        {
            // Account mutations were locked during restoration, so no live rewards can be overwritten here.
            CloudSaveData.Apply(accepted.progress, uid); profile.progress = CloudSaveData.Copy(accepted.progress);
            profile.session = accepted.sessionId; profile.generation = accepted.sessionGeneration;
            profile.verified = profile.everActive = true;
        }
        else
        {
            // Permanent flags also survive an accidental local deletion; live wallet/ledger mutations stay local.
            var retained = CloudSaveData.MergePermanent(profile.progress, accepted.progress);
            CloudSaveData.Apply(retained, uid); profile.progress = retained;
        }
        profile.confirmedRevision = accepted.revision;
        profile.confirmedProgress = CloudSaveData.Copy(accepted.progress);
        profile.requiresReactivation = false;
        profile.dirty = !activation && profile.mutation != sentMutation;
        profile.inFlight = null; Persist();
        ready = true; reactivate = createApproved = false; NeedsAttention = Attention.None; failures = 0;
        requested = profile.dirty; nextAttempt = Time.realtimeSinceStartup + 2;
        IsSynced = !profile.dirty;
        SetStatus(activation ? "Cloud Restore Complete" : profile.dirty ? "Syncing Progress..." : "Cloud Save Synced");
    }
    static bool HasUnconfirmedProgress(CloudSaveData.Progress local, CloudSaveData.Progress remote)
    {
        // Existing-account local data without an acknowledged baseline cannot safely supply paid
        // ownership alongside a different cloud wallet. Even OR-ing only ownership could undo a spend.
        foreach (var key in CloudSaveData.Whitelist.keys)
        {
            if (key.kind == "Wallet" && local.values.Exists(v => v.key == key.key)
                && CloudSaveData.Number(local, key.key) != CloudSaveData.Number(remote, key.key)) return true;
            if (key.kind == "Mask" && (CloudSaveData.Number(local, key.key) & ~CloudSaveData.Number(remote, key.key)) != 0) return true;
            if ((key.kind == "Flag" || key.kind == "Level")
                && CloudSaveData.Number(local, key.key) > CloudSaveData.Number(remote, key.key)) return true;
            if (key.kind == "Ledger" && CloudSaveData.Text(local, key.key).Length > 0
                && CloudSaveData.Text(local, key.key) != CloudSaveData.Text(remote, key.key)) return true;
        }
        return false;
    }
    public void ApproveInitialProgress(bool useLocalOrGuest)
    {
        if (NeedsAttention != Attention.NewAccount || Working) return;
        Archive();
        if (useLocalOrGuest && !profile.legacyLocal && !PlayerPrefs.HasKey(scope + "GuestAssociated"))
        {
            profile.progress = CloudSaveData.MergePermanent(Load("").progress, profile.progress);
            profile.importedGuest = true;
            PutLocal(scope + "GuestAssociated", uid);
            ClaimGuestScores();
        }
        else if (!useLocalOrGuest) profile.progress = new CloudSaveData.Progress();
        CloudSaveData.Apply(profile.progress, uid);
        profile.mutation++; profile.dirty = true; Persist();
        createApproved = true; NeedsAttention = Attention.None; RequestSync();
    }
    // 12 Nov (DON): when this phone's guest progress joins the Gmail account, its guest runs join too, so a 30k guest best reaches
    // the online board right away. Same approval moment as the progress import; it happens once per phone (GuestAssociated).
    void ClaimGuestScores()
    {
        try { ScoreDatabase.ClaimGuestRuns(uid); } catch (System.Exception e) { Debug.LogException(e); return; }
        OnlineAccounts.Instance.SyncNow();   // uploads once a username exists, then refreshes the board
    }
    public void ApproveReactivation()
    {
        if (Working || (NeedsAttention != Attention.AnotherDevice && NeedsAttention != Attention.RevisionConflict)) return;
        Archive(); reactivate = true; profile.verified = false; NeedsAttention = Attention.None; RequestSync();
    }
    public void ApproveGuestImport()
    {
        if (!CanImportGuest || Working) return;
        CaptureChanges(); Archive();
        var guest = Load("");
        profile.progress = CloudSaveData.MergePermanent(profile.progress, guest.progress);
        profile.importedGuest = true; profile.dirty = true; profile.mutation++;
        // Preserve the guest wallet in its isolated guest profile. Never transfer/add/max it here.
        PutLocal(scope + "GuestAssociated", uid);
        ClaimGuestScores();
        CloudSaveData.Apply(profile.progress, uid); Persist(); RequestSync();
        SetStatus("Guest unlocks imported — guest currency kept in the guest save");
    }
    public void Retry()
    {
        if (NeedsAttention == Attention.InvalidData) NeedsAttention = Attention.None;
        RequestSync();
    }
}
