// 23 Nov 2026: DON's Meshy props (decimated in Blender, Art/Meshy_20261123/Props) -> normalised prefabs (Prefabs/Meshy/) with BentLit
// materials (they curve with the world), the PistaMeshySet asset for PistaGames, and the Sorpresa box's look.
// Menu: Malolos Rush/Meshy Props: Build. Re-running keeps GUIDs.
using System.IO;
using UnityEditor;
using UnityEngine;

public static class MeshyPropsBuilder
{
    const string Art = "Assets/MalolosRush/Art/Meshy_20261123/Props/", Out = "Assets/MalolosRush/Prefabs/Meshy/";

    [MenuItem("Malolos Rush/Meshy Props: Build")]
    public static string Build()
    {
        Directory.CreateDirectory(Out);
        var set = AssetDatabase.LoadAssetAtPath<PistaMeshySet>("Assets/MalolosRush/Resources/Pista/PistaMeshySet.asset");
        bool fresh = set == null; if (fresh) set = ScriptableObject.CreateInstance<PistaMeshySet>();
        set.candy = Make("Candy"); set.gift = Make("SweetSurprise"); set.clayPot = Make("ClayPot"); set.sipa = Make("Medal"); set.prizePole = Make("Lantern");
        set.shards = Make("PotShards"); set.stall = Make("MarketStand"); set.cart = Make("FishBallCart"); set.taho = Make("TahoVendor");
        var timber = Make("TimberBridge"); var wooden = Make("WoodenBridge");
        if (fresh) AssetDatabase.CreateAsset(set, "Assets/MalolosRush/Resources/Pista/PistaMeshySet.asset"); else EditorUtility.SetDirty(set);
        string sorpresa = SorpresaLook(set.gift) + "; " + BridgeLook(timber, wooden);
        AssetDatabase.SaveAssets();
        return "set ok; " + sorpresa;
    }

