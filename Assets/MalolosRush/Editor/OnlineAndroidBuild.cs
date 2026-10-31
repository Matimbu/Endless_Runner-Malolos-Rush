#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;

/// <summary>Credential Manager requires AndroidX; set it in the generated build, including custom templates.</summary>
public sealed class OnlineAndroidBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(Directory.GetParent(path).FullName, "gradle.properties");
        string text = File.Exists(file) ? File.ReadAllText(file) : "";
        const string property = "android.useAndroidX=true";
        text = Regex.IsMatch(text, @"(?m)^\s*android\.useAndroidX\s*=")
            ? Regex.Replace(text, @"(?m)^\s*android\.useAndroidX\s*=.*$", property)
            : text + "\n" + property + "\n";
        File.WriteAllText(file, text);
    }
}
#endif
