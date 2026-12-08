using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 7 Dec 2026 (DON: "optimize ... also simplify previews"): the three HD outfit preview meshes (Festival, Presidential, PE) are 670k-814k
/// triangles each (198 MB of the 513 MB APK with their textures). Export writes a mesh to a small binary file; Blender (background,
/// Tools/blender_decimate.py) welds and decimates it keeping UVs, colours and bone weights; Import writes the result back INTO the same
/// mesh asset (same GUID and file ID, so prefabs keep their references) with the original bones and bind poses. Capture renders a prefab
/// for before / after pictures. Originals: docs/backups/backup_preview_optimize_2026-12-07/.
/// File format (little endian): int nv, int nsub, nsub x int indexCount; then float pos[3nv], nrm[3nv], uv[2nv], col[4nv],
/// int bone[4nv], float weight[4nv]; then int indices (all submeshes in order).
/// </summary>
public static class PreviewMeshSimplify
{
    /// <summary>Share of the body height (from the top) that is the protected head; must match the Blender run.</summary>
    public static float HeadShare = .27f;
    public static string Export(string meshPath, string outFile)
    {
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        var v = m.vertices; var n = m.normals; var uv = m.uv; var c = m.colors; var bw = m.boneWeights;
        using (var w = new BinaryWriter(File.Create(outFile)))
        {
            w.Write(v.Length); w.Write(m.subMeshCount);
            for (int s = 0; s < m.subMeshCount; s++) w.Write(m.GetIndices(s).Length);
            foreach (var p in v) { w.Write(p.x); w.Write(p.y); w.Write(p.z); }
            for (int i = 0; i < v.Length; i++) { var q = n.Length > 0 ? n[i] : Vector3.up; w.Write(q.x); w.Write(q.y); w.Write(q.z); }
            for (int i = 0; i < v.Length; i++) { var q = uv.Length > 0 ? uv[i] : Vector2.zero; w.Write(q.x); w.Write(q.y); }
            for (int i = 0; i < v.Length; i++) { var q = c.Length > 0 ? c[i] : Color.white; w.Write(q.r); w.Write(q.g); w.Write(q.b); w.Write(q.a); }
            foreach (var b in bw) { w.Write(b.boneIndex0); w.Write(b.boneIndex1); w.Write(b.boneIndex2); w.Write(b.boneIndex3); }
            foreach (var b in bw) { w.Write(b.weight0); w.Write(b.weight1); w.Write(b.weight2); w.Write(b.weight3); }
            for (int s = 0; s < m.subMeshCount; s++) foreach (var i in m.GetIndices(s)) w.Write(i);
        }
        return m.name + ": " + v.Length + " verts, " + (m.triangles.Length / 3) + " tris, " + m.subMeshCount + " parts, colours=" + (c.Length > 0) + " -> " + outFile;
    }

