#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// The corner before the right turn onto Lucero St (C9), from DON's Street Views (21 Oct): the statue plaza (white posts,
    /// iron fence, flag) on the corner with the old water tower behind, a Jollibee-style corner store on the right of the
    /// approach, a Mang Inasal-style row + bakeshop straight ahead, and the market entrance: a "Kalye Mariano Crisostomo"
    /// beam hung low across Lucero (slide under it, a real obstacle) with a short bubong (20 m roof) behind it.
    /// Fictional names. Only Tools/Malolos Rush/Dress Market Corner builds it. The old Route_Market pawnshop on the corner
    /// is switched off, not deleted.
    /// </summary>
    public static class MarketCornerDresser
    {
        const string MatRoot = "Assets/MalolosRush/Art/RoadKit/SchoolRd/";
        const float BubongLen = 20f, BeamBottom = 1.3f;
        static Transform root;

        [MenuItem("Tools/Malolos Rush/Dress Market Corner")]
        static void Menu()
        {
            var old = GameObject.Find("Zone_MarketCorner");
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject("Zone_MarketCorner").transform;
            var pawn = GameObject.Find("Route_Market/Market_ShopR_Pawnshop");
            if (pawn != null) { Undo.RecordObject(pawn, "on"); pawn.SetActive(true); }   // the market moved on: the pawnshop is back
            Vector3 p = Corners[Market].p;                     // C9: approach runs +Z, Lucero runs +X
            Material white = Mat("M_SR_White", new Color(.96f, .96f, .94f)), iron = Mat("M_MC_Iron", new Color(.12f, .12f, .12f)),
                     bronze = Mat("M_MC_Bronze", new Color(.55f, .38f, .2f)), cream = Mat("M_SR_Cream", new Color(.95f, .9f, .72f)),
                     blue = Mat("M_SR_WallBlue", new Color(.12f, .25f, .7f)), red = Mat("M_MC_JollyRed", new Color(.85f, .1f, .12f)),
                     brown = Mat("M_MC_Brown", new Color(.5f, .4f, .32f)), salmon = Mat("M_MC_Salmon", new Color(.9f, .62f, .5f)),
                     green = Mat("M_MC_InasalGreen", new Color(.1f, .5f, .35f)), dark = Mat("M_SR_Window", new Color(.16f, .18f, .2f)),
                     roof = Mat("M_MC_Roof", new Color(.45f, .2f, .18f)), sheet = Mat("M_MC_Sheet", new Color(.6f, .62f, .64f)),
                     flagB = Mat("M_MC_FlagBlue", new Color(.1f, .2f, .6f)), flagR = Mat("M_MC_FlagRed", new Color(.8f, .1f, .1f));

            // ---- statue plaza on the corner apex, at DON's position (21 Oct): white posts every 2.25 m, iron bars, pedestal, flag
            var pl = Group("Plaza"); Vector3 c = p + new Vector3(13.5f, 0, -10f);
            var mon = new GameObject("Monument").transform; mon.SetParent(pl, false); mon.position = p + new Vector3(13.31f, 0, -13.17f);
            const float h = 4.5f;
            Local(mon, "Curb", new Vector3(0, .2f, 0), new Vector3(9.4f, .4f, 9.4f), cream);
            Local(mon, "Floor", new Vector3(0, .42f, 0), new Vector3(8.6f, .05f, 8.6f), Mat("M_SR_Concrete", new Color(.72f, .71f, .68f)));
            for (int side = 0; side < 4; side++)
            {
                Quaternion r = Quaternion.Euler(0, side * 90, 0);
                for (float u = -h; u < h - .01f; u += 2.25f)
                {
                    Local(mon, "Post", r * new Vector3(u, 1.2f, h), new Vector3(.55f, 1.6f, .55f), white);
                    Local(mon, "PostCap", r * new Vector3(u, 2.05f, h), new Vector3(.7f, .15f, .7f), white);
                    for (float b = u + .35f; b < u + 2.0f; b += .2f) Local(mon, "Bar", r * new Vector3(b, 1.15f, h), new Vector3(.04f, 1.3f, .04f), iron);
                    Local(mon, "Rail", r * new Vector3(u + 1.125f, 1.75f, h), new Vector3(1.7f, .06f, .06f), iron).localRotation = r;
                }
            }
            Local(mon, "Pedestal_Base", new Vector3(0, .9f, 0), new Vector3(2.4f, 1f, 2.4f), white);
            Local(mon, "Pedestal", new Vector3(0, 2.2f, 0), new Vector3(1.7f, 1.8f, 1.7f), white);
            Local(mon, "Pedestal_Cap", new Vector3(0, 3.2f, 0), new Vector3(2f, .25f, 2f), white);
            Local(mon, "Statue_Legs", new Vector3(0, 3.9f, 0), new Vector3(.55f, 1.2f, .4f), bronze);
            Local(mon, "Statue_Body", new Vector3(0, 5f, 0), new Vector3(.75f, 1.1f, .5f), bronze);
            Local(mon, "Statue_Head", new Vector3(0, 5.8f, 0), new Vector3(.4f, .45f, .4f), bronze, PrimitiveType.Sphere);
            Local(mon, "Statue_Hat", new Vector3(0, 6.05f, 0), new Vector3(.9f, .08f, .9f), bronze, PrimitiveType.Cylinder);
            Local(mon, "Flagpole", new Vector3(-1.8f, 4.5f, 1.8f), new Vector3(.1f, 9f, .1f), white);
            Local(mon, "Flag_Blue", new Vector3(-1f, 8.4f, 1.8f), new Vector3(1.6f, .5f, .03f), flagB);
            Local(mon, "Flag_Red", new Vector3(-1f, 7.9f, 1.8f), new Vector3(1.6f, .5f, .03f), flagR);
            // old water tower behind the plaza
            Prim(pl, PrimitiveType.Cylinder, "WaterTower", c + new Vector3(15f, 9f, -18f), new Vector3(7f, 9f, 7f), white);
            Prim(pl, PrimitiveType.Cylinder, "WaterTower_Base", c + new Vector3(15f, 1f, -18f), new Vector3(7.2f, 1f, 7.2f), blue);
            Box(pl, "WaterTower_Hole", c + new Vector3(15f, 12f, -14.45f), new Vector3(1.2f, 1.2f, .1f), dark);

            // ---- "Jolly Bubuyog" corner store, at DON's position (21 Oct), with the white trim of the real store
            var jb = Group("JollyBubuyog"); float jx = p.x + 31.65f, jz = p.z - 12.98f;
            Box(jb, "Body", new Vector3(jx, 5f, jz), new Vector3(12f, 10f, 14f), brown);
            for (float z = jz - 6f; z < jz + 6.5f; z += .8f) Box(jb, "Slat", new Vector3(jx - 6.05f, 6.5f, z), new Vector3(.1f, 5f, .25f), cream);
            Box(jb, "RedPanel", p + new Vector3(24.7f, 5.5f, -8.06f), new Vector3(.2f, 9f, 3f), red);
            Box(jb, "ShopFront", new Vector3(jx - 6.05f, 1.6f, jz - 1.5f), new Vector3(.1f, 3.2f, 10f), dark);
            Label(jb, "JOLLY BUBUYOG", new Vector3(jx - 6.2f, 3.6f, jz - 1.5f), Quaternion.Euler(0, 90, 0), .07f, Color.white);
            var wp = new GameObject("WhiteParts").transform; wp.SetParent(jb, false); wp.position = new Vector3(jx, 5f, jz);
            Local(wp, "RoofCap", new Vector3(0, 5.25f, 0), new Vector3(12.6f, .5f, 14.6f), white);
            Local(wp, "FloorBand", new Vector3(-6.15f, -1.4f, 0), new Vector3(.3f, .5f, 14.4f), white);
            Local(wp, "Canopy", new Vector3(-6.9f, -1.7f, -1.5f), new Vector3(1.8f, .2f, 10f), white);
            Local(wp, "Frame_PostL", new Vector3(-5.7f, 7f, -1f), new Vector3(.6f, 4f, .6f), white);
            Local(wp, "Frame_PostR", new Vector3(-5.7f, 7f, 6f), new Vector3(.6f, 4f, .6f), white);
            Local(wp, "Frame_Top", new Vector3(-5.7f, 9.2f, 2.5f), new Vector3(.6f, .6f, 7.6f), white);
            Local(wp, "Frame_Side", new Vector3(-3f, 9.2f, -1f), new Vector3(5.4f, .6f, .6f), white);
            Local(wp, "Frame_Side", new Vector3(-3f, 9.2f, 6f), new Vector3(5.4f, .6f, .6f), white);
            Local(wp, "CornerTrim", new Vector3(-6f, 0, -7f), new Vector3(.4f, 10f, .4f), white);

            // ---- "Mang Ihaw" row + bakeshop straight ahead of the approach (north side of Lucero)
            var mi = Group("MangIhaw"); float mz = p.z + 13f, mx = p.x + 17f;   // north side of Lucero, first stretch before the market
            Box(mi, "Body", new Vector3(mx, 4f, mz), new Vector3(16f, 8f, 10f), salmon);
            Box(mi, "SignBand", new Vector3(mx, 6.2f, mz - 5.05f), new Vector3(16f, 1.4f, .1f), green);
            Label(mi, "MANG IHAW", new Vector3(mx - 2f, 6.2f, mz - 5.15f), Quaternion.identity, .08f, new Color(.98f, .85f, .2f));
            Box(mi, "Bake_Sign", new Vector3(mx + 5f, 3.2f, mz - 5.1f), new Vector3(6f, .9f, .1f), red);
            Label(mi, "PULANG LASO", new Vector3(mx + 5f, 3.2f, mz - 5.2f), Quaternion.identity, .05f, Color.white);
            for (float x = mx - 6.5f; x < mx + 7f; x += 3.2f) Box(mi, "Win", new Vector3(x, 1.5f, mz - 5.05f), new Vector3(2.4f, 2.2f, .05f), dark);

            // ---- market entrance: low sign beam across Lucero (slide under) + short bubong behind it
            var mk = Group("MarketEntrance"); float bx = p.x + MarketStart + 2f;
            // the real side street straight on past the T (DON's aerial)
            Box(root, "SideStreet_North", new Vector3(p.x, .02f, p.z + 25f), new Vector3(9f, .04f, 32f), Mat("M_SR_Concrete", new Color(.72f, .71f, .68f)));
            mk.tag = "Obstacle"; mk.gameObject.layer = LayerMask.NameToLayer("Obstacle");
            Box(mk, "Post_L", new Vector3(bx, 2.5f, p.z + 5.6f), new Vector3(.4f, 5f, .4f), sheet);
            Box(mk, "Post_R", new Vector3(bx, 2.5f, p.z - 5.6f), new Vector3(.4f, 5f, .4f), sheet);
            Box(mk, "SignBeam", new Vector3(bx, BeamBottom + .5f, p.z), new Vector3(.3f, 1f, 11.2f), white);
            Label(mk, "KALYE MARIANO CRISOSTOMO", new Vector3(bx - .2f, BeamBottom + .5f, p.z), Quaternion.Euler(0, 90, 0), .045f, new Color(.8f, .1f, .1f));
            var bc = mk.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(bx, BeamBottom + .5f, p.z); bc.size = new Vector3(.6f, 1f, 11.2f);
            for (float x = bx + 4f; x <= bx + BubongLen; x += 4f)
            {
                Box(mk, "Bubong_PostL", new Vector3(x, 2.2f, p.z + 5.6f), new Vector3(.2f, 4.4f, .2f), sheet);
                Box(mk, "Bubong_PostR", new Vector3(x, 2.2f, p.z - 5.6f), new Vector3(.2f, 4.4f, .2f), sheet);
            }
            Box(mk, "Bubong_Roof", new Vector3(bx + BubongLen / 2, 4.5f, p.z), new Vector3(BubongLen, .15f, 12f), roof);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        static void Label(Transform g, string text, Vector3 pos, Quaternion rot, float size, Color col)
        {
            var go = new GameObject("Sign_" + text.Split(' ')[0]);
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = text; tm.fontSize = 64; tm.characterSize = size; tm.anchor = TextAnchor.MiddleCenter; tm.color = col;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        static Transform Local(Transform par, string n, Vector3 lp, Vector3 size, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = Prim(par, type, n, Vector3.zero, size, m);
            go.transform.localPosition = lp;
            return go.transform;
        }

        static GameObject Box(Transform g, string n, Vector3 pos, Vector3 size, Material m) => Prim(g, PrimitiveType.Cube, n, pos, size, m);

        static GameObject Prim(Transform g, PrimitiveType type, string n, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(g, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        static Transform Group(string n) { var t = new GameObject(n).transform; t.SetParent(root, false); return t; }

        static Material Mat(string n, Color c)
        {
            string path = $"{MatRoot}{n}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.color = c; m.SetFloat("_Smoothness", .1f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
