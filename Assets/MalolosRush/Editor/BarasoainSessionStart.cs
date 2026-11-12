#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Opt-in Unity-session preview. Never changes the saved scene or player builds.</summary>
[InitializeOnLoad]
public static class BarasoainSessionStart
{
    const string Key = "MalolosRush.Session.StartBeforeBarasoain";
    const string CasaKey = "MalolosRush.Session.StartBeforeCasaReal";
    const string CathedralKey = "MalolosRush.Session.StartBeforeCathedral";
    const string WomenKey = "MalolosRush.Session.StartBeforeWomen";
    const string BautistaKey = "MalolosRush.Session.StartBeforeBautista";
    static BarasoainSessionStart() => EditorApplication.playModeStateChanged += State;

    [MenuItem("Tools/Malolos Rush/Session Preview/Start before Barasoain")]
    public static void Enable() { SessionState.EraseBool(CasaKey); SessionState.EraseBool(CathedralKey); SessionState.SetBool(Key, true); Debug.Log("Session start: 35m before Barasoain showcase. Clears when Unity closes."); }

    [MenuItem("Tools/Malolos Rush/Session Preview/Start before Casa Real")]
    public static void EnableCasa() { SessionState.EraseBool(Key); SessionState.EraseBool(CathedralKey); SessionState.SetBool(CasaKey, true); Debug.Log("Session start: approach Casa Real from Barasoain road."); }

    [MenuItem("Tools/Malolos Rush/Session Preview/Start before Malolos Cathedral")]
    public static void EnableCathedral() { SessionState.EraseBool(Key); SessionState.EraseBool(CasaKey); SessionState.SetBool(CathedralKey, true); Debug.Log("Session start: approach Malolos Cathedral from Casa Real road."); }

    [MenuItem("Tools/Malolos Rush/Session Preview/Start before Bahay Paaralan")]
    public static void EnableWomen() { SessionState.EraseBool(Key); SessionState.EraseBool(CasaKey); SessionState.EraseBool(CathedralKey); SessionState.SetBool(WomenKey, true); Debug.Log("Session start: approach Bahay Paaralan."); }

    [MenuItem("Tools/Malolos Rush/Session Preview/Start before Bautista House")]
    public static void EnableBautista() { Disable(); SessionState.SetBool(BautistaKey, true); Debug.Log("Session start: approach Bautista House."); }

    [MenuItem("Tools/Malolos Rush/Session Preview/Restore normal start")]
    public static void Disable() { SessionState.EraseBool(Key); SessionState.EraseBool(CasaKey); SessionState.EraseBool(CathedralKey); SessionState.EraseBool(WomenKey); SessionState.EraseBool(BautistaKey); Debug.Log("Normal start restored for the next Play session."); }

    static void State(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode || !(SessionState.GetBool(Key, false) || SessionState.GetBool(CasaKey, false) || SessionState.GetBool(CathedralKey, false) || SessionState.GetBool(WomenKey, false) || SessionState.GetBool(BautistaKey, false))) return;
        // Delay one editor tick so Awake/Start initialize the runner and zone manager first.
        EditorApplication.delayCall += Apply;
    }

    public static void Apply()
    {
        bool casa = SessionState.GetBool(CasaKey, false);
        bool cathedral = SessionState.GetBool(CathedralKey, false);
        bool women = SessionState.GetBool(WomenKey, false);
        bool bautista = SessionState.GetBool(BautistaKey, false);
        if (!EditorApplication.isPlaying || !(SessionState.GetBool(Key, false) || casa || cathedral || women || bautista)) return;
        var manager = Object.FindFirstObjectByType<LandmarkZoneManager>();
        var trigger = Object.FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => new SerializedObject(t).FindProperty("landmarkName").stringValue.ToLowerInvariant().Contains(bautista ? "bautista" : women ? "bahay paaralan" : cathedral ? "malolos cathedral" : casa ? "casa real" : "barasoain"));
        if (manager == null || trigger == null) return;
        var serialized = new SerializedObject(manager);
        var zones = serialized.FindProperty("zones");
        for (int i = 0; i < zones.arraySize; i++)
        {
            var zone = zones.GetArrayElementAtIndex(i);
            if (!zone.FindPropertyRelative("zoneName").stringValue.ToLowerInvariant().Contains(bautista ? "bahay paaralan" : women ? "malolos cathedral" : cathedral ? "casa real" : "barasoain")) continue;
            var original = zone.FindPropertyRelative("testStartAnchor").objectReferenceValue as Transform;
            if (original == null) return;
            var anchor = new GameObject(women ? "SessionOnly_WomenApproach" : cathedral ? "SessionOnly_CathedralApproach" : casa ? "SessionOnly_CasaRealApproach" : "SessionOnly_BarasoainApproach").transform;
            anchor.position = trigger.transform.position - original.forward * 35f;
            if (casa) anchor.position = new Vector3(anchor.position.x, anchor.position.y, original.position.z);
            if (cathedral) anchor.position = new Vector3(original.position.x, anchor.position.y, anchor.position.z);
            if (women) anchor.position = new Vector3(anchor.position.x, anchor.position.y, original.position.z);
            if (bautista) anchor.position = new Vector3(original.position.x, anchor.position.y, anchor.position.z);
            anchor.position = new Vector3(anchor.position.x, original.position.y, anchor.position.z);
            anchor.rotation = original.rotation;
            // Runtime-only replacements also let Retry return to this approach during the preview.
            zone.FindPropertyRelative("testStartAnchor").objectReferenceValue = anchor;
            serialized.FindProperty("debugStartAtZone").intValue = i;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            typeof(LandmarkZoneManager).GetMethod("JumpToZoneForTesting", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, new object[] { i });
            Debug.Log("Session preview ready: 35m before " + (cathedral ? "Malolos Cathedral" : casa ? "Casa Real" : "Barasoain") + ", position " + anchor.position);
            return;
        }
    }
}
#endif
