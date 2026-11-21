using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 21 Nov 2026: the player's own stock of motorcycle rides. 3 free, more in the Shop (Price coins each). One local PlayerPrefs int.
/// </summary>
public static class BikeRides
{
    const string Key = "MalolosRush_BikeRides";
    public const int FreeRides = 3, Price = 300;
    public static int Count => Mathf.Max(0, PlayerPrefs.GetInt(Key, FreeRides));
    static void Set(int n) { PlayerPrefs.SetInt(Key, Mathf.Max(0, n)); PlayerPrefs.Save(); }
    public static bool CanAfford => SkinShop.GetCoins() >= Price;
    public static bool TryBuy()
    {
        if (!CloudSave.CanMutate) return false;
        int coins = SkinShop.GetCoins();
        if (coins < Price) return false;
        PlayerPrefs.SetInt(GameManager.TOTAL_COINS_KEY, coins - Price);
        Set(Count + 1);
        CloudSave.ProgressChanged();
        return true;
    }
    public static bool TryUse() { int n = Count; if (n <= 0) return false; Set(n - 1); return true; }
}

/// <summary>
/// 21 Nov 2026 (DON: "double tap the screen to have the motorcycle"): two quick taps anywhere (not on a button, not a swipe) start a
/// PowerUpManager tap ride: the real motorcycle for TapRideSeconds with speed and one air jump; a crash breaks the bike, not the run.
/// Reads touches on its own, so the swipe code is untouched. Shows a small badge bottom-right: the bike, how many rides, "DOUBLE TAP".
/// </summary>
public sealed class DoubleTapRide : MonoBehaviour
{
    static DoubleTapRide inst;
    public static void Ensure()
    {
        if (inst != null) return;
        var go = new GameObject("DoubleTapRide");
        inst = go.AddComponent<DoubleTapRide>();
        var cv = ShowcaseQuiz.MakeCanvas(go); cv.sortingOrder = 185;
        var gr = go.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;
        inst.BuildBadge();
    }

    const float TapMaxSeconds = .28f, DoubleWindow = .38f;
    PlayerController player;
    int fingerId = -1; float downAt; Vector2 downPos; int swipesAtDown; bool overUi;
    float lastTapAt = -9f; Vector2 lastTapPos;

    RectTransform badge; TMP_Text countText, hint; Image badgeBg; float badgePulse, hintUntil;

    void BuildBadge()
    {
        var root = MalolosUI.Rect(transform, "Root"); MalolosUI.Stretch(root);
        badgeBg = MalolosUI.Img(root, "Badge", MalolosUI.Rounded, new Color32(14, 22, 34, 210));
        badge = badgeBg.rectTransform; badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 0f);
        badge.sizeDelta = new Vector2(250f, 96f); badge.anchoredPosition = new Vector2(-28f, 250f);
        var icon = RelicSetHUD.PowerIcon(badge, PowerUpType.Motorbike, 52f, 48f, 72f);
        countText = MalolosUI.Text(badge, "x3", 44, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(countText, .2f, .5f);
        MalolosUI.PlaceC(countText.rectTransform, 140f, 34f, 110f, 50f);
        hint = MalolosUI.Text(badge, "DOUBLE TAP", 20, MalolosUI.TitleFont, new Color32(250, 244, 230, 255));
        MalolosUI.PlaceC(hint.rectTransform, 160f, 72f, 170f, 26f);
        foreach (var g in badge.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        badge.gameObject.SetActive(false);
    }

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        var gm = GameManager.Instance; var pm = PowerUpManager.Instance;
        bool live = player != null && pm != null && gm != null && !player.IsGameOver && !gm.IsPaused && Time.timeScale > 0f && !SceneLoader.IsGameplaySuspended
                    && !(LandmarkShowcaseManager.Instance != null && (LandmarkShowcaseManager.Instance.IsShowcasing || LandmarkShowcaseManager.Instance.ReadingPaused));
        UpdateBadge(live, pm);
        if (!live) { fingerId = -1; return; }
        ReadTaps();
    }

    void UpdateBadge(bool live, PowerUpManager pm)
    {
        if (badge == null) return;
        bool show = live && player.CurrentDistance > 5f;
        if (badge.gameObject.activeSelf != show) { badge.gameObject.SetActive(show); if (show) hintUntil = Time.unscaledTime + 6f; }
        if (!show) return;
        int n = BikeRides.Count;
        countText.text = "x" + n;
        bool riding = pm.IsTapRideActive;
        hint.text = riding ? "RIDING!" : n > 0 ? "DOUBLE TAP" : "SHOP";
        badgeBg.color = riding ? new Color32(40, 110, 60, 220) : new Color32(14, 22, 34, 210);
        // gently breathes for the first seconds of a run so the player notices it
        badgePulse += Time.unscaledDeltaTime;
        float k = Time.unscaledTime < hintUntil && n > 0 ? 1f + .06f * Mathf.Sin(badgePulse * 6f) : 1f;
        badge.localScale = Vector3.one * k;
    }

    void ReadTaps()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began && fingerId < 0) Down(t.fingerId, t.position);
            if (t.fingerId != fingerId) continue;
            if (t.phase == TouchPhase.Canceled) { fingerId = -1; continue; }
            if (t.phase == TouchPhase.Ended) Up(t.position);
        }
#if UNITY_EDITOR
        if (Input.touchCount == 0)
        {
            if (Input.GetMouseButtonDown(0) && fingerId < 0) Down(999, Input.mousePosition);
            if (Input.GetMouseButtonUp(0) && fingerId == 999) Up(Input.mousePosition);
        }
#endif
    }

    void Down(int id, Vector2 pos)
    {
        fingerId = id; downAt = Time.unscaledTime; downPos = pos; swipesAtDown = player.RecognizedSwipeCount;
        var es = EventSystem.current;
        overUi = es != null && (id == 999 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id));   // the pause button, a Singkaban bubble...
    }

    void Up(Vector2 pos)
    {
        fingerId = -1;
        float moveLimit = Screen.dpi > 0f ? Screen.dpi * .15f : 40f;
        bool tap = !overUi && Time.unscaledTime - downAt <= TapMaxSeconds && (pos - downPos).magnitude <= moveLimit && player.RecognizedSwipeCount == swipesAtDown;
        if (!tap) { lastTapAt = -9f; return; }
        float near = Screen.dpi > 0f ? Screen.dpi * .6f : 160f;
        if (Time.unscaledTime - lastTapAt <= DoubleWindow && (pos - lastTapPos).magnitude <= near) { lastTapAt = -9f; TryRide(); }
        else { lastTapAt = Time.unscaledTime; lastTapPos = pos; }
    }

    /// <summary>Starts a ride from the stock. Public for tests.</summary>
    public static bool TryRide()
    {
        var pm = PowerUpManager.Instance;
        if (pm == null || !pm.CanStartTapRide) return false;
        if (BikeRides.Count <= 0) { RunFx.Shout("NO RIDES - SHOP", new Color(1f, .6f, .5f)); return false; }
        if (!pm.StartTapRide()) return false;
        BikeRides.TryUse();
        RunFx.Shout("RIDE!", new Color(1f, .45f, .35f));
        if (inst != null) inst.badgePulse = 0f;
        return true;
    }
}