    public static string Import(string meshPath, string inFile, string originalFile = null)
    {
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        var bind = m.bindposes; bool hadColours = m.colors.Length > 0; bool hadTangents = m.tangents.Length > 0; bool readable = m.isReadable;
        int nv, nsub; int[] counts; Vector3[] pos, nrm; Vector2[] uv; Color[] col; BoneWeight[] bw; var subs = new List<int[]>();
        using (var r = new BinaryReader(File.OpenRead(inFile)))
        {
            nv = r.ReadInt32(); nsub = r.ReadInt32(); counts = new int[nsub]; for (int s = 0; s < nsub; s++) counts[s] = r.ReadInt32();
            pos = new Vector3[nv]; nrm = new Vector3[nv]; uv = new Vector2[nv]; col = new Color[nv]; bw = new BoneWeight[nv];
            for (int i = 0; i < nv; i++) pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) nrm[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < nv; i++) col[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var bi = new int[nv * 4]; for (int i = 0; i < nv * 4; i++) bi[i] = r.ReadInt32();
            var wt = new float[nv * 4]; for (int i = 0; i < nv * 4; i++) wt[i] = r.ReadSingle();
            for (int i = 0; i < nv; i++)
                bw[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3],
                                         weight0 = wt[i * 4], weight1 = wt[i * 4 + 1], weight2 = wt[i * 4 + 2], weight3 = wt[i * 4 + 3] };
            for (int s = 0; s < nsub; s++) { var ix = new int[counts[s]]; for (int k = 0; k < ix.Length; k++) ix[k] = r.ReadInt32(); subs.Add(ix); }
        }
        // Blender winds faces the other way, so its corner normals can come back inverted: compare with the faces (Unity's own rule)
        double agree = 0; var first = subs[0];
        for (int t = 0; t + 2 < first.Length && t < 30000; t += 3)
        {
            var fnrm = Vector3.Cross(pos[first[t + 1]] - pos[first[t]], pos[first[t + 2]] - pos[first[t]]);
            agree += Vector3.Dot(fnrm, nrm[first[t]] + nrm[first[t + 1]] + nrm[first[t + 2]]);
        }
        if (agree < 0) for (int i = 0; i < nrm.Length; i++) nrm[i] = -nrm[i];
        // keep the model's own shading (flat facets on the face and hair): each new vertex takes the normal of the nearest ORIGINAL vertex
        // with the same UV side (Blender only knows smooth normals)
        if (originalFile != null && File.Exists(originalFile)) RestoreHead(originalFile, ref pos, ref nrm, ref uv, ref col, ref bw, subs);
        Compact(ref pos, ref nrm, ref uv, ref col, ref bw, subs);   // drop vertices no triangle uses any more (the replaced head)
        nv = pos.Length;
        var fresh = new Mesh { name = m.name, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        fresh.vertices = pos; fresh.normals = nrm; fresh.uv = uv; if (hadColours) fresh.colors = col;
        fresh.boneWeights = bw; fresh.bindposes = bind;
        fresh.subMeshCount = nsub; for (int s = 0; s < nsub; s++) fresh.SetIndices(subs[s], MeshTopology.Triangles, s);
        if (hadTangents) fresh.RecalculateTangents();
        fresh.RecalculateBounds();
        EditorUtility.CopySerialized(fresh, m);   // same asset, GUID and file ID: the preview prefabs keep pointing at it
        var so = new SerializedObject(m); var rw = so.FindProperty("m_IsReadable"); if (rw != null) { rw.boolValue = readable; so.ApplyModifiedPropertiesWithoutUndo(); }
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
        Object.DestroyImmediate(fresh);
        return m.name + ": now " + m.vertexCount + " verts, " + (m.triangles.Length / 3) + " tris, " + m.subMeshCount + " parts, bones " + m.bindposeCount + ", readable " + m.isReadable;
    }

