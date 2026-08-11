using UnityEngine;
using TMPro;

/// <summary>
/// Simple gameplay HUD - shows the player's current distance/score live during a run.
/// No styling, just functional text. Attach to an empty "HUDManager" GameObject
/// in your GamePlay scene, or directly to the Canvas.
/// </summary>
public class HUDManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private int pointsPerCoin = 10; // must match GameManager's value

    private void Update()
    {
        if (player == null || scoreText == null) return;
        if (player.IsGameOver) return; // freeze the number once game over hits

        int distanceScore = Mathf.RoundToInt(player.CurrentDistance);
        int coinScore = (GameManager.Instance != null ? GameManager.Instance.CoinsThisRun : 0) * pointsPerCoin;
        int guardBonus = (GameManager.Instance != null ? GameManager.Instance.CurrentGuardBonus : 0);
        int liveScore = distanceScore + coinScore + guardBonus;

        scoreText.text = "Score: " + liveScore;
    }
}