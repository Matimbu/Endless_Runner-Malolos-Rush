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
    [Tooltip("Text-based proximity meter, e.g. \"Guard: [####--] CLOSE\". " +
             "Fills up as the Guard closes in.")]
    [SerializeField] private TMP_Text guardProximityText;
    [Tooltip("How many segments the text meter is drawn with.")]
    [SerializeField] private int guardMeterSegments = 6;
    [SerializeField] private char guardMeterFilledChar = '#';
    [SerializeField] private char guardMeterEmptyChar = '-';

    [Header("Guard Proximity Colors")]
    [SerializeField] private Color guardFarColor = Color.white;
    [SerializeField] private Color guardNormalColor = new Color(1f, 0.75f, 0.2f); // amber
    [SerializeField] private Color guardCloseColor = new Color(1f, 0.3f, 0.3f);   // red

    // Cached so the meter string is only rebuilt when it actually changes, rather
    // than allocating a new string every frame (matters on the Android target).
    private int lastFilledSegments = -1;
    private GuardController.ProximityState lastProximityState = (GuardController.ProximityState)(-1);

    private void Update()
    {
        if (player == null || scoreText == null) return;
        if (player.IsGameOver) return; // freeze the HUD once game over hits

        int distanceScore = Mathf.RoundToInt(player.CurrentDistance);
        int coinScore = (GameManager.Instance != null ? GameManager.Instance.CoinsThisRun : 0) * pointsPerCoin;
        int guardBonus = (GameManager.Instance != null ? GameManager.Instance.CurrentGuardBonus : 0);
        int liveScore = distanceScore + coinScore + guardBonus;

        scoreText.text = "Score: " + liveScore;

        if (zoneText != null && LandmarkZoneManager.Instance != null)
            zoneText.text = LandmarkZoneManager.Instance.CurrentZoneName;

        UpdateGuardProximity();
    }

    private void UpdateGuardProximity()
    {
        if (guardProximityText == null || GuardController.Instance == null) return;

        float ratio = GuardController.Instance.GetProximityRatio();
        GuardController.ProximityState state = GuardController.Instance.CurrentProximity;

        int filled = Mathf.Clamp(Mathf.RoundToInt(ratio * guardMeterSegments), 0, guardMeterSegments);

        // Nothing visible changed since last frame - skip the rebuild entirely.
        if (filled == lastFilledSegments && state == lastProximityState) return;

        lastFilledSegments = filled;
        lastProximityState = state;

        var meter = new System.Text.StringBuilder(guardMeterSegments + 24);
        meter.Append("Guard: [");
        for (int i = 0; i < guardMeterSegments; i++)
            meter.Append(i < filled ? guardMeterFilledChar : guardMeterEmptyChar);
        meter.Append("] ");
        meter.Append(state.ToString().ToUpperInvariant());

        guardProximityText.text = meter.ToString();
        guardProximityText.color = state switch
        {
            GuardController.ProximityState.Far => guardFarColor,
            GuardController.ProximityState.Close => guardCloseColor,
            _ => guardNormalColor
        };
    }
}