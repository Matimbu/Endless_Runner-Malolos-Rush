using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 27 Nov 2026 (Claude Code), DON: "make this part better, same na same sa Malolos bayan" (Street View, 3 Paseo del Congreso St).
/// The Paseo straight just before the left turn into Bank of Commerce Rd (x -817..-760, road z 641.5..658.5, runner heading -X).
/// Builds its own holder _Environment/Paseo_Bayan_v01 (re-running replaces only that holder):
///  - RIGHT (north): the long white bahay na bato: white walls, shops below with A-frame signs, an overhanging upper floor
///    with white capiz lattice windows, red-brown hip roof, bougainvillea at its east end.
///  - LEFT (south): a white 3-storey commercial block with a blue bank front (fictional BANKO BAYAN) and a 2-storey shop-house.
///  - Busy street: parked cars/SUVs in the gaps between the electric poles and solar lights (outside the running lanes,
///    no colliders), a motorcycle row, two tricycles, a yellow standee, extra wires across the street.
/// It switches OFF (does not delete) the two backdrop blocks it replaces: Backdrop_Block_A at x -799 (north) and
/// Backdrop_Block_C (1) at x -780 (south). Codex's Paseo_CasaReal_BendFrontages (end building, billboards) is untouched.
/// Shapes are combined into one mesh per material (few draw calls); meshes are saved under Art/PaseoBayan_v01/Meshes.
/// </summary>
public static class PaseoBayanDresser
{
    const string HolderName = "Paseo_Bayan_v01";
    const string Art = "Assets/MalolosRush/Art/PaseoBayan_v01/";
    const float RoadS = 641.5f, RoadN = 658.5f;   // road edges (z); sidewalks 636..641.5 and 658.5..663.5

    static readonly Dictionary<string, List<CombineInstance>> parts = new Dictionary<string, List<CombineInstance>>();
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Mesh cube, cyl, sphere;

    [MenuItem("Tools/Malolos Rush/Paseo Bayan: Build")]
    public static void BuildMenu() { Debug.Log(Build()); }

    public static string Build()
    {
        var env = GameObject.Find("_Environment");
        if (env == null) return "no _Environment";
        var old = env.transform.Find(HolderName); if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject(HolderName).transform; holder.SetParent(env.transform, false);
        parts.Clear(); mats.Clear();
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); cyl = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        System.IO.Directory.CreateDirectory(Art + "Meshes");

