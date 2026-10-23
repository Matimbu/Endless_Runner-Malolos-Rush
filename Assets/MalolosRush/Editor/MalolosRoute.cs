#if UNITY_EDITOR
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// The ONE layout of the Malolos loop that every map tool reads (Build Route, Place Shop Rows, Build Flyover
    /// Stretch, Fill Ground), so nothing can drift out of line. From the user's map drawings (Oct 2026):
    ///   MacArthur north from School Rd (start beside SKI College at z 0) past Robinzons, Catmon Bridge and the
    ///   flyover (the road widens on the right before it) -> left into Paseo del Congreso (Barasoain on the right,
    ///   Casa Real on the left) -> Bank of Commerce Rd -> Jacinto St -> Bahay Paaralan -> South St -> round three sides
    ///   of the Cathedral -> east along Lucero St past the Public Market -> south down the outer road (Saint Elizabeth
    ///   church lots) -> left onto School Rd -> left back onto MacArthur (lap start).
    /// Game frame: +Z north (MacArthur runs +Z at x = 0), -X west; turn angles are clockwise seen from above.
    /// </summary>
    public static class MalolosRoute
    {
        public const float SchoolZ = -310f;              // School Rd / lap-start corner (was -120; DON 21 Oct: MacArthur to STI ~770 m real, 40%)
        /// <summary>MacArthur from School Rd is bukid (rice fields) up to STI: only a small shop cluster at the corner.</summary>
        public const float CornerClusterLen = 60f;
        /// <summary>End of the loop (DON, 21 Oct): Lucero St straight east past the market, right at C10, one straight road
        /// south (the parish block on it) to the Gat Damaso corner, then School Rd (280 m) east to MacArthur.</summary>
        public const float SchoolRdLen = 280f;
        /// <summary>The market starts this far along Lucero St: the first stretch holds Mang Ihaw / Jolly Bubuyog (DON, 21 Oct).</summary>
        public const float MarketStart = 25f;
        public const float PlayerSpawnZ = 4f;             // start on the SKI (STI) crosswalk, DON's value (19 Oct)
        public const float PaseoZ = 650f;                // MacArthur -> Paseo del Congreso junction
        public const float FlyoverZ = PaseoZ - 74.1f;    // flyover prefab pivot (ramp start); Paseo passes under it
        public const float NorthEndZ = PaseoZ + 90f;     // MacArthur stub north of the junction
        public const float CatmonZ = 490f;               // Catmon Bridge tile centre (15 m)
        // Before the flyover the runner's road jogs right (20 deg right, 20 deg left) so the flyover stays on the old
        // MacArthur centre line (x 0) and the three paths carry on to the right of it (user's sketch, 15 Oct)
        public const float JogZ = 515f, JogAngle = 20f;
        public const float NorthX = 10.6f;               // centre line of the runner's road north of the jog
        public const float WidenZ0 = JogZ;               // shops step out from here
        public const float OneWayZ0 = FlyoverZ - 14f;    // fully widened, one-way beside the flyover (at the ramp gore)
        public const float Wide = 0f;                    // the extra right lane was cut (user, 19 Oct: road too wide)
        /// <summary>A side-street corner (kanto) on the right at the direction sign: looks only, not a turn (user, 19 Oct).</summary>
        public const float KantoZ = FlyoverZ - 1.7f;
        public const float FootbridgeZ = 140f;           // at Robinzons' south corner
        public const float ShedZ = 111f;                 // LUNGSOD NG MALOLOS waiting shed, just before the footbridge
        public const float RobinzonsCenterZ = 217f;      // 153 m long site: ~140..294
        /// <summary>Robinzons zone road (user, 19 Oct): this stretch of MacArthur lives inside the Robinzons prefab
        /// (tiles, lamps, cones, planters), so the whole block moves as one. Build Route leaves it out. Tile edges.</summary>
        public const float RobinzonsRoadZ0 = 140.835f, RobinzonsRoadZ1 = 289.385f;
        public static readonly float[] CrossingZ = { 5.3f, 305f, 410f };   // [0] at the SKI entrance (user, 19 Oct)
        public static readonly float[] StallZ = { 60f, 330f, 380f };
        /// <summary>Everything authored on the first layout (Paseo at z 455) moves north by this much.</summary>
        public const float Dz = PaseoZ - 455f;

        public static readonly (string name, Vector3 p, float turn)[] Corners = BuildCorners();
        /// <summary>Name of the leg LEAVING corner i.</summary>
        public static readonly string[] LegNames =
            { "Paseo", "BankOfCommerce", "Jacinto", "BahayPaaralan", "SouthStreet", "CathedralWestRd", "CathedralSouthRd",
              "CathedralEastRd", "LuceroMarket", "OuterRoad", "SchoolRd", "MacArthur", "MacArthurJog", "MacArthurNorth" };
        public const int Paseo = 0, BankOfCommerce = 1, Jacinto = 2, BahayLeg = 3, SouthStreet = 4, CathedralWestRd = 5,
                         CathedralSouthRd = 6, CathedralEastRd = 7, Market = 8, Lucero = 9, SchoolRdLeg = 10,
                         MacArthurLeg = 11, MacJog = 12, MacNorth = 13;
        /// <summary>Old-town street lengths. The Cathedral and the streets leading to it stay where they were (user, 19 Oct);
        /// only the new roads the user drew are long: Lucero St past the Public Market, then the straight outer road.</summary>
        public const float BankOfCommerceLen = 110f, JacintoLen = 180f, BahayLen = 60f, SouthStreetLen = 117f, MarketLen = 200f;
        /// <summary>From the Cathedral-west corner: the road centre lines that hug the church (its south end and east side,
        /// each 8.3 m - the road's outer edge - off the building, which spans 8.4..70.5 m east and -55.1..+50.6 m north of it).</summary>
        /// <summary>Paseo stretched west past Puregaling Jr. for the Chooks-to-Go stalls and the small Catmon creek bridge
        /// (user, 19 Oct); the whole old town moves west with it as one block. +150 m more before Barasoain (user, 19 Oct:
        /// "too fast to reach Barasoain").</summary>
        public const float PaseoExtra = 370f;
        /// <summary>Barasoain Church, metres along Paseo from the MacArthur turn (was 320; +150, then +100 on 19 Oct: DON caps the map at 50% of real distances).</summary>
        public const float BarasoainAlong = 570f;
        public const float CathedralSouthOff = 63.4f, CathedralEastOff = 78.8f;
        public static float JogEndZ => Corners[MacNorth].p.z;
        /// <summary>The Bank of Commerce Rd bridge over the Malolos River (a 20 m tile with a small hump).</summary>
        public const float BridgeAlong0 = 70f, BridgeLen = 20f;
        public static Vector3 BridgeCentre => Corners[BankOfCommerce].p + LegDir(BankOfCommerce) * (BridgeAlong0 + BridgeLen / 2);
        public static Rect RiverRect => new Rect(BridgeCentre.x - 40f, BridgeCentre.z - BridgeLen / 2, 80f, BridgeLen);
        /// <summary>The small Catmon creek bridge on Paseo just past Puregaling Jr. (Street View 19 Oct: striped end posts,
        /// Chooks-to-Go style stalls on the left before it). Distance from the Paseo turn; uses the 15 m Catmon tile.</summary>
        public const float PaseoBridgeAlong0 = 120f, PaseoBridgeLen = 15f;
        public static float PaseoBridgeX => NorthX - PaseoBridgeAlong0 - PaseoBridgeLen / 2;
        public static Rect PaseoCreekRect => new Rect(PaseoBridgeX - PaseoBridgeLen / 2, PaseoZ - 45f, PaseoBridgeLen, 90f);
        public static Rect CatmonRect => new Rect(-45f, CatmonZ - 7.5f, 90f, 15f);
        /// <summary>The town-proper fountain sits straight ahead of the Bank of Commerce Rd run, past the right turn.</summary>
        public static Vector3 FountainPos => Corners[Jacinto].p + LegDir(BankOfCommerce) * 16f;

        static (string, Vector3, float)[] BuildCorners()
        {
            // the real old town (user's Google Maps marks, 15 + 19 Oct): Paseo west -> LEFT at Casa Real onto Bank of
            // Commerce Rd (Casa Real on the left, bridge over the Malolos River) -> RIGHT at the fountain onto Jacinto St ->
            // LEFT at Bahay Paaralan (on the right) -> LEFT along South St to the Cathedral -> round three sides of the
            // Cathedral block, tight against the church (Canlapan, T. Alonzo, Estrella on the real map): RIGHT down its
            // west side, LEFT along its south end, LEFT up its east side -> RIGHT onto Lucero St past the Public Market ->
            // RIGHT down the long outer road to School Rd -> LEFT onto School Rd -> LEFT back onto MacArthur (lap start).
            var c2 = new Vector3(-460f - PaseoExtra, 0, PaseoZ);
            var c3 = c2 + new Vector3(0, 0, -BankOfCommerceLen);
            var c4 = c3 + new Vector3(-JacintoLen, 0, 0);
            var c5 = c4 + new Vector3(0, 0, -BahayLen);
            var c6 = c5 + new Vector3(SouthStreetLen, 0, 0);
            var c7 = c6 + new Vector3(0, 0, -CathedralSouthOff);
            var c8 = c7 + new Vector3(CathedralEastOff, 0, 0);
            var c9 = c8 + new Vector3(0, 0, CathedralSouthOff);
            // Lucero St runs on past the market, straight east to x = -SchoolRdLen, then one straight road south to the
            // Gat Damaso corner (DON, 21 Oct: the old outer road + Kuatro Kantos jog removed)
            var c10 = new Vector3(-SchoolRdLen, 0, c9.z);
            return new (string, Vector3, float)[]
            {
                ("C1_PaseoTurn", new Vector3(NorthX, 0, PaseoZ), -90f),
                ("C2_CasaRealCorner", c2, -90f),
                ("C3_Fountain", c3, 90f),
                ("C4_BahayPaaralan", c4, -90f),
                ("C5_SouthStreet", c5, -90f),
                ("C6_CathedralWest", c6, 90f),
                ("C7_CathedralSouth", c7, -90f),
                ("C8_CathedralEast", c8, -90f),
                ("C9_LuceroMarket", c9, 90f),
                ("C10_OuterRoad", c10, 90f),
                ("C11c_GatDamaso", new Vector3(-SchoolRdLen, 0, SchoolZ), -90f),
                ("C12_BackToMacArthur", new Vector3(0, 0, SchoolZ), -90f),
                ("J1_FlyoverJogRight", new Vector3(0, 0, JogZ), JogAngle),
                ("J2_FlyoverJogLeft", new Vector3(NorthX, 0, JogZ + NorthX / Mathf.Tan(JogAngle * Mathf.Deg2Rad)), -JogAngle),
            };
        }

        public static Vector3 LegDir(int i) => (Corners[(i + 1) % Corners.Length].p - Corners[i].p).normalized;
        public static float LegLength(int i) => Vector3.Distance(Corners[i].p, Corners[(i + 1) % Corners.Length].p);
    }
}
#endif
