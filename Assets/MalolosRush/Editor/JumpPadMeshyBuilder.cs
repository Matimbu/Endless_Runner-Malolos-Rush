// 23 Nov 2026 (DON: Meshy "Bamboo Arrow Mat" + his VFX sheet): swaps the road jump pad's look to the Meshy Singkaban mat (decimated in Blender
// 408k -> 6k tris, textures 1024), keeps the pad's trigger collider, timing and launch height, and adds three additive gold chevron overlays on
// the mat's arrows plus a soft halo, driven by JumpPadGlow. The old primitive parts are only switched off (renderers disabled), not deleted.
// Menu: Malolos Rush/Jump Pad: Use Meshy Mat. Re-running replaces the "MeshyMat" and "ChevGlow*" children it made.
using System.IO;
using UnityEditor;
using UnityEngine;

public static class JumpPadMeshyBuilder
{
    const string PadPath = "Assets/MalolosRush/Prefabs/JumpPad/Obs_JumpPad.prefab";
    const string Art = "Assets/MalolosRush/Art/Meshy_20261123/JumpPadMat/";
    // the mat model: turned 180 so the high (launch) edge and the arrow tips face +Z; stretched to the pad's footprint, a little flatter
    static readonly Vector3 MatScale = new Vector3(1.2f, .6f, 1.6f);
    // chevron centres in the turned, scaled model (metres, measured from a top render) and their size
    static readonly float[] ChevZ = { -1.04f, -.24f, .58f };
    const float ChevW = 1.15f, ChevL = .95f;

    [MenuItem("Malolos Rush/Jump Pad: Use Meshy Mat")]
    public static string Build()
    {
        var tex = ChevronTexture();
        var glowMat = AssetDatabase.LoadAssetAtPath<Material>(Art + "JumpPad_ChevronGlow.mat");
        var src = Resources.Load<Material>("PickupFx/M_ShineCore");
        if (glowMat == null) { glowMat = new Material(src); AssetDatabase.CreateAsset(glowMat, Art + "JumpPad_ChevronGlow.mat"); }
        glowMat.SetTexture("_BaseMap", tex); glowMat.SetColor("_BaseColor", new Color(1f, .78f, .28f, 1f)); EditorUtility.SetDirty(glowMat);
        var haloMat = AssetDatabase.LoadAssetAtPath<Material>(Art + "JumpPad_Halo.mat");
        if (haloMat == null) { haloMat = new Material(src); AssetDatabase.CreateAsset(haloMat, Art + "JumpPad_Halo.mat"); }
        haloMat.SetColor("_BaseColor", new Color(1f, .78f, .28f, .5f)); EditorUtility.SetDirty(haloMat);
        var matMat = AssetDatabase.LoadAssetAtPath<Material>(Art + "JumpPadMat.mat");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "JumpPadMat.fbx");
        if (matMat == null || model == null || src == null) return "FAIL: missing mat/model/shine material";

        var root = PrefabUtility.LoadPrefabContents(PadPath);
        try
        {
            foreach (var n in new[] { "MeshyMat", "ChevGlow0", "ChevGlow1", "ChevGlow2", "PadHalo" }) { var old = root.transform.Find(n); if (old != null) Object.DestroyImmediate(old.gameObject); }
            foreach (Transform c in root.transform)
                if (c.name == "Base" || c.name == "Slab" || c.name.StartsWith("Rim") || c.name.StartsWith("Chev")) { var r = c.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
            // a holder takes the turn and the scale: the FBX root keeps its own import rotation (-90 X) and x100 scale
            var mesh = new GameObject("MeshyMat");
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            mesh.transform.localScale = MatScale;
            var fbx = (GameObject)PrefabUtility.InstantiatePrefab(model, mesh.transform);
            fbx.name = "JumpPadMat";
            foreach (var r in mesh.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = matMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var b = Bounds(mesh); mesh.transform.localPosition = new Vector3(0f, -b.min.y + root.transform.position.y, 0f);   // sits on the road
            // find the slope under each chevron with a temporary collider
            var mc = mesh.GetComponentInChildren<MeshFilter>().gameObject.AddComponent<MeshCollider>();
            Physics.SyncTransforms();
            var chevs = new Renderer[ChevZ.Length];
            for (int i = 0; i < ChevZ.Length; i++)
            {
                Vector3 from = root.transform.TransformPoint(new Vector3(0f, 3f, ChevZ[i]));
                Vector3 p = root.transform.TransformPoint(new Vector3(0f, .3f, ChevZ[i])), nrm = Vector3.up;
                if (mc.Raycast(new Ray(from, Vector3.down), out var hit, 6f)) { p = hit.point; nrm = hit.normal; }
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "ChevGlow" + i; q.transform.SetParent(root.transform, true);
                q.transform.position = p + nrm * .03f;
                // lie on the slope, the chevron tip (texture up) toward +Z
                Vector3 fwd = Vector3.ProjectOnPlane(root.transform.forward, nrm).normalized;
                q.transform.rotation = Quaternion.LookRotation(-nrm, fwd);
                q.transform.localScale = new Vector3(ChevW, ChevL, 1f);
                var qr = q.GetComponent<Renderer>(); qr.sharedMaterial = glowMat; qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; qr.receiveShadows = false;
                chevs[i] = qr;
            }
            // a soft halo over the whole arrow strip
            Vector3 hp = (chevs[0].transform.position + chevs[2].transform.position) * .5f;
            var h = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(h.GetComponent<Collider>());
            h.name = "PadHalo"; h.transform.SetParent(root.transform, true);
            h.transform.position = hp + Vector3.up * .02f; h.transform.rotation = chevs[1].transform.rotation;
            h.transform.localScale = new Vector3(1.9f, 2.9f, 1f);
            var hr = h.GetComponent<Renderer>(); hr.sharedMaterial = haloMat; hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; hr.receiveShadows = false;
            h.transform.SetSiblingIndex(chevs[0].transform.GetSiblingIndex());
            Object.DestroyImmediate(mc);
            var glow = root.GetComponent<JumpPadGlow>(); if (glow == null) glow = root.AddComponent<JumpPadGlow>();
            glow.chevrons = chevs; glow.halo = hr;
            PrefabUtility.SaveAsPrefabAsset(root, PadPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "ok";
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    /// <summary>A white chevron (tip up) with a soft glow halo, on transparent: 256 px, saved once as a PNG.</summary>
    static Texture2D ChevronTexture()
    {
        string path = Art + "JumpPad_ChevronGlow.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        Vector2 a = new Vector2(.12f, .30f), tip = new Vector2(.5f, .72f), c = new Vector2(.88f, .30f);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            var p = new Vector2((x + .5f) / n, (y + .5f) / n);
            float d = Mathf.Min(Seg(p, a, tip), Seg(p, tip, c));
            float core = Mathf.Clamp01((.075f - d) / .012f);
            float halo = Mathf.Exp(-Mathf.Max(0f, d - .07f) * 22f) * .55f;
            float alpha = Mathf.Clamp01(core + halo);
            t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }
}
