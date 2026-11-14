using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;

/// <summary>Firebase REST + native Android Google identity. No Firebase Unity SDK is needed.</summary>
public sealed class OnlineAccounts : MonoBehaviour
{
    [Serializable] public sealed class Settings { public string firebaseApiKey, databaseUrl, googleWebClientId; }
    [Serializable] public sealed class Runner
    {
        public string username, usernameKey;
        public int score, coins, distance;
        public long playedAtUnix;
        [NonSerialized] public string uid;
    }
    [Serializable] sealed class Cache { public List<Runner> rows = new List<Runner>(); public long fetchedAt; }
    [Serializable] sealed class GoogleExchange
    {
        public string postBody, requestUri = "http://localhost";
        public bool returnSecureToken = true, returnIdpCredential = true;
    }
    [Serializable] sealed class AuthReply { public string idToken, refreshToken, localId; }
    [Serializable] sealed class RefreshReply { public string id_token, refresh_token, user_id; }
    [Serializable] sealed class AuthFailure { public AuthError error; }
    [Serializable] sealed class AuthError { public string message; }
    [Serializable] sealed class LookupRequest { public string idToken; }
    [Serializable] sealed class LookupReply { public User[] users; }
    [Serializable] sealed class User { public string localId, email; public bool emailVerified; }
    static OnlineAccounts instance;
    public static OnlineAccounts Existing => instance;
    public static OnlineAccounts Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("OnlineAccounts").AddComponent<OnlineAccounts>();
            return instance;
        }
    }
    Settings settings;
    Cache cache;
    string idToken = "", refreshToken = "";
    float expiresAt;
    bool waitingForGoogle, syncRequested;
    long lastResponseCode;
    bool boardFetched;
#if UNITY_EDITOR
    public Func<string,string,string,Action<bool,string,string>,bool,bool,string,IEnumerator> RequestOverrideForTests;
