#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// 2 Dec 2026 (Claude Code; DON's Street View of School Road under the viaduct: "can you fix this better", then "yes, all 4").
    /// Polishes Codex's School_Road_Underpass_Junction (kept as it is) in its own holder `_Environment/SchoolJunction_Polish_v01`:
    /// 1. (2nd Street View, DON: "just use our current road, 3 lanes") the road stays our normal asphalt - the concrete deck was removed;
    /// 2. (DON: "re-use the Robinsons footbridge", "the building pls be exact") a copy of Footbridge_Malolos crosses MacArthur at
    ///    z -326 (west stair down by the blue fence, east stair along the building) - Codex's covered stair is switched OFF; Codex's
    ///    ochre box is switched OFF and the building is rebuilt from the photo: 4 floors, ochre walls, brown-red pillars, white
    ///    full-length balconies on floors 2-3, a set-back roof deck under a flat overhanging roof, a white stair tower with a gable
    ///    at the north end, roll-up shutters and a red eatery sign (fictional name) on the ground floor;
    /// 3. Codex's grey sign + yellow block mesh in the middle lane (no collider: the runner ran through it) is switched OFF and
    ///    replaced by a white sign board on a pole with two yellow plastic water barriers on the lane line;
    /// 4. ivy spills over the right-hand blue fence near the crossing; the low shops get a red sign board (fictional name).
    /// Re-running replaces only this holder. Textures: Art/SchoolJunctionPolish_v01 (painted with Python/PIL).
    /// </summary>
    public static class SchoolJunctionPolish
    {
        const string Holder = "SchoolJunction_Polish_v01";
        const string Art = "Assets/MalolosRush/Art/SchoolJunctionPolish_v01/";

        [MenuItem("Tools/Malolos Rush/Map/School Junction Polish")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("GamePlay.unity") || EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[SchoolPolish] open GamePlay in Edit Mode"); return; }
            GameObject env = null;
            foreach (var g in scene.GetRootGameObjects()) if (g.name == "_Environment") env = g;
            if (env == null) { Debug.LogError("[SchoolPolish] no _Environment"); return; }
            var old = env.transform.Find(Holder); if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(Holder).transform; root.SetParent(env.transform, false);

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string name, Color c, string tex = null, float smooth = .15f)
            {
                string path = Art + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
                if (tex != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex));
                m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
            }
            foreach (var t in new[] { "SchoolJunction_ShopSign.png", "SJ_Shutter.png", "SJ_TapsiSign.png" })
            {
                var ti = AssetImporter.GetAtPath(Art + t) as TextureImporter;
                if (ti != null) { ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.anisoLevel = 4; ti.SaveAndReimport(); }
            }
            var cream = Mat("M_SJ_Cream", new Color32(238, 222, 186, 255));
            var leaf = Mat("M_SJ_Leaf", new Color32(78, 150, 66, 255));
            var leafDark = Mat("M_SJ_LeafDark", new Color32(46, 110, 48, 255));
            var pot = Mat("M_SJ_Pot", new Color32(176, 92, 58, 255));
            var white = Mat("M_SJ_White", new Color32(240, 240, 236, 255), null, .3f);
            var pole = Mat("M_SJ_Pole", new Color32(120, 124, 130, 255), null, .4f);
            var yellow = Mat("M_SJ_BarrierYellow", new Color32(244, 196, 30, 255), null, .45f);
            var black = Mat("M_SJ_Black", new Color32(30, 30, 34, 255));
            var redRing = Mat("M_SJ_SignRed", new Color32(200, 40, 40, 255));
            var shopSign = Mat("M_SJ_ShopSign", Color.white, "SchoolJunction_ShopSign.png");
            // the building, from DON's photo
            var ochre = Mat("M_SJ_Ochre", new Color32(226, 170, 70, 255));
            var ochreDark = Mat("M_SJ_OchreShade", new Color32(196, 140, 52, 255));
            var pillar = Mat("M_SJ_PillarBrown", new Color32(140, 64, 44, 255));
            var glass = Mat("M_SJ_Glass", new Color32(58, 82, 92, 255), null, .7f);
            var roof = Mat("M_SJ_Roof", new Color32(86, 96, 92, 255), null, .25f);
            var tower = Mat("M_SJ_TowerWhite", new Color32(236, 232, 222, 255));
            var railing = CutoutMat("M_SJ_Railing", "SJ_Railing.png");
            var shutter = Mat("M_SJ_Shutter", Color.white, "SJ_Shutter.png");
            var tapsi = Mat("M_SJ_TapsiSign", Color.white, "SJ_TapsiSign.png");

            // ---- 1. our normal road: nothing to add (the old concrete deck is gone with the holder)

            // ---- 2a. the Robinsons footbridge, re-used across MacArthur just south of the School Rd mouth
            var codexStair = GameObject.Find("School_Junction_Covered_Stair");
            if (codexStair != null) { Undo.RecordObject(codexStair, "School polish"); codexStair.SetActive(false); }
            var bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Art/RoadKit/Footbridge_Malolos/Prefabs/Footbridge_Malolos.prefab");
            if (bridgePrefab != null)
            {
                var fb = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab, root);
                fb.name = "Footbridge_SchoolRd"; fb.transform.position = new Vector3(0f, 0f, -326f); fb.transform.rotation = Quaternion.identity;
            }

            // ---- 2b. the ochre building, exact to the photo (front face x = 12 toward MacArthur, north end at the old shop-house)
            var codexOchre = GameObject.Find("School_Junction_Ochre_Frontage");
            if (codexOchre != null) { Undo.RecordObject(codexOchre, "School polish"); codexOchre.SetActive(false); }
            var bld = new GameObject("Ochre_Building_Exact").transform; bld.SetParent(root, false);
            const float F = 12f, Back = 25f, ZS = -339.5f, ZN = -307f, Bay = 3.6f;
            float zc = (ZS + ZN) * .5f, len = ZN - ZS, depth = Back - F;
            const float G = 3.8f, F2 = 7.0f, F3 = 10.2f, RoofY = 13.3f;
            // body to the 3rd floor top, the 4th floor set back 1.5 m (the open deck in front of it)
            Box(bld, "Body", ochre, new Vector3(F + depth * .5f, F3 * .5f, zc), new Vector3(depth, F3, len));
            Box(bld, "TopFloor", ochreDark, new Vector3(F + 1.5f + (depth - 1.5f) * .5f, F3 + 1.4f, zc), new Vector3(depth - 1.5f, 2.8f, len - .4f));
            Box(bld, "Roof", roof, new Vector3(F - .4f + (depth + .8f) * .5f, RoofY, zc), new Vector3(depth + .8f, .3f, len + .6f));
            Box(bld, "RoofEdge", ochreDark, new Vector3(F - .38f, RoofY - .3f, zc), new Vector3(.12f, .35f, len + .6f));
            // ground floor: recessed shopfronts with roll-up shutters, a red eatery sign
            int bays = Mathf.FloorToInt(len / Bay);
            for (int i = 0; i < bays; i++)
            {
                float z = ZS + Bay * (i + .5f);
                Quad(bld, "Shutter", shutter, new Vector3(F - .02f, 1.55f, z), new Vector2(Bay - .7f, 3.1f));
            }
            Quad(bld, "EaterySign", tapsi, new Vector3(F - .08f, 3.35f, ZN - 2f - Bay * 1.5f), new Vector2(Bay * 1.6f, .55f));
            // floors 2-3: full-length balcony slabs, white railings, dark sliding windows behind
            foreach (float y in new[] { G, F2 })
            {
                Box(bld, "BalconySlab", cream, new Vector3(F - .6f, y + .08f, zc), new Vector3(1.25f, .16f, len));
                Quad(bld, "Railing", railing, new Vector3(F - 1.2f, y + .62f, zc), new Vector2(len, 1.0f), len / 2f);
                for (int i = 0; i < bays; i++)
                {
                    float z = ZS + Bay * (i + .5f);
                    Box(bld, "Window", glass, new Vector3(F - .03f, y + 1.55f, z), new Vector3(.06f, 1.7f, Bay - 1.1f));
                    Box(bld, "Mullion", white, new Vector3(F - .07f, y + 1.55f, z), new Vector3(.05f, 1.75f, .07f));
                    Box(bld, "Sill", white, new Vector3(F - .08f, y + .68f, z), new Vector3(.1f, .06f, Bay - 1f));
                    if (i % 3 == 1) Ball(bld, "Plant", i % 2 == 0 ? leaf : leafDark, new Vector3(F - .8f, y + .55f, z + 1f), new Vector3(.55f, .6f, .55f));
                }
            }
            // 4th floor open deck: a white railing on the slab edge, plants
            Quad(bld, "DeckRailing", railing, new Vector3(F + .2f, F3 + .55f, zc), new Vector2(len, 1.0f), len / 2f);
            for (int i = 0; i < bays; i += 2) Ball(bld, "DeckPlant", leafDark, new Vector3(F + .6f, F3 + .45f, ZS + Bay * (i + .5f)), new Vector3(.6f, .7f, .6f));
            // brown-red pillars at every bay line, ground to roof
            for (int i = 0; i <= bays; i++)
            {
                float z = ZS + Bay * i;
                Box(bld, "Pillar", pillar, new Vector3(F - 1.05f, RoofY * .5f, z), new Vector3(.4f, RoofY, .4f));
            }
            // the white stair tower with a gable at the north end
            const float TZ0 = -310.6f, TZ1 = -305.8f, TopY = 16f;
            Box(bld, "Tower", tower, new Vector3(F - .3f + 3.2f, TopY * .5f, (TZ0 + TZ1) * .5f), new Vector3(6.4f, TopY, TZ1 - TZ0));
            var gable = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(gable.GetComponent<Collider>());
            gable.name = "TowerGable"; gable.transform.SetParent(bld, false);
            gable.transform.position = new Vector3(F - .3f + 3.2f, TopY + .9f, (TZ0 + TZ1) * .5f);
            gable.transform.rotation = Quaternion.Euler(0f, 0f, 45f); gable.transform.localScale = new Vector3(2.3f, 2.3f, TZ1 - TZ0 + .3f);
            gable.GetComponent<MeshRenderer>().sharedMaterial = tower;
            Box(bld, "GableCut", tower, new Vector3(F - .3f + 3.2f, TopY - .1f, (TZ0 + TZ1) * .5f), new Vector3(6.4f, .2f, TZ1 - TZ0));
            Box(bld, "TowerWindow", glass, new Vector3(F - .33f, TopY - 2.2f, (TZ0 + TZ1) * .5f), new Vector3(.06f, 1.3f, 1.4f));
            Box(bld, "TowerOpening", black, new Vector3(F - .33f, TopY - 5.4f, (TZ0 + TZ1) * .5f), new Vector3(.06f, 2.4f, 1.2f));
            Box(bld, "TowerBand", ochre, new Vector3(F - .32f, F3 + .2f, (TZ0 + TZ1) * .5f), new Vector3(.08f, .35f, TZ1 - TZ0));

            // ---- 3. the lane-split sign: Codex's mesh off (kept), a white board on a pole + two yellow water barriers on the centre/right lane line
            var codexSign = GameObject.Find("School_Junction_Sign_And_Markings");
            if (codexSign != null) { Undo.RecordObject(codexSign, "School polish"); codexSign.SetActive(false); }
            const float laneLineZ = -311.35f, signX = -27.5f;
            var sign = new GameObject("LaneSplit_Sign").transform; sign.SetParent(root, false);
            Box(sign, "Pole", pole, new Vector3(signX, 1.25f, laneLineZ), new Vector3(.09f, 2.5f, .09f));
            Box(sign, "BoardBack", pole, new Vector3(signX + .03f, 2.15f, laneLineZ), new Vector3(.04f, 1.0f, .78f));
            Box(sign, "Board", white, new Vector3(signX - .01f, 2.15f, laneLineZ), new Vector3(.04f, .96f, .74f));
            Ball(sign, "RedRing", redRing, new Vector3(signX - .035f, 2.32f, laneLineZ), new Vector3(.02f, .42f, .42f));
            Ball(sign, "RingInner", white, new Vector3(signX - .045f, 2.32f, laneLineZ), new Vector3(.02f, .32f, .32f));
            for (int i = 0; i < 2; i++)
            {
                float bx = signX - 1.9f - i * 1.25f;
                var bar = new GameObject("WaterBarrier").transform; bar.SetParent(sign, false); bar.position = new Vector3(bx, 0f, laneLineZ);
                Box(bar, "Body", yellow, new Vector3(bx, .42f, laneLineZ), new Vector3(1.15f, .62f, .42f));
                Box(bar, "Top", yellow, new Vector3(bx, .8f, laneLineZ), new Vector3(1.0f, .16f, .3f));
                Box(bar, "Foot", yellow, new Vector3(bx, .07f, laneLineZ), new Vector3(1.2f, .14f, .5f));
                for (int s = 0; s < 3; s++) Box(bar, "Stripe", black, new Vector3(bx - .38f + s * .38f, .45f, laneLineZ), new Vector3(.12f, .5f, .43f), Quaternion.Euler(0f, 0f, 25f));
            }

            // ---- 4. ivy over the right-hand fence near the crossing, a red sign on the low shops
            var fence = GameObject.Find("School_Junction_Vine_Fence");
            if (fence != null)
            {
                var fb = Bounds(fence);
                var ivy = new GameObject("Fence_Ivy").transform; ivy.SetParent(root, false);
                var rnd = new System.Random(11);
                // ivy spills over the top and hangs down the road face in wide, flat clumps (not upright blobs)
                for (float x = fb.min.x + 18f; x < fb.max.x - .5f; x += .9f + (float)rnd.NextDouble() * .7f)
                {
                    float w = 1.2f + (float)rnd.NextDouble() * 1.0f, h = .7f + (float)rnd.NextDouble() * .9f;
                    Ball(ivy, "IvyTop", leafDark, new Vector3(x, fb.max.y + .05f, fb.center.z + .3f), new Vector3(w, .45f, 1.1f));
                    Ball(ivy, "IvyHang", rnd.Next(2) == 0 ? leaf : leafDark, new Vector3(x + (float)rnd.NextDouble() * .4f, fb.max.y - h * .45f, fb.max.z + .1f), new Vector3(w * .85f, h, .3f));
                }
            }
            var shops = GameObject.Find("School_Junction_Low_Shops");
            if (shops != null)
            {
                var sb = Bounds(shops);
                var board = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(board.GetComponent<Collider>());
                board.name = "Shop_Sign"; board.transform.SetParent(root, false);
                board.transform.position = new Vector3(sb.min.x - .06f, Mathf.Min(sb.max.y - .5f, 3.9f), sb.center.z);
                board.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // faces -X, toward the runner
                board.transform.localScale = new Vector3(sb.size.z - .6f, (sb.size.z - .6f) / 8f, 1f);
                var mr = board.GetComponent<MeshRenderer>(); mr.sharedMaterial = shopSign; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SchoolPolish] built " + Holder);
        }

        static Material CutoutMat(string name, string tex)
        {
            string path = Art + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            var ti = AssetImporter.GetAtPath(Art + tex) as TextureImporter;
            if (ti != null) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport(); }
            m.shader = shader; m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex)); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f);
            m.SetFloat("_Smoothness", .3f); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        /// <summary>A flat board facing -X (toward MacArthur). 'tile' repeats the texture along its length (railings).</summary>
        static void Quad(Transform p, string n, Material m, Vector3 pos, Vector2 size, float tile = 1f)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = n; q.transform.SetParent(p, false); q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(0f, 90f, 0f); q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = q.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tile != 1f)
            {   // per-object tiling without a new material: scale the quad's UVs in a copied mesh
                var mesh = Object.Instantiate(q.GetComponent<MeshFilter>().sharedMesh); var uv = mesh.uv;
                for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(uv[i].x * tile, uv[i].y);
                mesh.uv = uv; mesh.name = n + "_Tiled";
                string path = Art + "Mesh_" + n + "_" + Mathf.RoundToInt(pos.y * 10) + ".asset";
                var old = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path); if (old != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                q.GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            mr.sharedMaterial = m;
        }

        static Bounds Bounds(GameObject g)
        {
            var b = new Bounds(g.transform.position, Vector3.zero); bool f = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (f) { b = r.bounds; f = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static void Box(Transform p, string n, Material m, Vector3 pos, Vector3 size, Quaternion? rot = null) => Prim(PrimitiveType.Cube, p, n, m, pos, size, rot);
        static void Ball(Transform p, string n, Material m, Vector3 pos, Vector3 size) => Prim(PrimitiveType.Sphere, p, n, m, pos, size, null);
        static void Prim(PrimitiveType type, Transform p, string n, Material m, Vector3 pos, Vector3 size, Quaternion? rot)
        {
            var g = GameObject.CreatePrimitive(type); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = n; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.localScale = size;
            if (rot.HasValue) g.transform.rotation = rot.Value;
            var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = m;
            if (size.magnitude < 1.5f) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // small bits: no shadow cost
        }
    }
}
#endif
