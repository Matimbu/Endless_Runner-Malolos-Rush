using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 28 Nov 2026 (DON's Mini-Game Expansion Pack, event 1: Karatig Jeepney Rush; reward = Heritage Keys, DON's pick).
/// A Malolos Karatig jeepney drives ahead of the runner on a clean ~120 m stretch, changing lanes; a gold coin trail follows its lanes.
/// Follow it with the normal swipes. Collect TargetShare of the trail = +1 Heritage Key (+2 for a near-perfect trail), granted once
/// through GameManager.AddHeritageRelic (the existing key count, banked at Game Over). Missing coins never hurts.
/// Scheduling, the clean stretch (no hazards, no oncoming traffic, no other feature nearby) and the trail coins are RoadSpawner.KaratigStep's;
/// this class owns the jeepney, the compact banner and the reward. The jeepney has no colliders: it is a guide, never a hazard.
/// Pause: everything follows the runner's position, so nothing moves while the game is paused.
/// </summary>
public class KaratigRush : MonoBehaviour
{
    public static KaratigRush Instance { get; private set; }
    public static void Ensure()
    {
        if (Instance != null) return;
        Instance = new GameObject("KaratigRush").AddComponent<KaratigRush>();
    }
    public static bool Busy => Instance != null && Instance.state != State.Idle;

    public const float Length = 120f, TrailSpacing = 3.2f, Lead = 20f;
    const float TargetShare = .65f, PerfectShare = .9f;   // the lane changes cost a coin or two even when following well
    // the jeepney's route: centre, left, right, centre (30 m each), with smooth 7 m lane changes
    static readonly int[] Route = { 1, 0, 2, 1 };
    const float Leg = 30f, Change = 7f;

    enum State { Idle, Waiting, Active }
    State state;
    Vector3 origin, f, r; float[] lanes;
    int trailCoins, got, target; bool rewarded;
    Transform jeep; KaratigRushSet set; bool setTried;
    PlayerController player; float startedRun;

    // ---- UI: one compact pill under the HUD ("KARATIG RUSH  12/28")
    Canvas canvas; RectTransform pill; TMP_Text label;

    /// <summary>Lateral offset of the trail (and the jeepney) 'along' metres into the stretch.</summary>
    public static float TrailX(float along, float[] laneX)
    {
        int leg = Mathf.Clamp(Mathf.FloorToInt(along / Leg), 0, Route.Length - 1);
        float x = laneX[Route[leg]];
        float into = along - leg * Leg;
        if (leg > 0 && into < Change)   // easing in from the previous leg's lane
            x = Mathf.Lerp(laneX[Route[leg - 1]], x, Mathf.SmoothStep(0f, 1f, into / Change));
        return x;
    }

    void Awake() { Instance = this; CoinCollectible.Collected += OnCoin; }
    void OnDestroy() { CoinCollectible.Collected -= OnCoin; if (Instance == this) Instance = null; }

    /// <summary>RoadSpawner reserved [origin, origin + Length] and planned 'coins' trail coins along TrailX.</summary>
    public void Place(Vector3 stretchOrigin, Vector3 forward, Vector3 right, float[] laneX, int coins)
    {
        Clear();
        origin = stretchOrigin; f = forward; r = right; lanes = laneX;
        trailCoins = Mathf.Max(1, coins); target = Mathf.Max(1, Mathf.RoundToInt(trailCoins * TargetShare));
        got = 0; rewarded = false; state = State.Waiting;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        startedRun = player != null ? player.CurrentDistance : 0f;
    }

    float Along(Vector3 world) => Vector3.Dot(world - origin, f);

    /// <summary>Read-only (tests, hints): the route lane index 'ahead' metres in front of 'world', or -1 when no event is running.</summary>
    public int RouteLaneAt(Vector3 world, float ahead)
    {
        if (state == State.Idle) return -1;
        float a = Mathf.Clamp(Along(world) + ahead, 0f, Length - .01f);
        return Route[Mathf.Clamp(Mathf.FloorToInt(a / Leg), 0, Route.Length - 1)];
    }
    public int CoinsGot => got; public int CoinsTarget => target; public int TrailCoins => trailCoins;

    void Update()
    {
        if (state == State.Idle) return;
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        var gm = GameManager.Instance;
        if (player.IsGameOver || (gm != null && gm.IsGameOver) || player.CurrentDistance + 5f < startedRun) { Clear(); return; }   // death or a new run

        float along = Along(player.transform.position);
        if (state == State.Waiting)
        {
            if (along < -55f) return;
            state = State.Active;
            SpawnJeep();
            ShowPill(true);
            RunFx.Shout("KARATIG JEEPNEY RUSH!", MalolosUI.Yellow);
            AudioManager.PlayAccent(1.25f, .6f);
            UpdateLabel();
        }

        // the jeepney: Lead metres ahead on the route, then it pulls away after the stretch
        if (jeep != null)
        {
            float ja = along + Lead;
            if (along > Length - Lead) ja += (along - (Length - Lead)) * 1.6f;   // speeds off at the end
            float jx = TrailX(Mathf.Clamp(ja, 0f, Length), lanes);
            Vector3 p = origin + f * ja + r * jx; p.y = origin.y;
            // face along the road, leaning into lane changes a little
            float jx2 = TrailX(Mathf.Clamp(ja + 2f, 0f, Length), lanes);
            Vector3 dir = (f * 2f + r * (jx2 - jx)).normalized;
            jeep.SetPositionAndRotation(p, Quaternion.LookRotation(dir, Vector3.up) * jeepTurn);
        }

        if (along > Length + 5f) Finish();
    }