        string off = SwitchOff();
        HeritageHouse();
        BankBlock();
        ShopHouse();
        BilliardsBuilding();
        SideStreetBlock();
        EmptyLot();
        Wires();
        CornerPole();
        int meshes = Flush(holder);
        int props = Props(holder);
        props += LotProps(holder);
        EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
        return "Paseo bayan: " + meshes + " combined meshes, " + props + " props; switched off: " + off;
    }

    // ---------------------------------------------------------------- replaced backdrop
    static string SwitchOff()
    {
        string s = "";
        var bd = GameObject.Find("_Environment/Backdrop"); if (bd == null) return "(no Backdrop)";
        foreach (Transform c in bd.transform)
        {
            bool hit = (c.name == "Backdrop_Block_A" && Near(c, -799f, 666f)) || (c.name == "Backdrop_Block_C (1)" && Near(c, -780f, 634f))
                    || (c.name == "Backdrop_Block_D" && (Near(c, -846f, 642f) || Near(c, -836f, 666f)));   // the end building and the lot
            if (!hit) continue;
            if (c.gameObject.activeSelf) { Undo.RecordObject(c.gameObject, "Paseo bayan"); c.gameObject.SetActive(false); }
            s += c.name + " ";
        }
        return s;
    }
    static bool Near(Transform t, float x, float z)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return false;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return Mathf.Abs(b.center.x - x) < 3f && Mathf.Abs(b.center.z - z) < 3f;
    }

    // ---------------------------------------------------------------- RIGHT: bahay na bato
    static void HeritageHouse()
    {
        const float X0 = -817f, X1 = -783f, Front = 664f, Back = 674f;
        const int Bays = 7; float bay = (X1 - X0) / Bays;
        // ground floor
        Box("Wall", new Vector3((X0 + X1) * .5f, 1.8f, (Front + Back) * .5f), new Vector3(X1 - X0, 3.6f, Back - Front));
        Box("Trim", new Vector3((X0 + X1) * .5f, .2f, Front - .08f), new Vector3(X1 - X0 + .1f, .4f, .2f));   // plinth
        for (int i = 0; i < Bays; i++)
        {
            float cx = X0 + bay * (i + .5f);
            if (i % 2 == 0)
            {   // shop opening: dark glass, cream frame, small fascia
                Box("Glass", new Vector3(cx, 1.45f, Front - .04f), new Vector3(bay - 1.3f, 2.5f, .1f));
                Box("Trim", new Vector3(cx, 2.8f, Front - .1f), new Vector3(bay - 1.0f, .22f, .2f));
                Box("Trim", new Vector3(cx - (bay - 1.2f) * .5f, 1.45f, Front - .08f), new Vector3(.14f, 2.6f, .18f));
                Box("Trim", new Vector3(cx + (bay - 1.2f) * .5f, 1.45f, Front - .08f), new Vector3(.14f, 2.6f, .18f));
            }
            else
            {   // two shuttered windows with grilles
                foreach (float o in new[] { -1f, 1f })
                {
                    float wx = cx + o * bay * .22f;
                    Box("Glass", new Vector3(wx, 1.8f, Front - .04f), new Vector3(1.2f, 1.5f, .1f));
                    Box("Trim", new Vector3(wx, 1.8f, Front - .06f), new Vector3(1.45f, 1.75f, .06f), "TrimBack");
                    for (int k = 0; k < 5; k++) Box("Iron", new Vector3(wx - .48f + k * .24f, 1.8f, Front - .14f), new Vector3(.04f, 1.5f, .04f));
                }
            }
            // pilaster at each bay edge
            Box("Trim", new Vector3(X0 + bay * i, 1.8f, Front - .12f), new Vector3(.4f, 3.6f, .26f));
        }
        Box("Trim", new Vector3(X1, 1.8f, Front - .12f), new Vector3(.4f, 3.6f, .26f));
        // floor band / overhang
        Box("Trim", new Vector3((X0 + X1) * .5f, 3.75f, Front - .5f + 5f), new Vector3(X1 - X0 + .8f, .3f, Back - Front + 1f));
        // upper floor (overhangs the shops by 0.8 m, like the real house)
        float uF = Front - .8f;
        Box("Wall", new Vector3((X0 + X1) * .5f, 5.45f, (uF + Back) * .5f), new Vector3(X1 - X0 + .6f, 3.1f, Back - uF));
        for (int i = 0; i < Bays; i++)
        {
            float cx = X0 + bay * (i + .5f);
            foreach (float o in new[] { -1f, 1f })
                CapizWindow(new Vector3(cx + o * bay * .24f, 5.55f, uF - .03f), 2.0f, 1.9f);
            Box("Trim", new Vector3(X0 + bay * i, 5.45f, uF - .06f), new Vector3(.3f, 3.1f, .14f));
        }
        Box("Trim", new Vector3(X1 + .3f, 5.45f, uF - .06f), new Vector3(.3f, 3.1f, .14f));
        Box("Trim", new Vector3((X0 + X1) * .5f, 7.1f, (uF + Back) * .5f), new Vector3(X1 - X0 + 1.0f, .25f, Back - uF + .4f));   // eave band
        // the house's two side walls get the same lattice band (seen from the bend)
        CapizWindowSide(new Vector3(X0 - .32f, 5.55f, (uF + Back) * .5f), Back - uF - 2f, 1.9f);
        HipRoof("Roof", new Vector3((X0 + X1) * .5f, 7.22f, (uF + Back) * .5f), X1 - X0 + 2.2f, Back - uF + 1.8f, 2.4f);
        // A-frame signs on the sidewalk in front of the shops
        for (int i = 0; i < Bays; i += 2)
        {
            float cx = X0 + bay * (i + .5f) + 1.4f;
            AFrame(new Vector3(cx, 0f, 662.4f), i % 4 == 0 ? "SignCream" : "SignYellow");
        }
        // bougainvillea at the east end: cascades over the corner and a short white fence with grille
        for (float x = X1 + .6f; x < X1 + 6f; x += 1.5f)
        {
            Box("Trim", new Vector3(x + .75f, .55f, Front - .1f), new Vector3(1.5f, 1.1f, .25f));
            Box("Trim", new Vector3(x, .9f, Front - .1f), new Vector3(.3f, 1.8f, .3f));
            for (int k = 0; k < 5; k++) Box("Iron", new Vector3(x + .3f + k * .22f, 1.4f, Front - .1f), new Vector3(.04f, .7f, .04f));
        }
        var rnd = new System.Random(27);
        for (int k = 0; k < 26; k++)
        {
            float x = X1 - 2.5f + (float)rnd.NextDouble() * 7f, y = .8f + (float)rnd.NextDouble() * 6.4f, z = Front - .9f + (float)rnd.NextDouble() * .7f;
            if (x < X1 && y < 3.4f) continue;   // keep the last shop window clear
            float s = .7f + (float)rnd.NextDouble() * .9f;
            Ball(k % 3 == 0 ? "Leaf" : "Bougain", new Vector3(x, y, z), new Vector3(s, s * .8f, s * .6f));
        }
    }

    /// <summary>White capiz lattice window: dark backing, white frame and a 6 x 5 grid of thin white bars, ventanilla grille below.</summary>
    static void CapizWindow(Vector3 c, float w, float h)
    {
        Box("Capiz", c, new Vector3(w, h, .06f));
        Box("Lattice", c + new Vector3(0, h * .5f, -.04f), new Vector3(w + .16f, .12f, .1f));
        Box("Lattice", c - new Vector3(0, h * .5f, .04f), new Vector3(w + .16f, .12f, .1f));
        Box("Lattice", c + new Vector3(w * .5f, 0, -.04f), new Vector3(.12f, h, .1f));
        Box("Lattice", c - new Vector3(w * .5f, 0, .04f), new Vector3(.12f, h, .1f));
        for (int i = 1; i < 6; i++) Box("Lattice", c + new Vector3(-w * .5f + w * i / 6f, 0, -.05f), new Vector3(.05f, h, .05f));
        for (int j = 1; j < 5; j++) Box("Lattice", c + new Vector3(0, -h * .5f + h * j / 5f, -.05f), new Vector3(w, .05f, .05f));
        Box("Capiz", c - new Vector3(0, h * .5f + .38f, 0), new Vector3(w, .5f, .05f));   // ventanilla
        for (int i = 0; i < 9; i++) Box("Lattice", c + new Vector3(-w * .45f + w * .9f * i / 8f, -h * .5f - .38f, -.05f), new Vector3(.05f, .5f, .05f));
    }
    static void CapizWindowSide(Vector3 c, float len, float h)
    {
        Box("Capiz", c, new Vector3(.06f, h, len));
        for (int i = 0; i <= 8; i++) Box("Lattice", c + new Vector3(-.04f, 0, -len * .5f + len * i / 8f), new Vector3(.05f, h, .06f));
        for (int j = 0; j <= 5; j++) Box("Lattice", c + new Vector3(-.04f, -h * .5f + h * j / 5f, 0), new Vector3(.05f, .05f, len));
    }

    static void AFrame(Vector3 p, string face)
    {
        foreach (float o in new[] { -1f, 1f })
        {
            var rot = Quaternion.Euler(o * 12f, 0, 0);
            Add("Wood", cube, Matrix4x4.TRS(p + new Vector3(0, .55f, o * .14f), rot, new Vector3(.62f, 1.1f, .05f)));
            Add(face, cube, Matrix4x4.TRS(p + new Vector3(0, .62f, o * .17f), rot, new Vector3(.5f, .75f, .02f)));
        }
    }

    // ---------------------------------------------------------------- LEFT: bank block and shop-house
    static void BankBlock()
    {
        const float X0 = -797f, X1 = -781f, Front = 636f, Back = 624f;   // front faces +Z (the road); Casa Real Shrine ends at x -798
        float cx = (X0 + X1) * .5f, w = X1 - X0;
        Box("Wall", new Vector3(cx, 5.4f, (Front + Back) * .5f), new Vector3(w, 10.8f, Front - Back));
        Box("Trim", new Vector3(cx, 11.0f, Front - .2f), new Vector3(w + .2f, .6f, .4f));   // parapet
        // ground floor: blue bank front with glass and a white name band
        Box("Bank", new Vector3(cx, 1.8f, Front + .06f), new Vector3(w * .62f, 3.6f, .12f));
        Box("Glass", new Vector3(cx, 1.3f, Front + .14f), new Vector3(w * .5f, 2.3f, .06f));
        Box("SignCream", new Vector3(cx, 3.1f, Front + .14f), new Vector3(w * .55f, .7f, .06f));
        Box("Glass", new Vector3(X0 + 2.4f, 1.4f, Front + .05f), new Vector3(3.2f, 2.6f, .08f));
        Box("Glass", new Vector3(X1 - 2.4f, 1.4f, Front + .05f), new Vector3(3.2f, 2.6f, .08f));
        Box("Trim", new Vector3(cx, 3.75f, Front + .5f), new Vector3(w + .2f, .2f, 1.0f));   // thin canopy
        // floors 2 and 3: rows of windows with white frames (like the real left-side building)
        foreach (float y in new[] { 5.3f, 8.6f })
        {
            for (int i = 0; i < 5; i++)
            {
                float x = X0 + 1.7f + i * (w - 3.4f) / 4f;
                Box("Glass", new Vector3(x, y, Front + .03f), new Vector3(2.1f, 1.7f, .06f));
                Box("Trim", new Vector3(x, y - .95f, Front + .12f), new Vector3(2.3f, .12f, .22f));
                Box("Iron", new Vector3(x, y, Front + .07f), new Vector3(.05f, 1.7f, .03f));
            }
            Box("Trim", new Vector3(cx, y - 1.4f, Front + .08f), new Vector3(w, .25f, .16f));
        }
        Text("BANKO BAYAN", new Vector3(cx, 3.1f, Front + .2f), 0f, .32f, new Color(.08f, .2f, .5f));
        // rooftop water tank + aircon units (busy look)
        Add("Iron", cyl, Matrix4x4.TRS(new Vector3(X0 + 3f, 12.2f, Back + 3f), Quaternion.identity, new Vector3(1.6f, .8f, 1.6f)));
        Box("TrimBack", new Vector3(X1 - 3f, 11.7f, Back + 2f), new Vector3(1.2f, .8f, .8f));
    }

    static void ShopHouse()
    {
        const float X0 = -779f, X1 = -767f, Front = 636f, Back = 626f;
        float cx = (X0 + X1) * .5f, w = X1 - X0;
        Box("Wall", new Vector3(cx, 3.5f, (Front + Back) * .5f), new Vector3(w, 7f, Front - Back));
        Box("Trim", new Vector3(cx, 7.2f, Front - .2f), new Vector3(w + .2f, .5f, .4f));
        Box("Glass", new Vector3(cx, 1.4f, Front + .04f), new Vector3(w - 3f, 2.6f, .08f));
        Box("ShopRed", new Vector3(cx, 3.05f, Front + .1f), new Vector3(w - 2f, .7f, .1f));
        Text("TINDAHAN NI ALING NENA", new Vector3(cx, 3.05f, Front + .17f), 0f, .26f, Color.white);
        // balcony with a railing on the 2nd floor
        Box("Trim", new Vector3(cx, 3.6f, Front + .7f), new Vector3(w - 1f, .2f, 1.4f));
        Box("Trim", new Vector3(cx, 4.6f, Front + 1.35f), new Vector3(w - 1f, .1f, .08f));
        for (int i = 0; i < 20; i++) Box("Trim", new Vector3(X0 + 1f + i * (w - 2f) / 19f, 4.1f, Front + 1.35f), new Vector3(.08f, 1f, .08f));
        for (int i = 0; i < 3; i++) Box("Glass", new Vector3(X0 + 3f + i * (w - 6f) / 2f, 5.3f, Front + .03f), new Vector3(1.6f, 1.8f, .06f));
    }

    // ---------------------------------------------------------------- END of the street: the billiards building, its neighbour, the empty lot
    // DON's 2nd Street View (27 Nov): white 3-storey with balconies, a blue-awning bakeshop and a red-sign shop below (Codex's shop
    // fronts at x -838 stay in front), two scaffold billboards on the roof (Codex's) with a yellow BILLIARDS board on the tall one;
    // to its right a lower white building, then an empty lot with big trees, a tin-roof shed and street signs.
    const float EndFace = -838.7f;   // just behind Codex's shop fronts (x -838)
    static void BilliardsBuilding()
    {
        const float Z0 = 641.0f, Z1 = 659.0f, Back = -853f, Top = 8.3f;
        float zc = (Z0 + Z1) * .5f, d = EndFace - Back;
        Box("Wall", new Vector3(Back + d * .5f, Top * .5f, zc), new Vector3(d, Top, Z1 - Z0));
        Box("Trim", new Vector3(EndFace + .05f, Top + .25f, zc), new Vector3(.5f, .5f, Z1 - Z0 + .3f));   // parapet
        // floors 2 and 3: dark windows behind white balcony railings, along the whole front (the real building's balconies)
        foreach (float y in new[] { 3.4f, 6.0f })
        {
            for (float z = Z0 + 1.6f; z < Z1 - 1f; z += 2.7f) Box("Glass", new Vector3(EndFace + .02f, y + .9f, z), new Vector3(.06f, 1.5f, 1.9f));
            Box("Trim", new Vector3(EndFace + .55f, y, zc), new Vector3(1.1f, .18f, Z1 - Z0));        // balcony slab
            Box("Trim", new Vector3(EndFace + 1.05f, y + 1.0f, zc), new Vector3(.1f, .1f, Z1 - Z0));   // rail
            for (float z = Z0 + .2f; z <= Z1 - .1f; z += .32f) Box("Trim", new Vector3(EndFace + 1.05f, y + .5f, z), new Vector3(.07f, 1.0f, .07f));
        }
        // blue awning over the bakeshop half (Codex's blue shop is z 643..649), red trim over the other shop
        Add("Bank", cube, Matrix4x4.TRS(new Vector3(EndFace + .9f, 2.75f, 646f), Quaternion.Euler(0, 0, -18f), new Vector3(1.6f, .08f, 6.4f)));
        // (Codex's PASEO BAKERY sign stays the bakeshop's name)
        // the yellow BILLIARDS board on the taller scaffold (Codex's frame, z 650..655, y 8.4..12.4)
        Box("SignYellow", new Vector3(-839.25f, 10.3f, 652.5f), new Vector3(.12f, 1.5f, 3.6f));
        Text("BILLIARDS", new Vector3(-839.1f, 10.5f, 652.5f), 90f, .4f, new Color(.75f, .1f, .08f));
        Text("2ND FLOOR", new Vector3(-839.1f, 9.8f, 652.5f), 90f, .18f, new Color(.2f, .12f, .05f));
        // the lower white neighbour to its right
        const float N0 = 659.4f, N1 = 667.5f;
        // DON's photo: a plain white block almost as tall as the billiards building, few windows, set back a little
        const float NF = EndFace - .8f, NTop = 7.9f; float nd = NF - Back;
        Box("Wall", new Vector3(Back + nd * .5f, NTop * .5f, (N0 + N1) * .5f), new Vector3(nd, NTop, N1 - N0));
        Box("Trim", new Vector3(NF + .05f, NTop + .15f, (N0 + N1) * .5f), new Vector3(.4f, .3f, N1 - N0 + .2f));
        Box("Glass", new Vector3(NF + .02f, 1.3f, (N0 + N1) * .5f), new Vector3(.06f, 2.4f, 5.2f));
        Box("Glass", new Vector3(NF + .02f, 6.2f, N1 - 2f), new Vector3(.06f, 1.2f, 1.6f));
        Box("ShopRed", new Vector3(NF + .08f, 2.75f, (N0 + N1) * .5f), new Vector3(.08f, .5f, 6.4f));
    }

    /// <summary>Across the side street (where the old backdrop block stood, z 625..641): a cream 2-storey with a blue sign panel,
    /// like the blue-signed building at the far left of DON's photo.</summary>
    static void SideStreetBlock()
    {
        const float Z0 = 626f, Z1 = 640.4f, Back = -856f, Top = 9.2f;
        float zc = (Z0 + Z1) * .5f, d = EndFace - Back;
        Box("TrimBack", new Vector3(Back + d * .5f, Top * .5f, zc), new Vector3(d, Top, Z1 - Z0));
        Box("Trim", new Vector3(EndFace + .05f, Top + .2f, zc), new Vector3(.4f, .4f, Z1 - Z0 + .2f));
        Box("Glass", new Vector3(EndFace + .02f, 1.3f, zc), new Vector3(.06f, 2.4f, Z1 - Z0 - 3f));
        Box("Bank", new Vector3(EndFace + .08f, 2.9f, zc), new Vector3(.1f, .8f, Z1 - Z0 - 2f));
        for (float z = Z0 + 2f; z < Z1 - 1f; z += 3.2f) Box("Glass", new Vector3(EndFace + .02f, 4.6f, z), new Vector3(.06f, 1.4f, 2.0f));
        // its north face, seen down Paseo past the corner
        for (float x = Back + 2f; x < EndFace - 1f; x += 3.4f) foreach (float y in new[] { 4.6f, 7.6f }) Box("Glass", new Vector3(x, y, Z1 + .02f), new Vector3(2.0f, 1.4f, .06f));
        foreach (float y in new[] { 4.6f, 7.6f }) for (float z = Z0 + 2f; z < Z1 - 1f; z += 3.2f) Box("Glass", new Vector3(EndFace + .02f, y, z), new Vector3(.06f, 1.4f, 2.0f));
        // behind it (DON's red circle): a second, older 2-storey house-shop with a red-brown roof
        const float A0 = 608f, A1 = 624.5f; float ad = EndFace - .5f - Back;
        Box("Wall", new Vector3(Back + ad * .5f, 3.2f, (A0 + A1) * .5f), new Vector3(ad, 6.4f, A1 - A0));
        HipRoof("Roof", new Vector3(Back + ad * .5f, 6.4f, (A0 + A1) * .5f), A1 - A0 + 1.2f > ad + 1.2f ? ad + 1.2f : ad + 1.2f, A1 - A0 + 1.2f, 2.2f);
        Box("Glass", new Vector3(EndFace - .48f, 1.3f, (A0 + A1) * .5f), new Vector3(.06f, 2.4f, 8f));
        for (float z = A0 + 2.5f; z < A1 - 1f; z += 3.6f) Box("Glass", new Vector3(EndFace - .48f, 4.4f, z), new Vector3(.06f, 1.3f, 1.8f));
        Box("SignYellow", new Vector3(EndFace - .42f, 2.85f, (A0 + A1) * .5f), new Vector3(.08f, .55f, 7f));
        Text("SARI-SARI STORE", new Vector3(EndFace - .36f, 2.85f, (A0 + A1) * .5f), 90f, .22f, new Color(.6f, .1f, .08f));
    }

    static void EmptyLot()
    {
        // packed-dirt lot behind Codex's fence (fence at z 659, x -829..-814)
        Box("Dirt", new Vector3(-828f, .03f, 668.5f), new Vector3(20f, .06f, 15f));
        // a tin-roof shed (rusty roof, dark open front) in the lot's corner
        Vector3 s = new Vector3(-833.5f, 0f, 664.5f);
        Box("Wood", s + new Vector3(0, 1.1f, 1.4f), new Vector3(3.2f, 2.2f, .12f));       // back wall
        foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -1.3f, 1.3f }) Box("Wood", s + new Vector3(x, 1.1f, z), new Vector3(.14f, 2.4f, .14f));
        Add("Roof", cube, Matrix4x4.TRS(s + new Vector3(0, 2.45f, 0), Quaternion.Euler(-10f, 0, 0), new Vector3(3.8f, .06f, 3.4f)));
        Box("Capiz", s + new Vector3(-1.5f, .6f, 0), new Vector3(.08f, 1.2f, 2.6f));        // side sheet
        // street-name signs on a pole at the corner (white plates, like the real ones)
        Vector3 p = new Vector3(-820.6f, 0f, 660.9f);
        Box("Iron", p + new Vector3(0, 1.6f, 0), new Vector3(.08f, 3.2f, .08f));
        Box("Lattice", p + new Vector3(-.55f, 2.95f, 0), new Vector3(1.1f, .32f, .04f));
        Box("Lattice", p + new Vector3(0, 2.55f, -.5f), new Vector3(.04f, .3f, 1.0f));
        Text("PASEO DEL CONGRESO", p + new Vector3(-.55f, 2.95f, -.03f), 180f, .09f, new Color(.1f, .2f, .45f));
    }
    static int LotProps(Transform holder)
    {
        var g = new GameObject("LotTrees").transform; g.SetParent(holder, false);
        int n = 0;
        // big shady trees filling the lot (the real lot is a mass of green)
        n += Prefab(g, "Assets/MalolosRush/Art/RoadKit/Backdrop_TreeClump_Mango/Prefabs/Backdrop_TreeClump_Mango.prefab", new Vector3(-829f, 0f, 674f), 20f);
        const string Shade = "Assets/MalolosRush/Art/Construction/FlyoverWorksite_v05/Con_ShadeTree/Prefabs/Con_ShadeTree.prefab";
        foreach (var t in new[] { new Vector4(-836.5f, 668.5f, 1.7f, 40f), new Vector4(-824f, 667.5f, 1.5f, 150f), new Vector4(-830f, 662.8f, 1.25f, 260f) })
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Shade); if (src == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, g);
            go.transform.position = new Vector3(t.x, 0f, t.y); go.transform.rotation = Quaternion.Euler(0, t.w, 0) * go.transform.rotation; go.transform.localScale *= t.z;
            StripColliders(go); n++;
        }
        return n;
    }

    // ---------------------------------------------------------------- wires
    static void Wires()
    {
        // extra sagging lines from the poles (north edge, z 657.3) across the street to the left buildings, plus long runs
        float[] poles = { -814.1f, -799.0f, -783.8f, -768.6f };
        foreach (float px in poles)
        {
            Sag(new Vector3(px, 9.6f, 657.3f), new Vector3(px - 1.5f, 8.6f, 636.3f), .7f);
            Sag(new Vector3(px, 9.1f, 657.3f), new Vector3(px + 2.0f, 7.4f, 636.3f), .9f);
        }
        for (int i = 0; i < poles.Length - 1; i++)
        {
            Sag(new Vector3(poles[i], 8.4f, 657.5f), new Vector3(poles[i + 1], 8.4f, 657.5f), .6f);
            Sag(new Vector3(poles[i], 7.9f, 657.1f), new Vector3(poles[i + 1], 7.9f, 657.1f), .8f);
        }
    }
    /// <summary>DON's red lines (27 Nov, "with pole"): the real corner has a tall concrete pole with transformer cans and a tangle of
    /// cables drooping across the right half of the billiards building. Pole on the lot corner's sidewalk, never on the road.</summary>
    static void CornerPole()
    {
        var p = new Vector3(-836.8f, 0f, 660.6f);
        Add("Pole", cyl, Matrix4x4.TRS(p + new Vector3(0, 6.2f, 0), Quaternion.identity, new Vector3(.36f, 6.2f, .36f)));
        foreach (float y in new[] { 10.6f, 9.7f }) Box("Pole", p + new Vector3(0, y, 0), new Vector3(.18f, .16f, 2.6f));       // crossarms
        foreach (var o in new[] { new Vector3(.45f, 8.3f, .35f), new Vector3(.45f, 8.3f, -.35f), new Vector3(-.4f, 7.4f, 0) })
            Add("Iron", cyl, Matrix4x4.TRS(p + o, Quaternion.identity, new Vector3(.55f, .45f, .55f)));                        // transformer cans
        Box("SignYellow", p + new Vector3(.2f, 2.6f, 0), new Vector3(.05f, .7f, .25f));                                           // pole tag
        Vector3 top1 = p + new Vector3(0, 10.6f, 1.2f), top2 = p + new Vector3(0, 10.6f, -1.2f), mid = p + new Vector3(0, 9.7f, 0);
        // along Paseo to the existing pole at x -814.1 and down Bank of Commerce Rd to the pole at z 634
        Sag(top1, new Vector3(-814.1f, 9.6f, 657.3f), .9f); Sag(mid, new Vector3(-814.1f, 8.8f, 657.3f), 1.2f);
        Sag(top2, new Vector3(-837.3f, 9.6f, 634f), .8f); Sag(mid, new Vector3(-837.3f, 8.6f, 634f), 1.3f);
        // service drops into the billiards building and its neighbour (the drooping lines DON drew)
        foreach (var t in new[] { new Vector3(-838.6f, 7.6f, 657f), new Vector3(-838.6f, 7.2f, 654.5f), new Vector3(-838.6f, 6.8f, 652f), new Vector3(-838.6f, 5.2f, 656f),
                                  new Vector3(-839.4f, 6.6f, 661f), new Vector3(-839.4f, 5.6f, 664f), new Vector3(-838.6f, 4.6f, 650.5f) })
            Sag(t.y > 6f ? top2 : mid, t, 1.1f + (t.z % 2f) * .3f);
        // a slack cable loop hanging down the pole (the messy bundle of the real one)
        Sag(p + new Vector3(.25f, 8.8f, .1f), p + new Vector3(.25f, 6.2f, -.2f), -.6f);
        Sag(p + new Vector3(-.25f, 9.0f, 0f), p + new Vector3(-.3f, 5.6f, .3f), -.8f);
    }

    static void Sag(Vector3 a, Vector3 b, float sag)
    {
        const int N = 8; Vector3 prev = a;
        for (int i = 1; i <= N; i++)
        {
            float t = i / (float)N; var p = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t);
            var d = p - prev; Add("Wire", cyl, Matrix4x4.TRS((p + prev) * .5f, Quaternion.FromToRotation(Vector3.up, d), new Vector3(.035f, d.magnitude * .5f, .035f)));
            prev = p;
        }
    }

    // ---------------------------------------------------------------- props (prefabs / car models)
    static int Props(Transform holder)
    {
        var g = new GameObject("Props").transform; g.SetParent(holder, false);
        int n = 0;
        // south curb (z 642.7): eastbound side, cars face +X (yaw -90 with this FBX); gaps avoid the solar lights at x -769 and -799 and the corner at -821.5
        n += Car(g, "Parked_SUV", "CarWhite", new Vector3(-812.5f, 0, 642.75f), -90f);
        n += Car(g, "Parked_Sedan", "CarSilver", new Vector3(-806.0f, 0, 642.7f), -90f);
        n += Car(g, "Parked_Sedan", "CarOrange", new Vector3(-787.5f, 0, 642.7f), -90f);
        n += Car(g, "Parked_SUV", "CarGrey", new Vector3(-780.5f, 0, 642.75f), -90f);
        // north curb (z 657.2): cars face -X, between the poles at -814.1 / -799 / -783.8
        n += Car(g, "Parked_SUV", "CarWhite", new Vector3(-806.6f, 0, 656.75f), 90f);
        n += Car(g, "Parked_Sedan", "CarDark", new Vector3(-791.4f, 0, 656.8f), 90f);
        // motorcycle row on the north sidewalk in front of the heritage shops, and two tricycles by the bank
        n += Prefab(g, "Assets/MalolosRush/Art/Obstacles/PublicMarket_v01/PM_W02_MotorcycleRow.fbx", new Vector3(-798f, .15f, 660.4f), 0f);
        const string Tri = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
        n += Prefab(g, Tri, new Vector3(-795.5f, 0, 642.9f), 90f);
        n += Prefab(g, Tri, new Vector3(-776.0f, 0, 642.9f), 90f);
        // a yellow standee at the bank
        // (the palm on the left is Casa Real's own, so none is added here)
        var st = new GameObject("YellowStandee").transform; st.SetParent(g, false); st.position = new Vector3(-786.5f, .15f, 638.6f);
        Prim(st, "Iron", new Vector3(0, .9f, 0), new Vector3(.06f, 1.8f, .06f));
        Prim(st, "SignYellow", new Vector3(0, 1.35f, 0), new Vector3(.8f, 1.1f, .04f));
        Prim(st, "Iron", new Vector3(0, .03f, 0), new Vector3(.6f, .06f, .4f));
        return n + 1;
    }
    static int Car(Transform g, string model, string body, Vector3 p, float yaw)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx"); if (src == null) return 0;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, g); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation;   // keep the FBX's Z-up fix
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string n = ms[i] != null ? ms[i].name : "Body";
                ms[i] = n.StartsWith("Body") ? M(body) : n.StartsWith("Glass") ? M("Glass") : n.StartsWith("Tyre") ? M("Tyre") : n.StartsWith("Rim") ? M("Rim")
                      : n.StartsWith("Light") ? M("Lamp") : n.StartsWith("Tail") ? M("Tail") : M("Iron");
            }
            r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        StripColliders(go); return 1;
    }
    static int Prefab(Transform g, string path, Vector3 p, float yaw)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (src == null) { Debug.LogWarning("Paseo bayan: missing " + path); return 0; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, g); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
        StripColliders(go); return 1;
    }
    static void StripColliders(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
    }
    static void Prim(Transform parent, string mat, Vector3 lp, Vector3 s)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(o.GetComponent<Collider>());
        o.transform.SetParent(parent, false); o.transform.localPosition = lp; o.transform.localScale = s; o.GetComponent<Renderer>().sharedMaterial = M(mat);
    }
    static void Text(string s, Vector3 p, float yaw, float size, Color c)
    {
        var go = new GameObject("Sign " + s); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, 180f + yaw, 0);
        pendingText.Add(go);
        var tm = go.AddComponent<TextMesh>(); tm.text = s; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.fontSize = 64; tm.characterSize = size * .25f; tm.color = c; tm.fontStyle = FontStyle.Bold;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
    }
    static readonly List<GameObject> pendingText = new List<GameObject>();

    // ---------------------------------------------------------------- mesh helpers
    static void Box(string mat, Vector3 c, Vector3 s, string alt = null) { Add(alt ?? mat, cube, Matrix4x4.TRS(c, Quaternion.identity, s)); }
    static void Ball(string mat, Vector3 c, Vector3 s) { Add(mat, sphere, Matrix4x4.TRS(c, Quaternion.identity, s)); }
    static void Add(string mat, Mesh m, Matrix4x4 trs)
    {
        if (!parts.TryGetValue(mat, out var l)) parts[mat] = l = new List<CombineInstance>();
        l.Add(new CombineInstance { mesh = m, transform = trs });
    }
    /// <summary>Hip roof: rectangle base (centre c, size along X = lx, along Z = lz), ridge along X.</summary>
    static void HipRoof(string mat, Vector3 c, float lx, float lz, float h)
    {
        float hx = lx * .5f, hz = lz * .5f, r = hx - hz;
        var v = new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz), new Vector3(-r, h, 0), new Vector3(r, h, 0) };
        int[][] faces = { new[] { 0, 4, 5, 1 }, new[] { 2, 5, 4, 3 }, new[] { 1, 5, 2 }, new[] { 3, 4, 0 } };
        var verts = new List<Vector3>(); var tris = new List<int>();
        foreach (var f in faces)
        {
            int b = verts.Count; foreach (int i in f) verts.Add(v[i]);
            tris.AddRange(new[] { b, b + 1, b + 2 }); if (f.Length == 4) tris.AddRange(new[] { b, b + 2, b + 3 });
        }
        var m = new Mesh { name = "HipRoof" }; m.SetVertices(verts); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
        Add(mat, m, Matrix4x4.Translate(c));
        // the roof's underside (eave soffit) so it never looks hollow from the street
        Add("Trim", cube, Matrix4x4.TRS(c + Vector3.down * .03f, Quaternion.identity, new Vector3(lx, .06f, lz)));
    }

    static int Flush(Transform holder)
    {
        int n = 0;
        foreach (var kv in parts)
        {
            var mesh = new Mesh { name = "PaseoBayan_" + kv.Key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(kv.Value.ToArray(), true, true);
            // pivot at the bounds centre so LOD/culling and the world bend see the real position
            var ctr = mesh.bounds.center; var vs = mesh.vertices; for (int i = 0; i < vs.Length; i++) vs[i] -= ctr; mesh.vertices = vs; mesh.RecalculateBounds();
            string path = Art + "Meshes/PaseoBayan_" + kv.Key + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {   // refill the saved mesh in place (CopySerialized left stale GPU buffers when the vertex count changed: a giant red sheet)
                existing.Clear(); existing.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                existing.SetVertices(mesh.vertices); existing.SetNormals(mesh.normals); existing.SetUVs(0, mesh.uv);
                existing.SetTriangles(mesh.triangles, 0); existing.RecalculateBounds(); existing.UploadMeshData(false);
                EditorUtility.SetDirty(existing); Object.DestroyImmediate(mesh); mesh = existing;
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject("Mesh_" + kv.Key); go.transform.SetParent(holder, false); go.transform.position = ctr;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = M(kv.Key);
            mr.shadowCastingMode = kv.Key == "Wire" || kv.Key == "Lattice" || kv.Key == "Iron" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            n++;
        }
        var signs = new GameObject("Signs").transform; signs.SetParent(holder, false);
        foreach (var t in pendingText) t.transform.SetParent(signs, true);
        pendingText.Clear();
        AssetDatabase.SaveAssets();
        return n;
    }

    // ---------------------------------------------------------------- materials (URP Lit, like Codex's CasaRealBend set)
    static Material M(string key)
    {
        if (mats.TryGetValue(key, out var m)) return m;
        string path = Art + "PaseoBayan_" + key + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            if (key == "Glass") { m = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/CasaRealBend/Dark shop glass.mat"); if (m != null) { mats[key] = m; return m; } }
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path);
        }
        Color c; float smooth = .2f;
        switch (key)
        {
            case "Wall": c = new Color(.93f, .92f, .88f); break;          // white-washed walls
            case "Trim": c = new Color(.97f, .96f, .92f); break;
            case "TrimBack": c = new Color(.82f, .80f, .74f); break;
            case "Capiz": c = new Color(.20f, .19f, .18f); break;         // dark gaps behind the white lattice
            case "Lattice": c = new Color(.98f, .97f, .94f); break;
            case "Roof": c = new Color(.55f, .26f, .18f); break;          // red-brown corrugated roof
            case "Iron": c = new Color(.13f, .13f, .14f); smooth = .35f; break;
            case "Wire": c = new Color(.05f, .05f, .05f); break;
            case "Wood": c = new Color(.36f, .23f, .13f); break;
            case "Pole": c = new Color(.70f, .69f, .66f); break;
            case "Dirt": c = new Color(.52f, .43f, .31f); break;
            case "SignCream": c = new Color(.98f, .94f, .82f); break;
            case "SignYellow": c = new Color(.98f, .80f, .12f); break;
            case "Bank": c = new Color(.10f, .26f, .62f); smooth = .4f; break;
            case "ShopRed": c = new Color(.78f, .14f, .12f); break;
            case "Bougain": c = new Color(.86f, .18f, .55f); break;
            case "Leaf": c = new Color(.27f, .52f, .22f); break;
            case "Glass": c = new Color(.10f, .12f, .15f); smooth = .7f; break;
            case "CarWhite": c = new Color(.93f, .93f, .94f); smooth = .6f; break;
            case "CarSilver": c = new Color(.72f, .73f, .75f); smooth = .6f; break;
            case "CarGrey": c = new Color(.36f, .37f, .39f); smooth = .6f; break;
            case "CarDark": c = new Color(.17f, .18f, .20f); smooth = .6f; break;
            case "CarOrange": c = new Color(.88f, .42f, .12f); smooth = .6f; break;
            case "Tyre": c = new Color(.05f, .05f, .05f); break;
            case "Rim": c = new Color(.62f, .63f, .65f); smooth = .5f; break;
            case "Lamp": c = new Color(1f, .96f, .82f); break;
            case "Tail": c = new Color(.72f, .06f, .05f); break;
            default: c = Color.magenta; break;
        }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m);
        mats[key] = m; return m;
    }
}
