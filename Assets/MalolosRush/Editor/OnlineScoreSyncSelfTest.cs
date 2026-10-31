#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SQLite;
using UnityEditor;
using UnityEngine;

/// <summary>Isolated score-sync regressions. Fake transport and temporary SQLite, no Firebase writes.</summary>
public static class OnlineScoreSyncSelfTest
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static OnlineAccounts service;
    static OnlineAccounts.Runner remote;
    static int version, writes, conflicts;
    static bool deny;
    static void Set(string name, object value) => typeof(OnlineAccounts).GetField(name,Private).SetValue(service,value);
    static IEnumerator Sync() => (IEnumerator)typeof(OnlineAccounts).GetMethod("SyncRoutine",Private).Invoke(service,new object[]{0});
    static void Drain(IEnumerator operation)
    {
        var stack=new Stack<IEnumerator>(); stack.Push(operation);
        int budget=10000;
        while(stack.Count>0 && budget-->0)
        {
            var top=stack.Peek();
            if(!top.MoveNext()){stack.Pop();continue;}
            if(top.Current is IEnumerator nested)stack.Push(nested);
        }
        if(budget<=0)throw new Exception("Coroutine did not terminate");
    }
    static IEnumerator Transport(string url,string method,string body,Action<bool,string,string> done,bool form,bool getEtag,string match)
    {
        if(url.Contains("/runners/"))
        {
            if(method=="GET")
            {
                if(!getEtag)throw new Exception("Missing ETag request");
                done(true,JsonUtility.ToJson(remote),"\"v"+version+"\"");
            }
            else
            {
                writes++;
                if(deny){Set("lastResponseCode",401L);done(false,"denied",null);yield break;}
                if(conflicts-->0){version++;Set("lastResponseCode",412L);done(false,"conflict",null);yield break;}
                if(match!="\"v"+version+"\"")throw new Exception("Write used a stale ETag");
                var candidate=JsonUtility.FromJson<OnlineAccounts.Runner>(body);
                if(candidate.score<remote.score)throw new Exception("Score decreased");
                remote=candidate;version++;Set("lastResponseCode",200L);done(true,body,null);
            }
        }
        else done(true,"{\"test_sync_user\":"+JsonUtility.ToJson(remote)+"}",null);
        yield break;
    }
    [MenuItem("Tools/Malolos Rush/Test Online Score Sync")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before running isolated score checks.");
        var connectionField=typeof(ScoreDatabase).GetField("connection",BindingFlags.Static|BindingFlags.NonPublic);
        var originalConnection=connectionField.GetValue(null);
        var uploader=ScoreDatabase.Uploader;
        string[] keys={"OnlineUserId_v1","OnlineUsername_v1","LeaderboardLastName","OnlineBoardCache_v1","OnlineBest_test_sync_user","OnlineGuestId_v1"};
        var existed=keys.Select(PlayerPrefs.HasKey).ToArray();var values=keys.Select(k=>PlayerPrefs.GetString(k,"")).ToArray();
        int oldBest=PlayerPrefs.GetInt("OnlineBest_test_sync_user",0);
        bool entryChosen=PlayerAccount.EntryChosen;
        string path=Path.Combine(Application.temporaryCachePath,"score_sync_"+Guid.NewGuid().ToString("N")+".db");
        var root=new GameObject("IsolatedScoreSyncTest");
        SQLiteConnection db=null;
        try
        {
            db=new SQLiteConnection(path);db.CreateTable<ScoreEntry>();connectionField.SetValue(null,db);ScoreDatabase.Uploader=null;
            PlayerAccount.SetAccount("test_sync_user","TestRunner");
            service=root.AddComponent<OnlineAccounts>();
            Set("settings",new OnlineAccounts.Settings{firebaseApiKey="test",googleWebClientId="test",databaseUrl="https://test.firebaseio.com"});
            Set("idToken","test");Set("expiresAt",float.MaxValue);
            var cache=typeof(OnlineAccounts).GetField("cache",Private);cache.SetValue(service,Activator.CreateInstance(cache.FieldType,true));
            service.RequestOverrideForTests=Transport;
            remote=new OnlineAccounts.Runner{username="TestRunner",usernameKey="testrunner",score=100};version=1;writes=0;conflicts=0;deny=false;
            typeof(OnlineAccounts).GetProperty("Busy").SetValue(service,true);
            service.SyncNow();
            if(!(bool)typeof(OnlineAccounts).GetField("syncRequested",Private).GetValue(service))throw new Exception("Busy sync request was lost");
            ScoreDatabase.Save("TestRunner",1200,20,400);Drain(Sync());
            if(remote.score!=1200||ScoreDatabase.PendingCount("test_sync_user")!=0)throw new Exception("New best did not upload/acknowledge");
            ScoreDatabase.Save("TestRunner",2500,30,600);conflicts=1;int before=writes;Drain(Sync());
            if(remote.score!=2500||writes-before!=2)throw new Exception("ETag conflict was not retried");
            ScoreDatabase.Save("TestRunner",3000,40,800);deny=true;Drain(Sync());
            if(ScoreDatabase.PendingCount("test_sync_user")!=1||!service.Status.Contains("401"))throw new Exception("Rejected score lost or failure hidden");
            deny=false;Drain(Sync());
            if(remote.score!=3000||ScoreDatabase.PendingCount("test_sync_user")!=0)throw new Exception("Retry did not upload preserved score");
            Debug.Log("ONLINE SCORE SYNC: PASS busy request retained; best updates; conflict retry; rejected score preserved; retry acknowledged.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);db?.Close();connectionField.SetValue(null,originalConnection);ScoreDatabase.Uploader=uploader;
            for(int i=0;i<keys.Length;i++){if(existed[i])PlayerPrefs.SetString(keys[i],values[i]);else PlayerPrefs.DeleteKey(keys[i]);}
            if(existed[4])PlayerPrefs.SetInt("OnlineBest_test_sync_user",oldBest);
            PlayerAccount.EntryChosen=entryChosen;PlayerPrefs.Save();
            if(File.Exists(path))File.Delete(path);
        }
    }
}
#endif