    static void Compact(ref Vector3[] pos, ref Vector3[] nrm, ref Vector2[] uv, ref Color[] col, ref BoneWeight[] bw, List<int[]> subs)
    {
        var map = new int[pos.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1;
        var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var C = new List<Color>(); var W = new List<BoneWeight>();
        foreach (var ix in subs)
            for (int k = 0; k < ix.Length; k++)
            {
                int v = ix[k];
                if (map[v] < 0) { map[v] = P.Count; P.Add(pos[v]); N.Add(nrm[v]); U.Add(uv[v]); C.Add(col[v]); W.Add(bw[v]); }
                ix[k] = map[v];
            }
        pos = P.ToArray(); nrm = N.ToArray(); uv = U.ToArray(); col = C.ToArray(); bw = W.ToArray();
    }

    /// <summary>The head (top HeadShare of the body) is put back EXACTLY as it was: the original head triangles with their own vertices
    /// (normals, UVs, colours, weights) replace the simplified ones. Blender protected the head, so the positions at the cut are identical
    /// and the two parts meet without gaps.</summary>
    static void RestoreHead(string originalFile, ref Vector3[] pos, ref Vector3[] nrm, ref Vector2[] uv, ref Color[] col, ref BoneWeight[] bw, List<int[]> subs)
    {
        Vector3[] op, on; Vector2[] ou; Color[] oc; BoneWeight[] ow; var osubs = new List<int[]>();
        using (var r = new BinaryReader(File.OpenRead(originalFile)))
        {
            int n0 = r.ReadInt32(), ns = r.ReadInt32(); var cnt = new int[ns]; for (int s = 0; s < ns; s++) cnt[s] = r.ReadInt32();
            op = new Vector3[n0]; on = new Vector3[n0]; ou = new Vector2[n0]; oc = new Color[n0]; ow = new BoneWeight[n0];
            for (int i = 0; i < n0; i++) op[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n0; i++) on[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n0; i++) ou[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n0; i++) oc[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var bi = new int[n0 * 4]; for (int i = 0; i < n0 * 4; i++) bi[i] = r.ReadInt32();
            var wt = new float[n0 * 4]; for (int i = 0; i < n0 * 4; i++) wt[i] = r.ReadSingle();
            for (int i = 0; i < n0; i++) ow[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3],
                                                                weight0 = wt[i * 4], weight1 = wt[i * 4 + 1], weight2 = wt[i * 4 + 2], weight3 = wt[i * 4 + 3] };
            for (int s = 0; s < ns; s++) { var ix = new int[cnt[s]]; for (int k = 0; k < ix.Length; k++) ix[k] = r.ReadInt32(); osubs.Add(ix); }
        }
        // the preview meshes stand along +z in their own space (world up after the rig): the head is the top of z
        float ymin = float.MaxValue, ymax = float.MinValue; foreach (var q in op) { ymin = Mathf.Min(ymin, q.z); ymax = Mathf.Max(ymax, q.z); }
        float cut = ymax - (ymax - ymin) * HeadShare;
        var P = new List<Vector3>(pos); var N = new List<Vector3>(nrm); var U = new List<Vector2>(uv); var C = new List<Color>(col); var W = new List<BoneWeight>(bw);
        var remap = new Dictionary<int, int>(); int dropped = 0, added = 0;
        for (int s = 0; s < subs.Count; s++)
        {
            var keep = new List<int>();
            var ix = subs[s];
            for (int t = 0; t + 2 < ix.Length; t += 3)
            {
                if (pos[ix[t]].z > cut && pos[ix[t + 1]].z > cut && pos[ix[t + 2]].z > cut) { dropped++; continue; }   // simplified head triangle: replaced
                keep.Add(ix[t]); keep.Add(ix[t + 1]); keep.Add(ix[t + 2]);
            }
            if (s < osubs.Count)
            {
                var ox = osubs[s];
                for (int t = 0; t + 2 < ox.Length; t += 3)
                {
                    if (!(op[ox[t]].z > cut && op[ox[t + 1]].z > cut && op[ox[t + 2]].z > cut)) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        int o = ox[t + c];
                        if (!remap.TryGetValue(o, out int id)) { id = P.Count; remap[o] = id; P.Add(op[o]); N.Add(on[o]); U.Add(ou[o]); C.Add(oc[o]); W.Add(ow[o]); }
                        keep.Add(id);
                    }
                    added++;
                }
            }
            subs[s] = keep.ToArray();
        }
        pos = P.ToArray(); nrm = N.ToArray(); uv = U.ToArray(); col = C.ToArray(); bw = W.ToArray();
        Debug.Log("[PreviewMeshSimplify] head restored: " + dropped + " simplified head triangles replaced by " + added + " original ones");
    }

    /// <summary>Renders a preview prefab (front and three-quarter, idle pose) into a PNG for before / after comparison.</summary>
    public static void Capture(string prefabPath, string png, int size = 900)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var root = new GameObject("CaptureStage") { hideFlags = HideFlags.HideAndDontSave };
        root.transform.position = new Vector3(5000f, 0f, 5000f);
        var rt = new RenderTexture(size * 2, size * 2, 24) { antiAliasing = 4 };
        var sheet = new Texture2D(size * 2, size * 2, TextureFormat.RGB24, false);
        var camGo = new GameObject("CaptureCam") { hideFlags = HideFlags.HideAndDontSave }; var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.78f, .84f, .9f); cam.targetTexture = rt; cam.fieldOfView = 22f;
        var lightGo = new GameObject("CaptureLight") { hideFlags = HideFlags.HideAndDontSave }; var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.3f;
        lightGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
        float[] yaw = { 180f, 140f };
        try
        {
            for (int k = 0; k < 2; k++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab); inst.hideFlags = HideFlags.HideAndDontSave;
                inst.transform.SetParent(root.transform, false); inst.transform.localRotation = Quaternion.Euler(0f, yaw[k], 0f);
                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(); var b = smr.bounds;
                // full body (left half) and a face close-up (right half)
                for (int z = 0; z < 2; z++)
                {
                    float h = z == 0 ? b.size.y * 1.08f : b.size.y * .32f;
                    Vector3 look = z == 0 ? b.center : new Vector3(b.center.x, b.max.y - b.size.y * .15f, b.center.z);
                    float dist = h * .5f / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
                    cam.transform.position = look + new Vector3(0f, 0f, -1f) * dist; cam.transform.LookAt(look);
                    cam.rect = new Rect(z * .5f, (1 - k) * .5f, .5f, .5f);
                    cam.Render();
                }
                Object.DestroyImmediate(inst);
            }
            RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); sheet.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(png, sheet.EncodeToPNG());
        }
        finally
        {
            cam.targetTexture = null; Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); Object.DestroyImmediate(root);
            rt.Release(); Object.DestroyImmediate(sheet);
        }
    }
}