    /// <summary>A prefab: holder (bottom at 0, centred, longest side 1 m) -> the FBX with its own import transform and a BentLit material.</summary>
    static GameObject Make(string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
        if (model == null) return null;
        string matPath = Art + name + "_Bent.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        var shader = Shader.Find("MalolosRush/BentLit") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); } else mat.shader = shader;
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + "_Albedo.png")); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .25f);
        EditorUtility.SetDirty(mat);
        var root = new GameObject("Meshy_" + name);
        var fbx = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        foreach (var r in fbx.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var rs = fbx.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float s = 1f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        fbx.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        var holder = new GameObject("Model"); holder.transform.SetParent(root.transform, false);
        fbx.transform.SetParent(holder.transform, true);
        holder.transform.localScale = Vector3.one * s;
        string path = Out + "Meshy_" + name + ".prefab";
        var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    /// <summary>The bamboo shortcut bridge (Resources/Bridge/Obs_BambooBridge): the deck is DON's Meshy timber bridge pieces (legs to the road,
    /// railings), the ramp a Meshy wooden bridge piece tilted up. Only the look changes: the ramp/deck colliders, the gap, the warning stripes,
    /// the TALON! signs and BambooBridge.cs stay. The old bamboo and flag meshes are switched off (renderers disabled).</summary>
    static string BridgeLook(GameObject timber, GameObject wooden)
    {
        const string p = "Assets/MalolosRush/Resources/Bridge/Obs_BambooBridge.prefab";
        if (timber == null || wooden == null || AssetDatabase.LoadAssetAtPath<GameObject>(p) == null) return "bridge skipped";
        float H = BambooBridge.DeckHeight, R = BambooBridge.RampLength, L = BambooBridge.Length, g0 = BambooBridge.GapFrom, g1 = BambooBridge.GapTo;
        float timberTop = DeckTop(timber), woodTop = DeckTop(wooden);
        var root = PrefabUtility.LoadPrefabContents(p);
        try
        {
            var old = root.transform.Find("MeshyDeck"); if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (Transform c in root.transform)
                if (c.name.StartsWith("Bamboo_")) { var r = c.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
            var deck = new GameObject("MeshyDeck").transform; deck.SetParent(root.transform, false);
            // measured 23 Nov: the Meshy TIMBER bridge is itself a ramp (its deck rises 0.12 -> 0.51 along its length, normalised), the WOODEN
            // bridge is flat (deck 0.19, railings up to ~0.35). So: timber = the ramp, wooden pieces on bamboo stilts = the deck.
            var stiltMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Prefabs/BambooBridge/Bamboo_Light.mat");
            const float DeckScaleY = 6.25f;   // the wooden piece's railings stand about 1 m above its deck
            float deckLift = H - woodTop * DeckScaleY;
            void Span(float from, float to)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 6.2f)); float len = (to - from) / n;
                for (int i = 0; i < n; i++)
                {
                    float zc = from + len * (i + .5f);
                    var piece = (GameObject)PrefabUtility.InstantiatePrefab(wooden, deck);
                    piece.transform.localPosition = new Vector3(0f, deckLift, zc);
                    piece.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    piece.transform.localScale = new Vector3(len + .05f, DeckScaleY, 2.5f / WidthOf(wooden));
                    // bamboo stilts from the road up under the piece's own short legs
                    foreach (float sx in new[] { -1.05f, 1.05f })
                        foreach (float sz in new[] { zc - len * .42f, zc + len * .42f })
                        {
                            var st = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(st.GetComponent<Collider>());
                            st.name = "Stilt"; st.transform.SetParent(deck, false);
                            st.transform.localPosition = new Vector3(sx, (deckLift + .1f) * .5f, sz); st.transform.localScale = new Vector3(.22f, (deckLift + .1f) * .5f, .22f);
                            var sr = st.GetComponent<Renderer>(); if (stiltMat != null) sr.sharedMaterial = stiltMat; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                }
            }
            Span(R, g0); Span(g1, L);
            // the ramp: the timber piece as it is (yaw -90: its rising end toward +Z), stretched to RampLength and lowered so it starts at the road
            var rise = TimberRise(timber, out float lowEnd);
            float sy = H / Mathf.Max(.05f, rise);
            var ramp = (GameObject)PrefabUtility.InstantiatePrefab(timber, deck);
            ramp.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            ramp.transform.localScale = new Vector3(R + .3f, sy, 2.5f / WidthOf(timber));
            ramp.transform.localPosition = new Vector3(0f, -lowEnd * sy, R * .5f);
            PrefabUtility.SaveAsPrefabAsset(root, p);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "bridge ok (deck top " + timberTop.ToString("0.000") + ", ramp " + woodTop.ToString("0.000") + ")";
    }

    /// <summary>Height of the walking surface of a normalised prefab: a ray down at its centre (railings are at the sides).</summary>
    static float DeckTop(GameObject prefab)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.position = new Vector3(0f, -900f, 0f);
        float top = .5f;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var mc = mf.gameObject.AddComponent<MeshCollider>(); Physics.SyncTransforms();
            if (mc.Raycast(new Ray(new Vector3(0f, -890f, 0f), Vector3.down), out var hit, 20f)) top = hit.point.y + 900f;
        }
        Object.DestroyImmediate(go);
        return Mathf.Max(.05f, top);
    }

    /// <summary>The timber model's deck height at its two ends (normalised): returns the rise, lowEnd = the low end's height.</summary>
    static float TimberRise(GameObject prefab, out float lowEnd)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.transform.position = new Vector3(0f, -900f, 0f);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>();
        Physics.SyncTransforms();
        float H(float x) => Physics.Raycast(new Vector3(x, -890f, 0f), Vector3.down, out var hit, 20f) ? hit.point.y + 900f : 0f;
        float lo = H(-.47f), hi = H(.47f);
        Object.DestroyImmediate(go);
        lowEnd = lo - (hi - lo) * .03f / .94f;   // extrapolate to the very ends (x = -0.5 .. 0.5)
        return (hi - lo) / .94f;
    }

    static float WidthOf(GameObject prefab)
    {
        var rs = prefab.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return Mathf.Max(.05f, b.size.z);
    }

    /// <summary>The Sorpresa box (Resources/Choice/Obs_Sorpresa): the Meshy gift under its spinning "Visual"; the old box renderers are switched off.</summary>
    static string SorpresaLook(GameObject gift)
    {
        const string p = "Assets/MalolosRush/Resources/Choice/Obs_Sorpresa.prefab";
        if (gift == null || AssetDatabase.LoadAssetAtPath<GameObject>(p) == null) return "sorpresa skipped";
        var root = PrefabUtility.LoadPrefabContents(p);
        try
        {
            var vis = root.transform.Find("Visual");
            if (vis == null) return "sorpresa: no Visual";
            var old = vis.Find("MeshyGift"); if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(gift, vis);
            g.name = "MeshyGift"; g.transform.localPosition = new Vector3(-.3f, -.4f, 0f); g.transform.localScale = Vector3.one * 1.6f;   // the box sits right of the model centre (a candy ball beside it)   // the old box sat from y -0.4
            PrefabUtility.SaveAsPrefabAsset(root, p);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "sorpresa ok";
    }
}
