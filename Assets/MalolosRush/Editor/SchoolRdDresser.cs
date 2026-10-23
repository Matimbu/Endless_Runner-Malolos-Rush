#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// The right side of School Rd (south of it in the game frame), from DON's Street Views (21 Oct): from the Gat Damaso
    /// corner, the high school behind a chipped dark-green wall with a white grille (cream/yellow two-storey blocks, green
    /// roofs, a statue on a stone pedestal at the side gate, the white arch gate with a tricycle line and green canopy), then
    /// the sports complex behind a white wall with a blue base (navy gates, the long gym, open field, track oval, tennis
    /// courts) up to the viaduct at MacArthur. Fictional names. Blockout from primitives; trees fill the gaps.
    /// Only Tools/Malolos Rush/Dress School Rd builds it (Build Route leaves it alone, so hand edits survive).
    /// </summary>
    public static class SchoolRdDresser
    {
        const string HolderName = "Zone_SchoolRd";
        const string Kit = "Assets/MalolosRush/Art/RoadKit/";
        const string MatRoot = "Assets/MalolosRush/Art/RoadKit/SchoolRd/";
        const string TrikePath = "Assets/MalolosRush/Art/Vehicles/FleetMobile/Vehicles/Tricycle_Green_SideDoor/Prefabs/Tricycle_Green_SideDoor_Mobile.prefab";
        const float WallOff = 9.5f;                       // wall line, metres off the School Rd centre line
        static float X0 => Corners[SchoolRdLeg].p.x + 10f;   // from the Gat Damaso corner ..
        const float X1 = -32f;                                // .. to just before the viaduct
        static float Zw => SchoolZ - WallOff;
        static Transform root;

        [MenuItem("Tools/Malolos Rush/Dress School Rd")]
        static void Menu()
        {
            var old = GameObject.Find(HolderName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(HolderName).transform;
            if (!AssetDatabase.IsValidFolder(MatRoot.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/MalolosRush/Art/RoadKit", "SchoolRd");
            CornerHouse(X0, X0 + HouseLen);               // a small house first, so the school isn't right at the turn (DON, 21 Oct)
            float s0 = X0 + HouseLen + 4f, split = s0 + 115f;   // school, then the sports complex
            School(s0, split);
            Complex(split + 5f, X1);
            MiddleBarriers(X0 + 6f, 8);
            LeftSide();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            Debug.Log($"School Rd dressed: school x {s0:F0}..{split:F0}, complex {split + 5f:F0}..{X1:F0}");
        }

        const float HouseLen = 14f;

        // ---------------- a small single-storey house with a low fence at the corner
        static void CornerHouse(float a, float b)
        {
            var g = Group("CornerHouse");
            Material wall = Mat("M_SR_HousePeach", new Color(.96f, .78f, .62f)), roof = Mat("M_SR_RoofRed", new Color(.7f, .25f, .2f)),
                     dark = Mat("M_SR_Window", new Color(.16f, .18f, .2f)), fence = Mat("M_SR_White", new Color(.96f, .96f, .94f));
            House(g, "House", a + 2f, b - 2f, 8f, 3.2f, wall, roof, dark, 3f);
            Box(g, "LowFence", new Vector3((a + b) / 2, .5f, Zw), new Vector3(b - a, 1f, .15f), fence);
            Prefab(g, $"{Kit}Backdrop_TreeClump_Mango/Prefabs/Backdrop_TreeClump_Mango.prefab", new Vector3(a + 1f, 0, Zw - 6f), Vector3.forward);
        }

        // ---------------- yellow jersey barriers down the middle lane with a TRUCK BUS DO NOT ENTER sign at the head
        // (DON's Street View, 21 Oct): a real obstacle the runner has to dodge
        static void MiddleBarriers(float x0, int count)
        {
            var g = Group("MiddleBarriers");
            g.tag = "Obstacle";
            g.gameObject.layer = LayerMask.NameToLayer("Obstacle");
            const float len = 2f;
            for (int i = 0; i < count; i++)
            {
                var jb = Prefab(g, $"{Kit}Obs_JerseyBarrier/Prefabs/Obs_JerseyBarrier.prefab", new Vector3(x0 + len / 2 + i * len, 0, SchoolZ), Vector3.forward);
                foreach (var r in jb.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat("M_SR_BarrierYellow", new Color(.95f, .78f, .2f));
            }
            Material white = Mat("M_SR_White", new Color(.96f, .96f, .94f)), red = Mat("M_SR_SignRed", new Color(.8f, .1f, .1f)),
                     grey = Mat("M_SR_Pole", new Color(.6f, .6f, .6f)), orange = Mat("M_SR_Orange", new Color(.95f, .6f, .1f));
            Box(g, "Sign_Pole", new Vector3(x0 - .3f, 1.2f, SchoolZ), new Vector3(.08f, 2.4f, .08f), grey);
            Box(g, "Sign_Board", new Vector3(x0 - .35f, 2f, SchoolZ), new Vector3(.05f, 1.1f, .8f), red);
            Box(g, "Sign_Face", new Vector3(x0 - .38f, 2f, SchoolZ), new Vector3(.02f, .95f, .68f), white);
            Prim(g, PrimitiveType.Cylinder, "Sign_Top", new Vector3(x0 - .3f, 2.75f, SchoolZ), new Vector3(.3f, .02f, .3f), orange).transform.rotation = Quaternion.Euler(0, 0, 90);
            var t = new GameObject("Sign_Text");
            t.transform.SetParent(g, false);
            t.transform.SetPositionAndRotation(new Vector3(x0 - .4f, 2f, SchoolZ), Quaternion.Euler(0, 90, 0));
            var tm = t.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = "TRUCK\nBUS\nDO NOT\nENTER"; tm.fontSize = 64; tm.characterSize = .028f;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(.8f, .1f, .1f); tm.fontStyle = FontStyle.Bold;
            t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            // one box collider over the whole row (as the game obstacles have), tagged Obstacle
            var bc = g.gameObject.AddComponent<BoxCollider>();
            float end = x0 + count * len;
            bc.center = new Vector3((x0 - .5f + end) / 2, .6f, SchoolZ);
            bc.size = new Vector3(end - x0 + .5f, 1.2f, 1.2f);
        }

        // ---------------- the left side (north in the game frame), from DON's aerial + Street Views (21 Oct): small houses
        // and sari-sari stores with two side-street mouths, a parish school near the MacArthur end, then a tricycle stand by a
        // green building under the viaduct. Built with the right-side helpers, then turned 180 deg about the road centre.
        static float Cx => (X0 + X1) / 2;
        static float B(float xWorld) => 2 * Cx - xWorld;      // world x on the left side -> build x on the right side

        static void LeftSide()
        {
            // DON's Street Views (21 Oct), from the viaduct end back towards Gat Damaso (world x):
            //   Holy Infant (mint hall, lime wall + grey grille, green gate with banner, blue site fence by the viaduct)
            //   -> Kampupot St -> cream two-storey row with caged stalls -> old tile-roof row with shutters
            //   -> gated driveway (yellow walls, maroon gate) -> Holy Spirit Academy (long yellow wall, maroon grille,
            //   red-roof gate pavilions, notice banners, shrubs, palms, big acacias) -> Montessori centre (4 storeys, slit
            //   windows, hedge band) -> Rufina Homes arch -> houses. Fictional names.
            var g = Group("LeftSide");
            Material dark = Mat("M_SR_Window", new Color(.16f, .18f, .2f)), white = Mat("M_SR_White", new Color(.96f, .96f, .94f)),
                     cream = Mat("M_SR_Cream", new Color(.95f, .9f, .72f)), roofG = Mat("M_SR_RoofGreen", new Color(.3f, .55f, .42f)),
                     roofR = Mat("M_SR_RoofRed", new Color(.7f, .25f, .2f)), roofB = Mat("M_SR_RoofBlue", new Color(.2f, .35f, .7f)),
                     lime = Mat("M_SR_Lime", new Color(.55f, .85f, .3f)), mint = Mat("M_SR_MintHall", new Color(.62f, .86f, .66f)),
                     grey = Mat("M_SR_GreyGrille", new Color(.55f, .6f, .62f)), gateG = Mat("M_SR_GateDarkGreen", new Color(.25f, .45f, .25f)),
                     blueFence = Mat("M_SR_BlueSheet", new Color(.12f, .22f, .6f)), concrete = Mat("M_SR_Concrete", new Color(.72f, .71f, .68f)),
                     ochre = Mat("M_SR_Ochre", new Color(.9f, .76f, .38f)), maroon = Mat("M_SR_Maroon", new Color(.5f, .14f, .14f)),
                     tile = Mat("M_SR_TileBrown", new Color(.45f, .25f, .2f)), shutter = Mat("M_SR_Shutter", new Color(.55f, .55f, .58f)),
                     peach = Mat("M_SR_Peach", new Color(.86f, .58f, .45f)), hedge = Mat("M_SR_Hedge", new Color(.2f, .5f, .22f)),
                     banner = Mat("M_SR_BannerGreen", new Color(.3f, .6f, .2f)), notice = Mat("M_SR_Notice", new Color(.95f, .95f, .92f)),
                     canopy = Mat("M_SR_Canopy", new Color(.35f, .55f, .4f));
            Material[] walls =
            {
                Mat("M_SR_HousePeach", new Color(.96f, .78f, .62f)), Mat("M_SR_HouseMint", new Color(.7f, .88f, .78f)),
                Mat("M_SR_HouseSky", new Color(.68f, .8f, .93f)), Mat("M_SR_HouseLilac", new Color(.82f, .74f, .9f)),
                Mat("M_SR_Yellow", new Color(.93f, .8f, .45f)), cream,
            };
            Material[] roofs = { roofR, roofG, roofB };

            // --- Holy Infant (x -32..-62): blue site fence by the viaduct, then the mint hall behind a lime wall
            Box(g, "SiteFence", new Vector3(B(-35f), 1.3f, Zw), new Vector3(6f, 2.6f, .1f), blueFence);
            House(g, "HolyInfant_Hall", B(-40f), B(-62f), 14f, 8.5f, mint, roofG, dark, 3f);
            Label(g, "HOLY INFANTE SCHOOL", new Vector3(B(-51f), 6.6f, Zw - 2.9f), .1f, new Color(.45f, .45f, .45f));
            Wall(g, B(-50f), B(-38f), 2f, lime, grey);
            Wall(g, B(-62f), B(-56f), 2f, lime, grey);
            Box(g, "HolyInfant_Gate", new Vector3(B(-53f), 1.1f, Zw), new Vector3(6f, 2.2f, .15f), gateG);
            Box(g, "HolyInfant_Banner", new Vector3(B(-53f), 3.4f, Zw + .1f), new Vector3(6f, 2.4f, .05f), banner);
            Label(g, "40 YEARS", new Vector3(B(-53f), 3.4f, Zw + .2f), .09f, new Color(.98f, .85f, .2f));
            Box(g, "Announcement", new Vector3(B(-45f), 3.6f, Zw + .1f), new Vector3(2.4f, 1.8f, .08f), notice);
            Label(g, "ANNOUNCEMENT", new Vector3(B(-45f), 4.25f, Zw + .2f), .03f, new Color(.15f, .35f, .2f));
            for (int i = 0; i < 3; i++) Prefab(g, TrikePath, new Vector3(B(-44f - i * 3.2f), 0, Zw + 5.2f), Vector3.left);

            // --- Kampupot St mouth (x -62..-70)
            Ground(g, "KampupotSt", B(-62f), B(-70f), Zw - 14f, Zw + 1.5f, concrete);

            // --- cream two-storey row, green roof, caged stalls on the ground floor (x -70..-95)
            House(g, "CreamRow", B(-70f), B(-95f), 9f, 6.2f, cream, roofG, dark, 1.5f);
            Box(g, "CreamRow_Awning", new Vector3(B(-82.5f), 2.8f, Zw + .3f), new Vector3(25f, .12f, 2.2f), canopy);
            for (float x = -72f; x > -94f; x -= 4f) Box(g, "Cage", new Vector3(B(x), 1.2f, Zw - .5f), new Vector3(3.6f, 2.4f, .05f), grey);

            // --- old single-storey row, brown tile roof, shutters (x -95..-118)
            House(g, "TileRow", B(-95f), B(-118f), 8f, 3.4f, ochre, tile, dark, 1.5f);
            for (float x = -97f; x > -117f; x -= 4f) Box(g, "Shutter", new Vector3(B(x), 1.4f, Zw - 1.45f), new Vector3(3.6f, 2.6f, .05f), shutter);

            // --- gated driveway: yellow wall stubs, maroon gate, NO STICKER ENTRY (x -118..-126)
            Box(g, "Drive_WallL", new Vector3(B(-119f), 1.2f, Zw), new Vector3(2f, 2.4f, .3f), ochre);
            Box(g, "Drive_WallR", new Vector3(B(-125f), 1.2f, Zw), new Vector3(2f, 2.4f, .3f), ochre);
            Box(g, "Drive_Gate", new Vector3(B(-122f), 1.1f, Zw - 2f), new Vector3(4f, 2.2f, .1f), maroon);
            Ground(g, "Drive", B(-120f), B(-124f), Zw - 10f, Zw + 1.5f, concrete);
            Box(g, "NoSticker_Sign", new Vector3(B(-119.5f), 1.1f, Zw + 1f), new Vector3(.9f, .6f, .05f), white);

            // --- Holy Spirit Academy (x -126..-186): yellow wall + maroon grille, two red-roof gate pavilions,
            //     notice banners on a frame above the wall, shrubs, palms; cream school with red roof behind
            float h0 = -126f, h1 = -186f;
            Wall(g, B(-138f), B(h0), 2f, ochre, maroon);
            Wall(g, B(-168f), B(-144f), 2f, ochre, maroon);
            Wall(g, B(h1), B(-174f), 2f, ochre, maroon);
            foreach (var px in new[] { -141f, -171f })
            {
                Box(g, "HSA_Gate", new Vector3(B(px), 1.2f, Zw), new Vector3(6f, 2.4f, .1f), maroon);
                Box(g, "HSA_PavilionRoof", new Vector3(B(px), 3.4f, Zw + .4f), new Vector3(7f, .2f, 3.2f), roofR);
                Box(g, "HSA_PavilionPostL", new Vector3(B(px - 3f), 1.7f, Zw + 1.8f), new Vector3(.15f, 3.4f, .15f), maroon);
                Box(g, "HSA_PavilionPostR", new Vector3(B(px + 3f), 1.7f, Zw + 1.8f), new Vector3(.15f, 3.4f, .15f), maroon);
            }
            House(g, "HSA_School", B(-130f), B(-182f), 14f, 6.8f, cream, roofR, dark, 6f);
            Box(g, "HSA_BannerFrame", new Vector3(B(-155f), 4.3f, Zw - .6f), new Vector3(26f, 2.6f, .08f), notice);
            Label(g, "ADMISSION IS ONGOING", new Vector3(B(-146f), 4.9f, Zw - .5f), .04f, new Color(.7f, .15f, .1f));
            Box(g, "HSA_SignBoard", new Vector3(B(-162f), 4f, Zw - 1.2f), new Vector3(4f, 2.4f, .1f), white);
            Label(g, "HOLY SPIRITU ACADEMY", new Vector3(B(-162f), 4.5f, Zw - 1.1f), .035f, new Color(.5f, .14f, .14f));
            for (float x = h0 - 3f; x > h1; x -= 3.5f)
                Prim(g, PrimitiveType.Sphere, "Shrub", new Vector3(B(x), .6f, Zw + .7f), new Vector3(1.4f, 1.2f, 1.2f), hedge);
            foreach (var px in new[] { -150f, -158f, -178f })
                Prefab(g, $"{Kit}Backdrop_TreeClump_Palm/Prefabs/Backdrop_TreeClump_Palm.prefab", new Vector3(B(px), 0, Zw - 3f), Vector3.forward);

            // --- Montessori centre, 4 storeys (x -188..-204)
            float m0 = -188f, m1 = -204f, mz = Zw - 9f;
            Box(g, "Montessori", new Vector3(B((m0 + m1) / 2), 7f, mz), new Vector3(16f, 14f, 14f), white);
            Box(g, "Montessori_Peach", new Vector3(B(m1 + 3.5f), 7f, mz + 7.05f), new Vector3(6f, 9f, .1f), peach);
            Box(g, "Montessori_Eave", new Vector3(B((m0 + m1) / 2), 14.2f, mz), new Vector3(17.5f, .4f, 15.5f), peach);
            Box(g, "Montessori_Band", new Vector3(B((m0 + m1) / 2), 10.5f, mz + 7.2f), new Vector3(16.5f, .3f, .4f), dark);
            for (int i = 0; i < 4; i++)
                Box(g, "SlitWindow", new Vector3(B(m0 - 1.5f - i * 2.2f), 7.5f, mz + 7.06f), new Vector3(.8f, 6f, .05f), dark);
            Box(g, "Montessori_Hedge", new Vector3(B((m0 + m1) / 2), 2.6f, mz + 7.1f), new Vector3(16f, 1.4f, .3f), hedge);
            Wall(g, B(m1), B(m0), .4f, white, white);
            Label(g, "GLOBAL MONTESSORI CENTER", new Vector3(B((m0 + m1) / 2), 3.6f, mz + 7.2f), .045f, new Color(.8f, .2f, .1f));

            // --- Rufina Homes arch over the side street (x -204..-214)
            float rx = -209f;
            Ground(g, "RufinaSt", B(rx + 5f), B(rx - 5f), Zw - 16f, Zw + 1.5f, concrete);
            Box(g, "Rufina_PostL", new Vector3(B(rx + 4.5f), 2.5f, Zw), new Vector3(.6f, 5f, .6f), white);
            Box(g, "Rufina_PostR", new Vector3(B(rx - 4.5f), 2.5f, Zw), new Vector3(.6f, 5f, .6f), white);
            Box(g, "Rufina_Beam", new Vector3(B(rx), 5.2f, Zw), new Vector3(9.6f, .5f, .4f), grey);
            Label(g, "RUFINA HOMES", new Vector3(B(rx), 5.2f, Zw + .25f), .07f, new Color(.2f, .55f, .3f));

            // --- houses from Rufina to Gat Damaso
            int k = 0;
            for (float x = -216f; ; k++)
            {
                float w = 8f + (k * 37 % 5);
                if (x - w < X0 + 2f) break;
                House(g, "House", B(x), B(x - w), 8f, k % 3 != 1 ? 5.8f : 3.2f, walls[k % walls.Length], roofs[k % roofs.Length], dark, 2.5f);
                Box(g, "Gate", new Vector3(B(x - w / 2), .7f, Zw), new Vector3(w - .4f, 1.4f, .15f), k % 2 == 0 ? white : concrete);
                if (k % 3 == 2) Box(g, "SariSari_Canopy", new Vector3(B(x - w / 2), 2.5f, Zw + 1.2f), new Vector3(w * .7f, .12f, 2.4f), canopy);
                x -= w + .6f;
            }

            // --- big acacias (iconic wide canopies) along the left wall line
            foreach (var tx in new[] { -66f, -110f, -133f, -152f, -165f, -183f, -230f, -255f })
                Acacia(g, new Vector3(B(tx), 0, Zw - 1.5f), 1f + ((int)(-tx) % 3) * .1f);

            // turn the whole group 180 deg about the road centre: it now lines the left side, fronts facing the road
            var pivot = new GameObject("LeftSidePivot").transform;
            pivot.SetParent(root, false);
            pivot.position = new Vector3(Cx, 0, SchoolZ);
            g.SetParent(pivot, true);
            pivot.rotation = Quaternion.Euler(0, 180, 0);
        }

        /// <summary>A big rain tree / acacia: short thick trunk, very wide flat canopy of three overlapping blobs.</summary>
        static void Acacia(Transform g, Vector3 p, float s)
        {
            Material bark = Mat("M_SR_Bark", new Color(.35f, .27f, .2f)), leafA = Mat("M_SR_LeafDark", new Color(.18f, .42f, .16f)),
                     leafB = Mat("M_SR_LeafMid", new Color(.28f, .55f, .2f));
            Prim(g, PrimitiveType.Cylinder, "Acacia_Trunk", p + new Vector3(0, 3f * s, 0), new Vector3(.9f, 3f, .9f) * s, bark);
            Prim(g, PrimitiveType.Sphere, "Acacia_Canopy", p + new Vector3(0, 7.5f * s, 0), new Vector3(14f, 4.5f, 12f) * s, leafA);
            Prim(g, PrimitiveType.Sphere, "Acacia_Canopy", p + new Vector3(3.5f, 8.6f, 1.5f) * s, new Vector3(9f, 3.5f, 8f) * s, leafB);
            Prim(g, PrimitiveType.Sphere, "Acacia_Canopy", p + new Vector3(-3.8f, 8.2f, -1f) * s, new Vector3(8f, 3.2f, 8f) * s, leafB);
        }

        // ---------------- the high school
        static void School(float a, float b)
        {
            var g = Group("HighSchool");
            Material green = Mat("M_SR_WallGreen", new Color(.13f, .33f, .24f)), grille = Mat("M_SR_Grille", new Color(.92f, .92f, .9f)),
                     cream = Mat("M_SR_Cream", new Color(.95f, .9f, .72f)), yellow = Mat("M_SR_Yellow", new Color(.93f, .8f, .45f)),
                     roof = Mat("M_SR_RoofGreen", new Color(.3f, .55f, .42f)), dark = Mat("M_SR_Window", new Color(.16f, .18f, .2f)),
                     gate = Mat("M_SR_GateLime", new Color(.55f, .72f, .35f)), white = Mat("M_SR_White", new Color(.96f, .96f, .94f)),
                     stone = Mat("M_SR_Stone", new Color(.62f, .5f, .4f)), statue = Mat("M_SR_Statue", new Color(.12f, .12f, .12f));
            float gate1 = a + 45f, arch = b - 22f;
            // wall + grille, with gaps for the two gates
            Wall(g, a, gate1 - 3f, 2.2f, green, grille);
            Wall(g, gate1 + 3f, arch - 4f, 2.2f, green, grille);
            Wall(g, arch + 4f, b, 2.2f, white, grille);
            Box(g, "SideGate", new Vector3(gate1, 1.1f, Zw), new Vector3(6f, 2.2f, .2f), gate);
            // statue on a stone pedestal just inside the side gate, flagpole beside it
            Box(g, "Pedestal", new Vector3(gate1, 1.4f, Zw - 3f), new Vector3(1.8f, 2.8f, 1.8f), stone);
            Box(g, "Statue_Body", new Vector3(gate1, 3.8f, Zw - 3f), new Vector3(.7f, 2f, .45f), statue);
            Prim(g, PrimitiveType.Sphere, "Statue_Head", new Vector3(gate1, 5.05f, Zw - 3f), Vector3.one * .45f, statue);
            Box(g, "Flagpole", new Vector3(gate1 + 2.5f, 5f, Zw - 2f), new Vector3(.12f, 10f, .12f), white);
            // two-storey blocks behind the wall
            House(g, "Block_Corner", a + 2f, a + 38f, 14f, 6.5f, yellow, roof, dark);
            House(g, "Block_Mid", gate1 + 6f, arch - 10f, 12f, 6.5f, cream, roof, dark);
            // white arch gate with the school name
            Box(g, "Arch_PostL", new Vector3(arch - 3.4f, 2.6f, Zw), new Vector3(1.2f, 5.2f, 1.2f), white);
            Box(g, "Arch_PostR", new Vector3(arch + 3.4f, 2.6f, Zw), new Vector3(1.2f, 5.2f, 1.2f), white);
            Box(g, "Arch_Beam", new Vector3(arch, 5.6f, Zw), new Vector3(8.4f, 1.2f, 1.4f), white);
            Label(g, "MARCELINO DEL PRADO NATIONAL HIGH SCHOOL", new Vector3(arch, 5.6f, Zw + .75f), .055f, new Color(.25f, .2f, .15f));
            // white/blue classroom block beside the arch (yellow sun fins)
            var blk = House(g, "Block_White", arch + 4f, b, 16f, 7f, white, Mat("M_SR_RoofBlue", new Color(.2f, .35f, .7f)), dark);
            for (float x = arch + 5f; x < b - 1f; x += 1.6f)
                Box(g, "Fin", new Vector3(x, 7.2f, Zw - 3.2f), new Vector3(.25f, .25f, 1.6f), yellow);
            // tricycle line + green canopy waiting shed by the arch
            Box(g, "Canopy", new Vector3(arch - 10f, 2.6f, Zw + 2.2f), new Vector3(8f, .15f, 3f), Mat("M_SR_Canopy", new Color(.35f, .55f, .4f)));
            for (int i = 0; i < 4; i++) Prefab(g, TrikePath, new Vector3(arch - 16f + i * 3.2f, 0, Zw + 5.2f), Vector3.right);
            Trees(g, a + 8f, b, 18f, Zw - 30f);
        }

        // ---------------- the sports complex
        static void Complex(float a, float b)
        {
            var g = Group("SportsComplex");
            Material white = Mat("M_SR_White", new Color(.96f, .96f, .94f)), blue = Mat("M_SR_WallBlue", new Color(.12f, .25f, .7f)),
                     navy = Mat("M_SR_Navy", new Color(.16f, .15f, .35f)), dark = Mat("M_SR_Window", new Color(.16f, .18f, .2f)),
                     mint = Mat("M_SR_Mint", new Color(.55f, .82f, .72f)), sand = Mat("M_SR_Sand", new Color(.78f, .72f, .58f)),
                     track = Mat("M_SR_Track", new Color(.66f, .33f, .27f)), field = Mat("M_SR_Field", new Color(.45f, .62f, .32f)),
                     court = Mat("M_SR_Court", new Color(.3f, .5f, .7f)), fence = Mat("M_SR_FenceGreen", new Color(.2f, .4f, .3f));
            float gate1 = a + 50f, gate2 = b - 30f;
            WallBlue(g, a, gate1 - 4f, white, blue, navy);
            WallBlue(g, gate1 + 4f, gate2 - 4f, white, blue, navy);
            WallBlue(g, gate2 + 4f, b, white, blue, navy);
            Box(g, "Gate1", new Vector3(gate1, 1f, Zw), new Vector3(8f, 2f, .15f), navy);
            Box(g, "Gate2", new Vector3(gate2, 1f, Zw), new Vector3(8f, 2f, .15f), navy);
            // the long gym: white, navy roof band, mint balcony stripe, name on the front
            float gx0 = a + 4f, gx1 = gate1 - 6f, gz = Zw - 20f;
            Box(g, "Gym", new Vector3((gx0 + gx1) / 2, 4.5f, gz), new Vector3(gx1 - gx0, 9f, 14f), white);
            Box(g, "Gym_RoofBand", new Vector3((gx0 + gx1) / 2, 9.3f, gz), new Vector3(gx1 - gx0 + .6f, .8f, 14.6f), navy);
            Box(g, "Gym_Balcony", new Vector3((gx0 + gx1) / 2, 4.6f, gz + 7.2f), new Vector3(gx1 - gx0, .3f, .8f), mint);
            for (float x = gx0 + 2f; x < gx1 - 1f; x += 3.5f)
            {
                Box(g, "Gym_Win", new Vector3(x, 2.4f, gz + 7.02f), new Vector3(1.6f, 1.2f, .05f), dark);
                Box(g, "Gym_Win", new Vector3(x, 6.8f, gz + 7.02f), new Vector3(2.4f, 1f, .05f), dark);
            }
            Label(g, "BULAKENYO SPORTS COMPLEX", new Vector3((gx0 + gx1) / 2, 8.4f, gz + 7.1f), .09f, navy.color);
            // forecourt seen through the gates (nothing further back: the runner never sees it, DON 21 Oct)
            Ground(g, "Forecourt", gate1 - 6f, gate2 + 6f, Zw - 20f, Zw - .5f, sand);
            // tennis courts by the viaduct end, behind a green chain-link fence
            float tx0 = gate2 + 6f, tx1 = b - 2f;
            Ground(g, "Courts", tx0, tx1, Zw - 34f, Zw - 4f, court);
            Box(g, "CourtFence_Front", new Vector3((tx0 + tx1) / 2, 2f, Zw - 4f), new Vector3(tx1 - tx0, 4f, .05f), fence);
            Trees(g, a + 6f, b, 16f, Zw - 50f);
        }

        // ---------------- helpers
        static void Wall(Transform g, float x0, float x1, float h, Material wall, Material grille)
        {
            if (x1 < x0) { float t = x0; x0 = x1; x1 = t; }     // mirrored left-side calls pass them reversed
            if (x1 - x0 < .1f) return;
            Box(g, "Wall", new Vector3((x0 + x1) / 2, h / 2, Zw), new Vector3(x1 - x0, h, .25f), wall);
            Box(g, "GrilleRail", new Vector3((x0 + x1) / 2, h + .7f, Zw), new Vector3(x1 - x0, .08f, .08f), grille);
            for (float x = x0 + .3f; x < x1; x += .45f)
                Box(g, "GrilleBar", new Vector3(x, h + .35f, Zw), new Vector3(.05f, .7f, .05f), grille);
        }

        static void WallBlue(Transform g, float x0, float x1, Material white, Material blue, Material navy)
        {
            if (x1 <= x0) return;
            Box(g, "Wall", new Vector3((x0 + x1) / 2, 1.1f, Zw), new Vector3(x1 - x0, 1.6f, .3f), white);
            Box(g, "WallBase", new Vector3((x0 + x1) / 2, .25f, Zw + .01f), new Vector3(x1 - x0, .5f, .32f), blue);
            for (float x = x0; x <= x1; x += 4f)
            {
                Box(g, "Post", new Vector3(x, 1.2f, Zw), new Vector3(.45f, 2.4f, .45f), white);
                Box(g, "PostBase", new Vector3(x, .25f, Zw), new Vector3(.47f, .5f, .47f), blue);
            }
        }

        static Transform House(Transform g, string name, float x0, float x1, float depth, float h, Material wall, Material roof, Material win, float back = 2f)
        {
            float zc = Zw - back - depth / 2, w = x1 - x0;
            var t = Box(g, name, new Vector3((x0 + x1) / 2, h / 2, zc), new Vector3(w, h, depth), wall).transform;
            float half = depth / 2 + .6f, pitch = 18f, slope = half / Mathf.Cos(pitch * Mathf.Deg2Rad);
            float rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * half / 2;
            Box(g, name + "_RoofF", new Vector3((x0 + x1) / 2, h + rise, zc + half / 2), new Vector3(w + 1.2f, .2f, slope), roof).transform.rotation = Quaternion.Euler(pitch, 0, 0);
            Box(g, name + "_RoofB", new Vector3((x0 + x1) / 2, h + rise, zc - half / 2), new Vector3(w + 1.2f, .2f, slope), roof).transform.rotation = Quaternion.Euler(-pitch, 0, 0);
            float zf = zc + depth / 2 + .02f;
            for (float x = x0 + 2f; x < x1 - 1f; x += 3.2f)
            {
                Box(g, "Win", new Vector3(x, h * .3f, zf), new Vector3(1.4f, 1.3f, .05f), win);
                Box(g, "Win", new Vector3(x, h * .75f, zf), new Vector3(1.4f, 1.3f, .05f), win);
            }
            return t;
        }

        static void Trees(Transform g, float x0, float x1, float step, float zBack)
        {
            int i = 0;
            for (float x = x0; x < x1; x += step, i++)
            {
                // big acacias along the wall (as in the Street Views), more behind to keep it clean
                if (i % 2 == 1) Acacia(g, new Vector3(x, 0, Zw - 3f), 1f);
                else Prefab(g, $"{Kit}Backdrop_TreeClump_Mango/Prefabs/Backdrop_TreeClump_Mango.prefab", new Vector3(x, 0, Zw - 4.5f), Vector3.forward);
            }
        }

        static void Label(Transform g, string text, Vector3 pos, float size, Color c)
        {
            var go = new GameObject("Sign_" + text.Split(' ')[0]);
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180, 0));
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = text; tm.fontSize = 64; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = c;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        static void Ground(Transform g, string name, float x0, float x1, float z0, float z1, Material m) =>
            Box(g, name, new Vector3((x0 + x1) / 2, .03f, (z0 + z1) / 2), new Vector3(x1 - x0, .06f, z1 - z0), m);

        static GameObject Box(Transform g, string name, Vector3 pos, Vector3 size, Material m) =>
            Prim(g, PrimitiveType.Cube, name, pos, size, m);

        static GameObject Prim(Transform g, PrimitiveType type, string name, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(g, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        static GameObject Prefab(Transform g, string path, Vector3 pos, Vector3 facing)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { Debug.LogError("Missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, g);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));
            return go;
        }

        static Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        static Material Mat(string name, Color c)
        {
            string path = $"{MatRoot}{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", .1f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