#endif
    Coroutine googleTimeout;
    public bool Busy { get; private set; }
    public bool RequiresSignIn { get; private set; }
    string sessionError;
    public string Status { get; private set; } = "Play offline, or sign in to sync your best score.";
    public bool Configured => settings != null && !string.IsNullOrWhiteSpace(settings.firebaseApiKey)
        && !string.IsNullOrWhiteSpace(settings.googleWebClientId) && Uri.TryCreate(settings.databaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == "https" && (uri.Host.EndsWith(".firebaseio.com") || uri.Host.EndsWith(".firebasedatabase.app"));
    public IReadOnlyList<Runner> CachedBoard => cache.rows;
    public bool HasCachedBoard => cache.fetchedAt > 0;
    public DateTime CachedAt => DateTimeOffset.FromUnixTimeSeconds(cache.fetchedAt).LocalDateTime;
    public event Action Changed;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this; DontDestroyOnLoad(gameObject);
        var asset = Resources.Load<TextAsset>("OnlineServices");
        try { settings = asset != null ? JsonUtility.FromJson<Settings>(asset.text) : new Settings(); }
        catch { settings = new Settings(); }
        // Tokens, user IDs and cached board data belong to a single Firebase backend.
        if (Configured)
        {
            string backend = settings.databaseUrl.TrimEnd('/') + "|" + settings.googleWebClientId;
            string previous = PlayerPrefs.GetString("OnlineBackend_v1", "");
            if (previous != backend)
            {
                PlayerPrefs.DeleteKey("OnlineBoardCache_v1");
                SecureToken("saveRefreshToken", "");
                if (!PlayerAccount.IsGuest)
                {
                    string localName = PlayerAccount.Username;
                    PlayerAccount.PlayGuest(localName);
                    Status = "Online service updated. Sign in with Google to connect.";
                }
                PlayerPrefs.SetString("OnlineBackend_v1", backend);
                PlayerPrefs.Save();
            }
        }
        try { cache = JsonUtility.FromJson<Cache>(PlayerPrefs.GetString("OnlineBoardCache_v1", "{}")); }
        catch { cache = null; }
        if (cache == null) cache = new Cache();
        if (cache.rows == null) cache.rows = new List<Runner>();
        refreshToken = SecureToken("loadRefreshToken");
        RequiresSignIn = !PlayerAccount.IsGuest && string.IsNullOrEmpty(refreshToken);
        StartCoroutine(RetryLoop());
    }
    void OnDestroy() { if (instance == this) instance = null; }
    void Notify(string message) { if (!Busy) CloudSave.IdentityChanging(false); Status = message; Changed?.Invoke(); }
    static bool HasNetwork => Application.internetReachability != NetworkReachability.NotReachable;
    IEnumerator RetryLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(30);
            if (!Busy && Configured && HasNetwork && PlayerAccount.EntryChosen && !PlayerAccount.IsGuest)
                yield return Guarded(SyncRoutine());
        }
    }
    public void SyncNow()
    {
        if (PlayerAccount.IsGuest) return;
        syncRequested = true;
        if (!HasNetwork) Notify("Offline — scores are saved on this phone and will retry automatically.");
    }
    void Update()
    {
        if (fetchRequested && !Busy && Configured && HasNetwork) { fetchRequested = false; StartCoroutine(Guarded(FetchBoardOnly())); return; }
        if (!syncRequested || Busy || !Configured || !HasNetwork || PlayerAccount.IsGuest || string.IsNullOrEmpty(PlayerAccount.Username)) return;
        syncRequested = false;
        StartCoroutine(Guarded(SyncRoutine()));
    }
    void OnApplicationPause(bool paused) { if (!paused && PlayerAccount.EntryChosen) SyncNow(); }

    public void SignInWithGoogle()
    {
        if (Busy) return;
        if (!Configured) { Notify("Online setup is pending. You can still play as a guest."); return; }
        if (!HasNetwork) { Notify("Connect to the internet for Google sign-in. Guest play works offline."); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
        CloudSave.IdentityChanging(true);
        Busy = waitingForGoogle = true;
        Notify("Choose your Google account…");
        try
        {
            using (var bridge = new AndroidJavaClass("com.malolosrush.identity.GoogleIdentity"))
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                bridge.CallStatic("signIn", activity, settings.googleWebClientId, gameObject.name);
            googleTimeout = StartCoroutine(GoogleTimeout());
        }
        catch (Exception) { Busy = waitingForGoogle = false; Notify("Google sign-in could not start. Check the Android plugin setup."); }
#else
        Notify("Google account selection runs in the Android build. Use Play as Guest in the Editor.");
#endif
    }
    IEnumerator GoogleTimeout()
    {
        yield return new WaitForSecondsRealtime(120);
        if (!waitingForGoogle) yield break;
        CancelWork(); Notify("Google sign-in timed out. Try again or play as a guest.");
    }
    [Preserve] public void OnGoogleToken(string token)
    {
        if (!waitingForGoogle) return;
        waitingForGoogle = false;
        if (googleTimeout != null) StopCoroutine(googleTimeout);
        StartCoroutine(Guarded(ExchangeGoogle(token)));
    }
    [Preserve] public void OnGoogleError(string ignored)
    {
        if (!waitingForGoogle) return;
        waitingForGoogle = Busy = false;
        if (googleTimeout != null) StopCoroutine(googleTimeout);
        Notify("Google sign-in was cancelled or unavailable. Try again; check Google Play Services and app credentials if it repeats.");
    }
    IEnumerator ExchangeGoogle(string googleToken)
    {
        var payload = new GoogleExchange { postBody = "id_token=" + Uri.EscapeDataString(googleToken) + "&providerId=google.com" };
        string reply = null;
        yield return Request(AuthUrl("signInWithIdp"), "POST", JsonUtility.ToJson(payload), (ok, body, tag) => { if (ok) reply = body; });
        if (reply == null) { Busy = false; Notify("Sign-in failed. Check your connection and Firebase/Google configuration."); yield break; }
        var auth = JsonUtility.FromJson<AuthReply>(reply);
        if (auth == null || string.IsNullOrEmpty(auth.localId) || string.IsNullOrEmpty(auth.idToken))
        { Busy = false; Notify("Google sign-in returned an incomplete session. Please retry."); yield break; }
        bool verified = false;
        yield return Request(AuthUrl("lookup"), "POST", JsonUtility.ToJson(new LookupRequest { idToken = auth.idToken }), (ok, body, tag) =>
        {
            if (!ok) return;
            var users = JsonUtility.FromJson<LookupReply>(body)?.users;
            verified = users != null && users.Length == 1 && users[0].localId == auth.localId && users[0].emailVerified
                && (users[0].email ?? "").EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase);
        });
        if (!verified) { Busy = false; Notify("Please choose a verified Gmail Google account (@gmail.com)."); yield break; }
        idToken = auth.idToken; refreshToken = auth.refreshToken; expiresAt = Time.realtimeSinceStartup + 3300;
        RequiresSignIn = false; sessionError = null;
        SecureToken("saveRefreshToken", refreshToken);
        PlayerAccount.SetAccount(auth.localId, "");
        Runner profile = null;
        bool loaded = false;
        yield return Request(DbUrl("runners/" + auth.localId), "GET", null, (ok, body, tag) =>
        { loaded = ok; if (ok && body != "null") profile = JsonUtility.FromJson<Runner>(body); });
        if (profile != null)
        {
            PlayerAccount.SetAccount(auth.localId, profile.username);
            PlayerPrefs.SetInt("OnlineBest_" + auth.localId, Mathf.Max(PlayerPrefs.GetInt("OnlineBest_" + auth.localId, 0), profile.score));
            PlayerPrefs.Save();
        }
        Busy = false;
        if (profile != null) SyncNow();   // 12 Nov: upload this phone's best and refresh the board right after sign-in
        Notify(!loaded ? "Signed in. Profile could not load; reconnect and retry before choosing a name."
            : profile == null ? "Signed in! Choose a unique username (3–12 letters, numbers or _)." : "Signed in as " + profile.username + ".");
    }
    public void CancelWork()
    {
        StopAllCoroutines(); syncRequested = fetchRequested = false; Busy = waitingForGoogle = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        try { using (var bridge = new AndroidJavaClass("com.malolosrush.identity.GoogleIdentity")) bridge.CallStatic("cancel"); } catch { }
#endif
        CloudSave.IdentityChanging(false);
        StartCoroutine(RetryLoop());
    }
    public void PlayGuest(string name)
    {
        CancelWork(); idToken = refreshToken = ""; SecureToken("saveRefreshToken", "");
        RequiresSignIn = false; sessionError = null;
        PlayerAccount.PlayGuest(name); Notify("Guest — scores stay on this phone.");
    }
    public void ContinueAccount()
    {
        PlayerAccount.EntryChosen = true;
        SyncNow();
    }
    public void ChangeUsername(string name, Action<bool> done)
    {
        name = (name ?? "").Trim();
        if (!PlayerAccount.ValidUsername(name)) { Notify("Use 3–12 letters, numbers or underscores."); done?.Invoke(false); return; }
        if (PlayerAccount.IsGuest) { ScoreDatabase.LastName = name; done?.Invoke(true); return; }
        if (Busy) { Notify("Sync is in progress. Please try saving again in a moment."); done?.Invoke(false); return; }
        if (!Configured || !HasNetwork) { Notify("Connect to the internet to reserve or change your username."); done?.Invoke(false); return; }
        StartCoroutine(Guarded(ReserveName(name, done)));
    }
    IEnumerator EnsureToken()
    {
        if (idToken.Length > 0 && Time.realtimeSinceStartup < expiresAt) yield break;
        idToken = ""; sessionError = null;
        string uid = PlayerAccount.UserId;
        if (string.IsNullOrEmpty(refreshToken)) refreshToken = SecureToken("loadRefreshToken");
        if (string.IsNullOrEmpty(refreshToken))
        {
            RequiresSignIn = true;
            sessionError = "Your session expired. Sign in again from Settings, then save your name.";
            Notify(sessionError); yield break;
        }
        var form = "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refreshToken);
        yield return Request("https://securetoken.googleapis.com/v1/token?key=" + Uri.EscapeDataString(settings.firebaseApiKey), "POST", form,
            (ok, body, tag) =>
            {
                if (!ok)
                {
                    string code = null;
                    try { code = JsonUtility.FromJson<AuthFailure>(body)?.error?.message; } catch { }
                    RequiresSignIn = code == "TOKEN_EXPIRED" || code == "INVALID_REFRESH_TOKEN"
                        || code == "USER_DISABLED" || code == "USER_NOT_FOUND";
                    sessionError = RequiresSignIn ? "Your session expired. Sign in again from Settings, then save your name."
                        : "Could not refresh your session (HTTP " + lastResponseCode + "). Check your connection and retry.";
                    return;
                }
                var auth = JsonUtility.FromJson<RefreshReply>(body);
                if (PlayerAccount.UserId != uid) { sessionError = "Account changed. Please try again."; return; }
                if (auth == null || auth.user_id != uid || string.IsNullOrEmpty(auth.id_token))
                {
                    RequiresSignIn = true;
                    sessionError = "Your session could not be restored. Sign in again from Settings.";
                    return;
                }
                RequiresSignIn = false;
                idToken = auth.id_token;
                if (!string.IsNullOrEmpty(auth.refresh_token)) refreshToken = auth.refresh_token;
                expiresAt = Time.realtimeSinceStartup + 3300; SecureToken("saveRefreshToken", refreshToken);
            }, form: true);
    }
    IEnumerator ReserveName(string name, Action<bool> done)
    {
        Busy = true; yield return EnsureToken();
        if (idToken.Length == 0) { Busy = false; Notify(sessionError ?? "Could not restore your session. Try Google sign-in again."); done?.Invoke(false); yield break; }
        string uid = PlayerAccount.UserId, key = PlayerAccount.UsernameKey(name);
        Runner profile = null; string etag = null; bool read = false;
        yield return Request(DbUrl("runners/" + uid), "GET", null, (ok, body, tag) =>
        { read = ok; etag = tag; if (ok && body != "null") profile = JsonUtility.FromJson<Runner>(body); }, getEtag: true);
        if (!read) { Busy = false; Notify("Could not load your profile. Your username has not changed."); done?.Invoke(false); yield break; }
        bool claimed = false;
        yield return Request(DbUrl("usernames/" + key), "PUT", "\"" + uid + "\"",
            (ok, body, tag) => claimed = ok);
        if (!claimed) { Busy = false; Notify("That username is taken, or the connection failed. Try another name."); done?.Invoke(false); yield break; }
        string previousKey = profile?.usernameKey;
        if (profile == null) profile = new Runner();
        profile.username = name; profile.usernameKey = key;
        bool saved = false;
        yield return Request(DbUrl("runners/" + uid), "PUT", JsonUtility.ToJson(profile), (ok, body, tag) => saved = ok, ifMatch: etag);
        if (saved)
        {
            PlayerAccount.SetAccount(uid, name);
            if (!string.IsNullOrEmpty(previousKey) && previousKey != key)
                yield return Request(DbUrl("usernames/" + previousKey), "DELETE", null, (ok, body, tag) => { });
        }
        Busy = false;
        if (saved) SyncNow();   // 12 Nov: a new username can upload waiting scores immediately
        Notify(saved ? "Username saved: " + name : "Could not save your username. Please retry.");
        done?.Invoke(saved);
    }
    public void ImportGuestRuns()
    {
        if (PlayerAccount.IsGuest || Busy || string.IsNullOrEmpty(PlayerAccount.Username)) return;
        ScoreDatabase.ClaimGuestRuns(PlayerAccount.UserId);
        Notify("Guest scores added to this account locally. They will sync when connected."); SyncNow();
    }
    IEnumerator SyncRoutine(int attempt = 0)
    {
        Busy = true;
        // The top-5 board is a public read, so download it first: it must not depend on the token or profile steps below.
        yield return FetchBoardRoutine();
        yield return EnsureToken();
        if (idToken.Length == 0) { Busy = false; Notify(sessionError ?? "Scores saved locally. Sign in with Google again to sync."); yield break; }
        string uid = PlayerAccount.UserId;
        Runner remote = null; string etag = null; bool read = false; long readStatus = 0;
        yield return Request(DbUrl("runners/" + uid), "GET", null, (ok, body, tag) =>
        { read = ok; readStatus = lastResponseCode; etag = tag; if (ok && body != "null") remote = JsonUtility.FromJson<Runner>(body); }, getEtag: true);
        if (!read || remote == null)
        { Busy = false; Notify(read ? "Choose a username before uploading scores." : "Profile sync failed (HTTP " + readStatus + "). Scores stay saved on this phone."); yield break; }
        PlayerAccount.SetAccount(uid, remote.username);
        PlayerPrefs.SetInt("OnlineBest_" + uid, Mathf.Max(PlayerPrefs.GetInt("OnlineBest_" + uid, 0), remote.score)); PlayerPrefs.Save();
        var best = ScoreDatabase.PendingBest(uid);
        bool accepted = true;
        long writeStatus = 200;
        if (best != null && best.Score > remote.score)
        {
            remote.score = best.Score; remote.coins = best.Coins; remote.distance = best.Distance; remote.playedAtUnix = best.PlayedAtUnix;
            accepted = false;
            yield return Request(DbUrl("runners/" + uid), "PUT", JsonUtility.ToJson(remote), (ok, body, tag) => { accepted = ok; writeStatus = lastResponseCode; }, ifMatch: etag);
            if (!accepted && writeStatus == 412 && attempt < 2) { yield return SyncRoutine(attempt + 1); yield break; }
        }
        if (accepted)
        {
            ScoreDatabase.MarkUploaded(uid, remote.score);
            PlayerPrefs.SetInt("OnlineBest_" + uid, Mathf.Max(PlayerPrefs.GetInt("OnlineBest_" + uid, 0), remote.score)); PlayerPrefs.Save();
        }
        yield return FetchBoardRoutine();
        Busy = false;
        Notify(accepted ? (boardFetched ? "High scores synced." : "Score uploaded. Leaderboard refresh pending.")
            : "Score upload failed (HTTP " + writeStatus + "). Your score is saved on this phone and will retry.");
    }
    public void FetchBoard()
    {
        // 12 Nov (tester: "says sync but doesn't refresh"): while a cloud save holds Busy this request used to be dropped.
        // Now it is queued and Update runs it as soon as the connection is free.
        if (!Configured || !HasNetwork) return;
        if (Busy) { fetchRequested = true; return; }
        StartCoroutine(Guarded(FetchBoardOnly()));
    }
    bool fetchRequested;
    IEnumerator FetchBoardOnly() { Busy = true; yield return FetchBoardRoutine(); Busy = false; Changed?.Invoke(); }
    IEnumerator FetchBoardRoutine()
    {
        boardFetched = false;
        // 12 Nov (DON): a longer, scrollable board. Ask for BoardSize; if the deployed rules still cap the query at 5, the server
        // refuses (401/403) and we fall back to the old Top 5 so the board never breaks.
        string body = null; bool ok = false;
        foreach (int size in new[] { BoardSize, 5 })
        {
            var url = settings.databaseUrl.TrimEnd('/') + "/runners.json?orderBy=%22score%22&limitToLast=" + size;
            yield return Request(url, "GET", null, (good, text, tag) => { ok = good; body = text; });
            if (ok || (lastResponseCode != 401 && lastResponseCode != 403)) break;
        }
        {
            if (!ok) { Notify("Leaderboard could not load (HTTP " + lastResponseCode + "). Check the Firebase rules are deployed."); yield break; }
            boardFetched = true;
            cache.rows = ParseBoard(body);
            cache.fetchedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.SetString("OnlineBoardCache_v1", JsonUtility.ToJson(cache)); PlayerPrefs.Save();
        }
    }
    public const int BoardSize = 50;
    // Server rules restrict profiles to flat fields and usernames to ASCII, so nested objects are invalid.
    public static List<Runner> ParseBoard(string json)
    {
        var rows = new List<Runner>();
        foreach (Match match in Regex.Matches(json ?? "", "\"(?<uid>[A-Za-z0-9_-]+)\"\\s*:\\s*(?<profile>\\{[^{}]*\\})"))
        {
            var row = JsonUtility.FromJson<Runner>(match.Groups["profile"].Value);
            if (row == null || !PlayerAccount.ValidUsername(row.username) || row.score <= 0) continue;
            row.uid = match.Groups["uid"].Value; rows.Add(row);
        }
        return rows.OrderByDescending(r => r.score).ThenBy(r => r.uid, StringComparer.Ordinal).Take(BoardSize).ToList();
    }
    // Cloud saves share the existing token refresh and authenticated ETag request pipeline.
    // Busy serializes them with leaderboard/profile requests; UID is checked again after token refresh.
    public IEnumerator RequestSave(string uid, string method, string body, string etag, Action<bool, string, string, long> done)
    {
        if (Busy || !Configured || !HasNetwork || PlayerAccount.IsGuest || PlayerAccount.UserId != uid
            || (method != "GET" && method != "PUT") || (method == "PUT" && string.IsNullOrEmpty(etag)))
        { done(false, null, null, 0); yield break; }
        Busy = true;
        try
        {
            yield return EnsureToken();
            if (idToken.Length == 0 || PlayerAccount.UserId != uid) { done(false, null, null, 401); yield break; }
            yield return Request(DbUrl("saves/" + uid), method, body,
                (ok, data, tag) => done(ok, data, tag, lastResponseCode), getEtag: method == "GET", ifMatch: etag);
        }
        finally { Busy = false; Changed?.Invoke(); }   // 12 Nov: let an open leaderboard redraw (spinner off, queued refresh)
    }
    string AuthUrl(string operation) => "https://identitytoolkit.googleapis.com/v1/accounts:" + operation + "?key=" + Uri.EscapeDataString(settings.firebaseApiKey);
    string DbUrl(string path) => settings.databaseUrl.TrimEnd('/') + "/" + path + ".json?auth=" + Uri.EscapeDataString(idToken);
    // Flatten nested operations so a malformed reply/local-storage failure cannot strand the UI in Busy.
    IEnumerator Guarded(IEnumerator operation)
    {
        var operations = new Stack<IEnumerator>(); operations.Push(operation);
        try
        {
            while (operations.Count > 0)
            {
                var next = operations.Peek(); bool moved = false; bool failed = false; object value = null;
                try { moved = next.MoveNext(); if (moved) value = next.Current; }
                catch (Exception e) { failed = true; Debug.LogException(e); }
                if (failed) { Notify("Online operation interrupted. Scores stay saved on this phone; please retry."); yield break; }
                if (!moved) { (operations.Pop() as IDisposable)?.Dispose(); continue; }
                if (value is IEnumerator nested) operations.Push(nested);
                else yield return value;
            }
        }
        finally
        {
            while (operations.Count > 0) (operations.Pop() as IDisposable)?.Dispose();
            Busy = false;
            CloudSave.IdentityChanging(false);
        }
    }
    IEnumerator Request(string url, string method, string body, Action<bool, string, string> done,
        bool form = false, bool getEtag = false, string ifMatch = null)
    {
#if UNITY_EDITOR
        if (RequestOverrideForTests != null)
        {
            yield return RequestOverrideForTests(url, method, body, done, form, getEtag, ifMatch);
            yield break;
        }
#endif
        using (var request = new UnityWebRequest(url, method))
        {
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 15;
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", form ? "application/x-www-form-urlencoded" : "application/json");
            }
            if (getEtag) request.SetRequestHeader("X-Firebase-ETag", "true");
            if (ifMatch != null) request.SetRequestHeader("if-match", ifMatch);
            yield return request.SendWebRequest();
            lastResponseCode = request.responseCode;
            // Never log request URLs or response bodies: both may contain credentials.
            done(request.result == UnityWebRequest.Result.Success, request.downloadHandler.text, request.GetResponseHeader("ETag"));
        }
    }
    static string SecureToken(string method, string value = null)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var bridge = new AndroidJavaClass("com.malolosrush.identity.GoogleIdentity"))
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (value == null) return bridge.CallStatic<string>(method, activity) ?? "";
                bridge.CallStatic(method, activity, value);
            }
        }
        catch (Exception) { Debug.LogWarning("[Accounts] Secure session storage unavailable; Google sign-in may be needed after restart."); }
#endif
        return "";
    }
}
