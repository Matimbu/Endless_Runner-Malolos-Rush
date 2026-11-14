#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>Session/name recovery with fake transport; no phone or Firebase data is changed.</summary>
public static class NameSessionSelfTest
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static OnlineAccounts service;
    static int requests, writes, checks;
    static string reply, newName;
    static long status;
    static void Set(string key, object value) => typeof(OnlineAccounts).GetField(key, Private).SetValue(service, value);
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Debug.Log("NAME SESSION PASS: " + label); }
    static void Drain(IEnumerator operation)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(operation);
        while (stack.Count > 0)
        {
            var next = stack.Peek();
            if (!next.MoveNext()) { stack.Pop(); continue; }
            if (next.Current is IEnumerator nested) stack.Push(nested);
        }
    }
    static IEnumerator Transport(string url, string method, string body, Action<bool,string,string> done, bool form, bool getEtag, string ifMatch)
    {
        requests++;
        if (url.Contains("securetoken")) { Set("lastResponseCode", status); done(status == 200, reply, null); }
        else if (url.Contains("/runners/") && method == "GET")
            done(true, "{\"username\":\"OldRunner\",\"usernameKey\":\"oldrunner\",\"score\":123,\"coins\":3,\"distance\":100,\"playedAtUnix\":1790000000}", "\"v1\"");
        else { writes++; if (url.Contains("/runners/") && method == "PUT") newName = JsonUtility.FromJson<OnlineAccounts.Runner>(body).username; done(true, body, null); }
        yield break;
    }
    static void Reset(string token, long response, string body)
    {
        Set("idToken", ""); Set("refreshToken", token); Set("expiresAt", 0f);
        typeof(OnlineAccounts).GetProperty("RequiresSignIn").SetValue(service, false);
        typeof(OnlineAccounts).GetProperty("Busy").SetValue(service, false);
        status = response; reply = body; requests = writes = 0; newName = null;
    }
    static void Reserve()
    {
        bool called = false;
        Drain((IEnumerator)typeof(OnlineAccounts).GetMethod("ReserveName", Private).Invoke(service, new object[]{"NewRunner", (Action<bool>)(ok => called = true)}));
        Check(called, "Name request always completes its callback");
    }
    [MenuItem("Tools/Malolos Rush/Test Name Session Recovery")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play before isolated session checks.");
        string[] keys = {"OnlineUserId_v1", "OnlineUsername_v1", "LeaderboardLastName"};
        var existed = new bool[keys.Length]; var values = new string[keys.Length];
        for (int i=0;i<keys.Length;i++) { existed[i]=PlayerPrefs.HasKey(keys[i]); values[i]=PlayerPrefs.GetString(keys[i], ""); }
        var instanceField = typeof(OnlineAccounts).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        var oldInstance = instanceField.GetValue(null);
        var root = new GameObject("IsolatedNameSessionTest"); root.SetActive(false);
        GameObject popup = null; checks = 0;
        try
        {
            PlayerPrefs.SetString(keys[0], "test_name_user"); PlayerPrefs.SetString(keys[1], "OldRunner"); PlayerPrefs.SetString(keys[2], "OldRunner");
            service = root.AddComponent<OnlineAccounts>(); instanceField.SetValue(null, service);
            Set("settings", new OnlineAccounts.Settings { firebaseApiKey="test", googleWebClientId="test", databaseUrl="https://test.firebaseio.com" });
            service.RequestOverrideForTests = Transport;
            Reset("", 200, ""); Reserve();
            Check(service.RequiresSignIn && requests==0 && PlayerAccount.Username=="OldRunner", "Missing secure session requests reauthentication without changing identity");
            Reset("expired", 400, "{\"error\":{\"message\":\"TOKEN_EXPIRED\"}}"); Reserve();
            Check(service.RequiresSignIn && writes==0 && PlayerAccount.Username=="OldRunner", "Revoked session cannot write a username or change the old name");
            Reset("invalid", 400, "{\"error\":{\"message\":\"INVALID_REFRESH_TOKEN\"}}"); Reserve();
            Check(service.RequiresSignIn && writes==0, "Invalid refresh token exposes sign-in recovery");
            Reset("retryable", 503, "service unavailable"); Reserve();
            Check(!service.RequiresSignIn && service.Status.Contains("503") && writes==0, "Temporary service failure remains retryable without forced sign-in");
            Reset("wrong-user", 200, "{\"user_id\":\"other_user\",\"id_token\":\"token\"}"); Reserve();
            Check(service.RequiresSignIn && writes==0 && PlayerAccount.UserId=="test_name_user", "Refresh for another UID cannot rename the current account");
            Reset("valid", 200, "{\"user_id\":\"test_name_user\",\"id_token\":\"fresh\",\"refresh_token\":\"rotated\"}"); Reserve();
            Check(!service.RequiresSignIn && newName=="NewRunner" && PlayerAccount.Username=="NewRunner", "Valid refresh permits the reserved-name save");
            Check((string)typeof(OnlineAccounts).GetField("refreshToken", Private).GetValue(service)=="rotated", "Rotated refresh token is retained");
            typeof(OnlineAccounts).GetProperty("RequiresSignIn").SetValue(service, true);
            AccountGate.Show(); var gate=UnityEngine.Object.FindFirstObjectByType<AccountGate>(); popup=gate.gameObject;
            var input=(TMP_InputField)typeof(AccountGate).GetField("username", Private).GetValue(gate);
            var caption=(TMP_Text)typeof(AccountGate).GetField("saveCaption", Private).GetValue(gate);
            input.text="DraftName";
            var hint=(TMP_Text)typeof(AccountGate).GetField("message", Private).GetValue(gate);
            Check(caption.text=="SAVE", "Expired-session popup keeps SAVE instead of a SIGN IN AGAIN button");
            typeof(AccountGate).GetMethod("Save", Private).Invoke(gate, null);
            Check(hint.text.Contains("Settings"), "SAVE with an expired session points to Settings below the button");
            Check(input.text=="DraftName" && PlayerAccount.Username=="NewRunner", "SAVE with an expired session keeps the draft, shows the Settings hint and does not rename");
            typeof(OnlineAccounts).GetProperty("RequiresSignIn").SetValue(service, false);
            typeof(AccountGate).GetMethod("Refresh", Private).Invoke(gate, null);
            Check(caption.text=="SAVE" && input.text=="DraftName", "After signing in again from Settings, SAVE works with the draft intact");
            Debug.Log("NAME SESSION SELF TEST: " + checks + " PASSED (fake transport, no backend writes).");
        }
        finally
        {
            if (popup!=null) UnityEngine.Object.DestroyImmediate(popup);
            UnityEngine.Object.DestroyImmediate(root); instanceField.SetValue(null, oldInstance);
            for(int i=0;i<keys.Length;i++) { if(existed[i])PlayerPrefs.SetString(keys[i], values[i]);else PlayerPrefs.DeleteKey(keys[i]); }
            PlayerPrefs.Save();
        }
    }
}
#endif
