#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static MalolosRush.EditorTools.MalolosRoute;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Redresses the flyover worksite (the gore between the MacArthur jog and the flyover ramp, plus the service-road
    /// roadworks beside it) with the v05 kit (Town_Assets/FlyoverConstruction_v05_claude_version), at the user's request
    /// (19 Oct): the Codex v04 layout read as a flat dirt patch with small barriers.
    ///
    /// Keeps everything that matters for the game and the approved work: Codex's earth island, the trimmed road and
    /// sidewalk meshes, the service-road work patches and the protected cement mixer. Codex's props are switched off
    /// (not deleted), so the old look comes back by deleting "Worksite_v05" and re-enabling them.
    /// Called at the end of Build Route (after Codex's install); also Tools/Malolos Rush/Dress Flyover Worksite.
    /// </summary>
    public static class WorksiteDresser
    {
        public const string Root = "Assets/MalolosRush/Art/Construction/FlyoverWorksite_v05/";
        const string Holder = "Worksite_v05";

        [MenuItem("Tools/Malolos Rush/Dress Flyover Worksite")]
        static void Menu()
        {
            Dress(true);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        static Transform SceneFind(string n)
        {
            foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name == n) return t;
            return null;
        }

        /// <summary>Lays out the worksite. Unless forced (the menu), an existing Worksite_v05 is kept exactly as it is,
        /// so pieces the user deleted or moved by hand stay that way through Build Route (user, 19 Oct).</summary>
        public static string Dress(bool force = false)
        {
            var site = SceneFind("Flyover_Construction_v04");
            var ext = SceneFind("RoadworksExtension_EDITOR_PREVIEW");
            if (site == null) return "worksite: Codex site not found, nothing dressed\n";
            int hidden = 0;
            foreach (Transform c in site)
                if (c.name != "TaperedEarthIsland_Replacement" && c.name != Holder && c.gameObject.activeSelf) { c.gameObject.SetActive(false); hidden++; }
            if (ext != null)
                foreach (Transform c in ext)
                    if (!c.name.StartsWith("WorkPatch") && !c.name.StartsWith("FreshConcrete") && !c.name.Contains("CementMixer") && c.gameObject.activeSelf)
                    { c.gameObject.SetActive(false); hidden++; }

            // lives under Landmarks (not under Route_Generated, which Build Route wipes) so hand edits survive
            var landmarks = SceneFind("Landmarks");
            var old = SceneFind(Holder);
            if (old != null && !force) return $"worksite v05: kept as edited ({old.childCount} pieces), {hidden} Codex props switched off\n";
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(Holder).transform;
            holder.SetParent(landmarks != null ? landmarks : site, false);
            holder.position = Vector3.zero;
            int count = 0;

            void Put(string key, Vector3 pos, Vector3 facing)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{key}/Prefabs/{key}.prefab");
                if (pf == null) { Debug.LogError("Missing worksite piece " + key); return; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing.normalized));   // front (+Z) = facing
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                count++;
            }

            // the wedge: tip at the jog, the road edge runs 20 deg right to the knee, then straight beside the one-way road
            float a = JogAngle * Mathf.Deg2Rad;
            var tip = new Vector3(-5.8f * Mathf.Cos(a) + Mathf.Sin(a), 0, JogZ + 5.8f * Mathf.Sin(a) + Mathf.Cos(a));
            float knee = JogZ + NorthX / Mathf.Tan(a) + 5.8f * Mathf.Tan(10f * Mathf.Deg2Rad);
            float rear = FlyoverZ - 7.9f, edgeX = NorthX - 5.8f;
            var kneeP = new Vector3(edgeX, 0, knee);
            var diag = (kneeP - tip).normalized;
            var toRoadDiag = new Vector3(diag.z, 0, -diag.x);            // right of the diagonal = the road
            var back0 = tip; var back1 = new Vector3(-4f, 0, rear);
            var backDir = (back1 - back0).normalized;

            // ---- jersey barriers along the road edge (a lamp on every third), front to the road
            int k = 0;
            float diagLen = Vector3.Distance(tip, kneeP);
            for (float s = 3.2f; s < diagLen - 1f; s += 2.05f, k++)
                Put(k % 3 == 0 ? "Con_JerseyBarrierLamp" : "Con_JerseyBarrier", tip + diag * s - toRoadDiag * .35f, toRoadDiag);
            for (float z = knee + 1.2f; z < rear - .8f; z += 2.05f, k++)
                Put(k % 3 == 0 ? "Con_JerseyBarrierLamp" : "Con_JerseyBarrier", new Vector3(edgeX - .35f, 0, z), Vector3.right);

            // ---- hoarding along the back edge, print to the road
            float backLen = Vector3.Distance(back0, back1);
            var backToRoad = new Vector3(backDir.z, 0, -backDir.x);
            for (float s = 6f; s < backLen - 1.5f; s += 4.05f)
                Put("Con_Hoarding", back0 + backDir * s + backToRoad * .7f, backToRoad);

            // ---- the taper: arrow board facing the oncoming runner, then the project billboard
            Vector3 PointAt(float z, float frac)                        // frac 0 = back edge, 1 = road edge
            {
                float roadX = z <= knee ? tip.x + (z - tip.z) * diag.x / diag.z : edgeX;
                float backX = back0.x + (z - back0.z) * backDir.x / backDir.z;
                return new Vector3(Mathf.Lerp(backX + .8f, roadX - 1.0f, frac), 0, z);
            }
            Put("Con_ArrowBoard", PointAt(526.5f, .45f), -diag);
            var faceApproach = (toRoadDiag - diag).normalized;
            Put("Con_ProjectBillboard", PointAt(533.5f, .35f), faceApproach);

            // ---- the yard, the excavator, the boom truck lifting rebar onto the approach wall
            Put("Con_MaterialsYard", PointAt(541.5f, .62f), toRoadDiag);
            Put("Con_Excavator", new Vector3(1.3f, 0, knee + 3.6f), Vector3.right);
            Put("Con_BoomTruck", new Vector3(.4f, 0, knee + 8.4f), Vector3.back);
            Put("Con_ApproachWall", new Vector3(.3f, 0, rear - 3.6f), Vector3.back);

            // ---- the service road works: a parked dump truck, hoarding along the far side, the field office behind it
            float sx = -8.4f;
            Put("Con_DumpTruck", new Vector3(sx, 0, rear + 6f), Vector3.back);
            Put("Con_FieldOffice", new Vector3(-12.4f, 0, rear + 24f), Vector3.right);   // just off the road, seen through a gap
            for (float z = JogZ + 6f; z < FlyoverZ + 38f; z += 4.05f)
                if (z < rear + 18f || z > rear + 31f)
                    Put("Con_Hoarding", new Vector3(-11.6f, 0, z), Vector3.right);

            string msg = $"worksite v05: {count} pieces placed, {hidden} Codex props switched off (earth, road trims, patches, cement mixer kept)\n";
            Debug.Log(msg);
            return msg;
        }
    }
}
#endif
