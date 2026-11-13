#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>Editor-only helper for the paper's User Guide: portrait Game view and screenshots to Logs/UserGuide.</summary>
    public static class UserGuideCapture
    {
        public const string Folder = "Logs/UserGuide";
        public static string LastResult = "";

        [MenuItem("Tools/Malolos Rush/User Guide/Set Portrait 1080x2340")]
        public static void SetPortrait() => SetGameViewSize(1080, 2340);

        public static void SetGameViewSize(int width, int height)
        {
            var asm = typeof(EditorWindow).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var current = sizesType.GetProperty("currentGroupType").GetValue(instance);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)current });
            var gt = group.GetType();
            int count = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
            int idx = -1;
            for (int i = 0; i < count; i++)
            {
                var s = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                if ((int)s.GetType().GetProperty("width").GetValue(s) == width && (int)s.GetType().GetProperty("height").GetValue(s) == height) { idx = i; break; }
            }
            if (idx < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
                var created = ctor.Invoke(new object[] { Enum.ToObject(enumType, 1), width, height, $"User Guide {width}x{height}" });
                gt.GetMethod("AddCustomSize").Invoke(group, new object[] { created });
                idx = (int)gt.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }
            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType);
            gvType.GetMethod("SizeSelectionCallback", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(gv, new object[] { idx, null });
            LastResult = $"size {width}x{height} index {idx}";
        }

        /// <summary>Saves the Game view (with overlay UI) at the end of the next rendered frame.</summary>
        public static string Capture(string name)
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, name + ".png");
            ScreenCapture.CaptureScreenshot(path, 1);
            var gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            EditorWindow.GetWindow(gvType).Repaint();
            LastResult = "requested " + path;
            return path;
        }
    }
}
#endif
