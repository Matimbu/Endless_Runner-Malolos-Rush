#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>Temporary UI objects only; exact identity-key backup/restore, no Play mode, requests or scene saves.</summary>
public static class CloudSavePresentationSelfTest
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    [MenuItem("Tools/Malolos Rush/Cloud Save Settings Layout Check")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || CloudSave.Existing != null) throw new Exception("Stop Play first.");
        const string output = "Library/CloudSaveTests/UI";
        Directory.CreateDirectory(output);
        var saved = new JObject();
        foreach (var k in new[] { "OnlineUserId_v1", "OnlineUsername_v1" })
            saved[k] = new JObject { ["exists"] = PlayerPrefs.HasKey(k), ["text"] = PlayerPrefs.GetString(k, "") };
        File.WriteAllText(output + "/identity-backup.json", saved.ToString());
        var singleton = typeof(CloudSave).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static);
        var serviceGo = new GameObject("IsolatedCloudStatus") { hideFlags = HideFlags.HideAndDontSave };
        var cloud = serviceGo.AddComponent<CloudSave>();
        var results = new List<string>();
        try
        {
            PlayerPrefs.SetString("OnlineUserId_v1", "cloud_ui_test"); PlayerPrefs.SetString("OnlineUsername_v1", "Runner");
            typeof(CloudSave).GetField("uid", Private).SetValue(cloud, "cloud_ui_test");
            typeof(CloudSave).GetField("scope", Private).SetValue(cloud, "CloudSave_UI_TEST_");
            typeof(CloudSave).GetField("profile", Private).SetValue(cloud, new CloudSave.LocalProfile());
            singleton.SetValue(null, cloud);
            foreach (var shape in new[] { new Vector2Int(760, 1350), new Vector2Int(760, 1647), new Vector2Int(1200, 1600) })
                foreach (var state in new[] { CloudSave.Attention.NewAccount, CloudSave.Attention.AnotherDevice, CloudSave.Attention.None })
                {
                    typeof(CloudSave).GetProperty("NeedsAttention").SetValue(cloud, state);
                    typeof(CloudSave).GetProperty("Status").SetValue(cloud, state == CloudSave.Attention.NewAccount
                        ? "Cloud Save Needs Attention — choose initial progress in Settings" : state == CloudSave.Attention.AnotherDevice
                        ? "Another Device Is Active — pending progress kept on this device" : "Cloud Save Synced");
                    typeof(CloudSave).GetProperty("IsSynced").SetValue(cloud, state == CloudSave.Attention.None);
                    typeof(CloudSave).GetField("ready", Private).SetValue(cloud, state == CloudSave.Attention.None);
                    Capture(output, shape.x, shape.y, state.ToString(), results);
                }
        }
        finally
        {
            singleton.SetValue(null, null); UnityEngine.Object.DestroyImmediate(serviceGo);
            foreach (var p in saved.Properties())
                if ((bool)p.Value["exists"]) PlayerPrefs.SetString(p.Name, (string)p.Value["text"]); else PlayerPrefs.DeleteKey(p.Name);
            PlayerPrefs.Save();
            results.Add("Identity keys restored with original existence. No scene saved.");
            File.WriteAllLines(output + "/results.txt", results);
        }
        Debug.Log("CLOUD SAVE UI: " + results.Count + " layout/restoration checks; " + output);
    }
    static void Capture(string output, int width, int height, string state, List<string> results)
    {
        var cameraGo = new GameObject("CloudSaveCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
        var canvasGo = new GameObject("CloudSaveCaptureCanvas", typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster)) { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
        var previous = RenderTexture.active;
        Texture2D image = null;
        try
        {
            var camera = cameraGo.AddComponent<Camera>(); camera.enabled = false; camera.targetTexture = rt;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.cullingMask = 1 << 5;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases(); var screen = MenuScreen.Open<SettingsScreen>(canvas);
            foreach (var group in canvasGo.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1;
            foreach (var tr in canvasGo.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            var text = (TMP_Text)typeof(SettingsScreen).GetField("cloudStatus", Private).GetValue(screen);
            text.ForceMeshUpdate();
            var scroll = screen.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
            if (text.isTextOverflowing || text.rectTransform.rect.height <= 0 || scroll == null || scroll.viewport == null || scroll.content == null)
                throw new Exception("Cloud status overflow or invalid scroll structure at " + width + "x" + height);
            camera.Render(); RenderTexture.active = rt;
            image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            File.WriteAllBytes(output + "/" + state + "_" + width + "x" + height + ".png", image.EncodeToPNG());
            results.Add("PASS " + state + " " + width + "x" + height + ": cloud text fits, scroll hierarchy valid");
        }
        finally
        {
            RenderTexture.active = previous;
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(canvasGo); UnityEngine.Object.DestroyImmediate(cameraGo);
            rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
#endif
