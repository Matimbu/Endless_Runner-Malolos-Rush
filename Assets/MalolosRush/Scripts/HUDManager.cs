using UnityEngine;
using TMPro;

/// <summary>
/// Simple gameplay HUD - shows the player's current distance/score, current landmark
/// zone, and Guard proximity live during a run. Attach to an empty "HUDManager"
/// GameObject in your GamePlay scene, or directly to the Canvas.
/// </summary>
public class HUDManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private int pointsPerCoin = 10; // must match GameManager's value

    [Header("Landmark Zone")]
    [SerializeField] private TMP_Text zoneText;

    [Header("Guard Proximity")]
    [Tooltip("Label showing the current state word (FAR / NORMAL / CLOSE).")]
    [SerializeField] private TMP_Text guardProximityText;
    [Tooltip("Filled-type Image (Fill Method: Horizontal) whose fillAmount tracks the Guard's live proximity ratio.")]
    [SerializeField] private UnityEngine.UI.Image guardProximityFillBar;

    [Header("Guard Proximity Colors")]
    [SerializeField] private Color guardFarColor = Color.white;
    [SerializeField] private Color guardNormalColor = new Color(1f, 0.75f, 0.2f); // amber
    [SerializeField] private Color guardCloseColor = new Color(1f, 0.3f, 0.3f);   // red

    [Header("Guard Bar Smoothing")]
    [Tooltip("How fast the displayed bar can rise once it's nearly full - lower than the empty speed, so the final stretch toward Close feels tense and gradual instead of an instant jump.")]
    [SerializeField] private float barRiseSpeedWhenFull = 0.12f;
    [Tooltip("How fast the displayed bar can fall (e.g. after Ambulance/Crowd Evasion pushes the Guard back) - can be snappier than the rise since relief doesn't need to feel tense.")]
    [SerializeField] private float barFallSpeed = 0.8f;
    [Tooltip("Distance at which the bar's rise-from-empty speed switches from the deliberately slow " +
             "early-game feel to full normal responsiveness - matches the Guard's leash tightening in " +
             "later zones, so the bar's urgency ramps up alongside the actual difficulty.")]
    [SerializeField] private float barNormalizesAtDistance = 1200f;
    [Tooltip("Rise speed (fillAmount/sec) while still mostly empty, EARLY in the run (before Bar Normalizes " +
             "At Distance) - deliberately slow so the 0-60% climb feels gentle instead of twitchy this early.")]
    [SerializeField] private float earlyBarRiseSpeedWhenEmpty = 0.25f;
    [Tooltip("Rise speed (fillAmount/sec) while still mostly empty, once past Bar Normalizes At Distance - " +
             "full responsiveness, matching the increased real danger in later zones.")]
    [SerializeField] private float lateBarRiseSpeedWhenEmpty = 0.6f;

    // The bar's displayed value, eased toward the true live ratio each frame rather than
    // snapping straight to it - this is what actually gets shown/colored.
    private float displayedRatio;

    private void Update()
    {
        if (player == null || scoreText == null) return;
        if (player.IsGameOver) return; // freeze the HUD once game over hits

        int distanceScore = Mathf.RoundToInt(player.CurrentDistance);
        int coinScore = GameManager.Instance != null ? GameManager.Instance.CurrentCoinScore : 0;
        int guardBonus = (GameManager.Instance != null ? GameManager.Instance.CurrentGuardBonus : 0);
        int liveScore = distanceScore + coinScore + guardBonus + (GameManager.Instance != null ? GameManager.Instance.CurrentPowerUpBonus : 0);

        scoreText.text = liveScore.ToString("N0");

        if (zoneText != null && LandmarkZoneManager.Instance != null)
            zoneText.text = LandmarkZoneManager.Instance.CurrentZoneName;

        UpdateGuardProximity();
    }

    private void UpdateGuardProximity()
    {
        if (!GameManager.IsGuardModeEnabled)
        {
            if (guardProximityText != null) guardProximityText.gameObject.SetActive(false);
            if (guardProximityFillBar != null) guardProximityFillBar.gameObject.SetActive(false);
            return;
        }
        if (GuardController.Instance == null) return;

        float targetRatio = GuardController.Instance.GetProximityRatio();
        GuardController.ProximityState state = GuardController.Instance.CurrentProximity;

        // Ease the displayed value toward the true ratio instead of snapping to it every frame.
        // Rise speed itself slows down as the bar fills up, so the last stretch toward Close
        // creeps up slowly and builds tension. Early in the run the empty-bar rise speed is also
        // deliberately slower, then jumps to full responsiveness past barNormalizesAtDistance -
        // the bar's urgency ramping up alongside the Guard's leash actually tightening.
        if (targetRatio >= displayedRatio)
        {
            float riseSpeedWhenEmpty = player.CurrentDistance < barNormalizesAtDistance
                ? earlyBarRiseSpeedWhenEmpty
                : lateBarRiseSpeedWhenEmpty;
            float riseSpeed = Mathf.Lerp(riseSpeedWhenEmpty, barRiseSpeedWhenFull, displayedRatio);
            displayedRatio = Mathf.MoveTowards(displayedRatio, targetRatio, riseSpeed * Time.deltaTime);
        }
        else
        {
            displayedRatio = Mathf.MoveTowards(displayedRatio, targetRatio, barFallSpeed * Time.deltaTime);
        }

        // Smooth gradient driven by the displayed (eased) ratio, not the raw one, so color and
        // fill always match what's actually on screen.
        Color ratioColor = displayedRatio < 0.5f
            ? Color.Lerp(guardFarColor, guardNormalColor, displayedRatio / 0.5f)
            : Color.Lerp(guardNormalColor, guardCloseColor, (displayedRatio - 0.5f) / 0.5f);

        if (guardProximityFillBar != null)
        {
            guardProximityFillBar.fillAmount = displayedRatio;
            guardProximityFillBar.color = ratioColor;
        }

        if (guardProximityText != null)
        {
            guardProximityText.text = state.ToString().ToUpperInvariant();
            guardProximityText.color = ratioColor;
        }
    }
}