    void OnCoin(Vector3 at)
    {
        if (state != State.Active || rewarded) return;
        float a = Along(at), side = Mathf.Abs(Vector3.Dot(at - origin, r));
        if (a < -3f || a > Length + 6f || side > 6f) return;
        got++;
        UpdateLabel();
        if (got == target) { RunFx.Say("KAYA MO 'YAN!", MalolosUI.Yellow); }
    }

    void Finish()
    {
        if (!rewarded)
        {
            rewarded = true;   // the reward is granted at most once per event
            var gm = GameManager.Instance;
            if (got >= target && gm != null)
            {
                int keys = got >= Mathf.CeilToInt(trailCoins * PerfectShare) ? 2 : 1;
                int given = 0;
                for (int i = 0; i < keys; i++) if (gm.AddHeritageRelic()) given++;
                if (given > 0)
                {
                    var blue = new Color(.35f, .65f, 1f);
                    RunFx.Shout(given == 2 ? "PERFECT! +2 HERITAGE KEYS" : "+1 HERITAGE KEY!", blue);
                    if (player != null) RunFx.Burst(player.transform.position + Vector3.up * 1.4f, blue, 30);
                    RunFun.Fireworks(given == 2 ? 4 : 2);
                    AudioManager.PlayAccent(1.6f, .7f);
                }
            }
            else RunFx.Say("SAYANG! " + got + "/" + target, MalolosUI.Cream);
        }
        Clear();
    }

    void Clear()
    {
        state = State.Idle;
        if (jeep != null) Destroy(jeep.gameObject);
        jeep = null;
        ShowPill(false);
    }

    // ---------------------------------------------------------------- the jeepney (look only)
    Quaternion jeepTurn = Quaternion.identity;
    void SpawnJeep()
    {
        if (!setTried) { setTried = true; set = Resources.Load<KaratigRushSet>("Karatig/KaratigRushSet"); }
        if (set == null || set.jeep == null) return;
        var go = Instantiate(set.jeep);
        go.name = "KaratigRush_Jeep";
        // the game prefab is an oncoming vehicle (its nose toward the runner along the road); this one drives away: turn it round
        jeepTurn = Quaternion.Euler(0f, 180f, 0f) * set.jeep.transform.rotation;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (!(m is PooledObject)) Destroy(m);
        go.tag = "Untagged";
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        // the world-bend adapter converts pooled visuals when they activate: let it see this one
        var po = go.GetComponent<PooledObject>(); if (po == null) po = go.AddComponent<PooledObject>();
        go.SetActive(false); go.SetActive(true);
        jeep = go.transform;
    }

    // ---------------------------------------------------------------- banner
    void ShowPill(bool on)
    {
        if (on && canvas == null) BuildPill();
        if (canvas != null) canvas.gameObject.SetActive(on);
    }
    void BuildPill()
    {
        var go = new GameObject("KaratigRushUI");
        go.transform.SetParent(transform, false);
        canvas = ShowcaseQuiz.MakeCanvas(go); canvas.sortingOrder = 185;
        var root = MalolosUI.Rect(go.transform, "Root"); MalolosUI.Stretch(root);
        // under the HUD's top row, clear of the score (left) and Lakas meter (right); safe area aware
        var sa = Screen.safeArea; float topInset = Screen.height > 0 ? (Screen.height - sa.yMax) / Screen.height * 1920f : 0f;
        pill = MalolosUI.Rect(root, "Pill");
        pill.anchorMin = pill.anchorMax = new Vector2(.5f, 1f); pill.pivot = new Vector2(.5f, 1f);
        pill.sizeDelta = new Vector2(430f, 86f); pill.anchoredPosition = new Vector2(0f, -236f - topInset);
        var bg = MalolosUI.Img(pill, "Bg", MalolosUI.Rounded, MalolosUI.Glass); MalolosUI.Stretch(bg.rectTransform);
        var edge = MalolosUI.Img(pill, "Edge", MalolosUI.Rounded, MalolosUI.Yellow); MalolosUI.Stretch(edge.rectTransform);
        edge.rectTransform.offsetMin = new Vector2(0f, 0f); edge.rectTransform.offsetMax = new Vector2(0f, -80f);   // a thin gold top line
        label = MalolosUI.Text(pill, "", 46, MalolosUI.TitleFont, MalolosUI.Cream);
        MalolosUI.Outlined(label, .22f, .6f); MalolosUI.Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        canvas.gameObject.SetActive(false);
    }
    void UpdateLabel()
    {
        if (label == null) return;
        label.text = "<color=#FFC430>KARATIG RUSH</color>  " + got + "/" + target;
    }
}
