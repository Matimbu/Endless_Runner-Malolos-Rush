#if UNITY_EDITOR
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// The ONE layout of the Malolos loop that every map tool reads (Build Route, Place Shop Rows, Build Flyover
    /// Stretch, Fill Ground), so nothing can drift out of line. From the user's map drawings (Oct 2026):
    ///   MacArthur north from School Rd (start beside SKI College at z 0) past Robinzons, Catmon Bridge and the
    ///   flyover (the road widens on the right before it) -> left into Paseo del Congreso (Barasoain on the right,
    ///   Casa Real on the left at the jog) -> jog onto Liang-Ilang St -> the loop around Pamayanan Park -> south along
    ///   the Cathedral's west side -> east along its south side -> right turn down to Lucero (Bahay Paaralan, then the
    ///   Saint Elizabeth church lots) -> left onto School Rd -> left back onto MacArthur (lap start).
    /// Game frame: +Z north (MacArthur runs +Z at x = 0), -X west; turn angles are clockwise seen from above.
    /// </summary>
    public static class MalolosRoute
    {
        public const float SchoolZ = -120f;              // School Rd / lap-start corner
        public const float PlayerSpawnZ = 30f;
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
        public const float Wide = 4f;                    // extra width on the right
        public const float FootbridgeZ = 140f;           // at Robinzons' south corner
        public const float ShedZ = 111f;                 // LUNGSOD NG MALOLOS waiting shed, just before the footbridge
        public const float RobinzonsCenterZ = 217f;      // 153 m long site: ~140..294
        public static readonly float[] CrossingZ = { 7.5f, 305f, 410f };
        public static readonly float[] StallZ = { 60f, 330f, 380f };
        /// <summary>Everything authored on the first layout (Paseo at z 455) moves north by this much.</summary>
        public const float Dz = PaseoZ - 455f;

        public static readonly (string name, Vector3 p, float turn)[] Corners = BuildCorners();
        /// <summary>Name of the leg LEAVING corner i.</summary>
        public static readonly string[] LegNames =
            { "Paseo", "BankOfCommerce", "Jacinto", "BahayPaaralan", "SouthStreet", "CathedralWestRd", "Lucero", "SchoolRd",
              "MacArthur", "MacArthurJog", "MacArthurNorth" };
        public const int Paseo = 0, BankOfCommerce = 1, Jacinto = 2, BahayLeg = 3, SouthStreet = 4, CathedralWestRd = 5,
                         Lucero = 6, MacArthurLeg = 8, MacJog = 9, MacNorth = 10;
        public static float JogEndZ => Corners[MacNorth].p.z;
        /// <summary>The Bank of Commerce Rd bridge over the Malolos River (a 20 m tile with a small hump).</summary>
        public const float BridgeAlong0 = 70f, BridgeLen = 20f;
        public static Vector3 BridgeCentre => Corners[BankOfCommerce].p + LegDir(BankOfCommerce) * (BridgeAlong0 + BridgeLen / 2);
        public static Rect RiverRect => new Rect(BridgeCentre.x - 40f, BridgeCentre.z - BridgeLen / 2, 80f, BridgeLen);
        public static Rect CatmonRect => new Rect(-45f, CatmonZ - 7.5f, 90f, 15f);
        /// <summary>The town-proper fountain sits straight ahead of the Bank of Commerce Rd run, past the right turn.</summary>
        public static Vector3 FountainPos => Corners[Jacinto].p + LegDir(BankOfCommerce) * 16f;

        static (string, Vector3, float)[] BuildCorners()
        {
            // the real old town (user's Google Maps marks, 15 Oct; south was at the top of that view): Paseo west ->
            // LEFT at Casa Real onto Bank of Commerce Rd (Casa Real on the left, bridge over the Malolos River) ->
            // RIGHT at the fountain onto Jacinto St (Cathedral on the left) -> LEFT at Bahay Paaralan (on the right) ->
            // LEFT -> RIGHT down the Cathedral block's west side -> on south to Lucero and School Rd
            var c2 = new Vector3(-460f, 0, PaseoZ);
            var c3 = c2 + new Vector3(0, 0, -110f);
            var c4 = c3 + new Vector3(-180f, 0, 0);
            var c5 = c4 + new Vector3(0, 0, -60f);
            // the road down the Cathedral block's west side runs right along the church (user, 15 Oct): its outer
            // edge (8.3 m off the centre line) touches the cathedral's west side at x ~ -514.6
            var c6 = c5 + new Vector3(117f, 0, 0);
            var c7 = c6 + new Vector3(0, 0, -60f);
            Vector3 d = Quaternion.AngleAxis(-20f, Vector3.up) * Vector3.back;    // 20 deg east of south
            var c8 = c7 + d * ((c7.z - SchoolZ) / -d.z);
            return new (string, Vector3, float)[]
            {
                ("C1_PaseoTurn", new Vector3(NorthX, 0, PaseoZ), -90f),
                ("C2_CasaRealCorner", c2, -90f),
                ("C3_Fountain", c3, 90f),
                ("C4_BahayPaaralan", c4, -90f),
                ("C5_SouthStreet", c5, -90f),
                ("C6_CathedralWest", c6, 90f),
                ("C7_Lucero", c7, -20f),
                ("C8_SchoolRd", new Vector3(c8.x, 0, SchoolZ), -70f),
                ("C9_BackToMacArthur", new Vector3(0, 0, SchoolZ), -90f),
                ("J1_FlyoverJogRight", new Vector3(0, 0, JogZ), JogAngle),
                ("J2_FlyoverJogLeft", new Vector3(NorthX, 0, JogZ + NorthX / Mathf.Tan(JogAngle * Mathf.Deg2Rad)), -JogAngle),
            };
        }

        public static Vector3 LegDir(int i) => (Corners[(i + 1) % Corners.Length].p - Corners[i].p).normalized;
        public static float LegLength(int i) => Vector3.Distance(Corners[i].p, Corners[(i + 1) % Corners.Length].p);
    }
}
#endif
