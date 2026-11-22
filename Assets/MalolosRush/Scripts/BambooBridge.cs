using UnityEngine;

/// <summary>
/// 21 Nov 2026 (DON: "shortcut alleys", picked the bamboo bridge): a pooled bamboo walkway that RoadSpawner places in one lane.
/// A ramp (RampLength m) climbs to DeckHeight, the deck runs to Length with one small gap; the runner can take the high route (dense coins)
/// or swipe away and stay on the road. Only the ramp and deck have colliders (plain ground, never an obstacle); posts, rails and flags are visual.
/// Built by Editor/BambooBridgeBuilder (Resources/Bridge/Obs_BambooBridge).
/// </summary>
public class BambooBridge : MonoBehaviour
{
    public const float RampLength = 9f, DeckHeight = 2.2f, Length = 69f, GapFrom = 40f, GapTo = 43.5f;

    /// <summary>Walkable height of the bridge top at 'z' metres from the ramp foot (0 off the bridge, the gap counts as deck for coin arcs).</summary>
    public static float HeightAt(float z) => z < 0f || z > Length ? 0f : z < RampLength ? DeckHeight * z / RampLength : DeckHeight;

    PlayerController player; bool cheered, warned, onDeck, fell, cleared;

    void OnEnable() { cheered = warned = onDeck = fell = cleared = false; }

    void Update()
    {
        if (fell || cleared) return;
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        if (player.IsGameOver) return;
        Vector3 d = player.transform.position - transform.position;
        float z = Vector3.Dot(d, transform.forward), x = Vector3.Dot(d, transform.right);
        bool inLane = Mathf.Abs(x) < 1.3f;
        if (z > RampLength && z < GapFrom && inLane && d.y > DeckHeight - .4f) onDeck = true;
        if (!cheered && z > RampLength && z < Length && inLane && d.y > DeckHeight - .4f)
        {
            cheered = true;
            RunFx.Say("SHORTCUT!", new Color(.55f, 1f, .45f));
            Lakas.Add(.3f, "bridge");
            AudioManager.PlayAccent(1.25f, .45f);
        }
        if (!onDeck) return;
        // 22 Nov (DON: "make the gap obvious that it needs a jump"): a big TALON! about 0.8 s before the gap
        float toGap = GapFrom - z;
        if (!warned && toGap > 0f && toGap < Mathf.Max(8f, player.EffectiveForwardSpeed * .8f) && inLane)
        {
            warned = true;
            RunFx.Shout("TALON!", new Color(1f, .3f, .25f));
            AudioManager.PlayAccent(1.5f, .5f);
        }
        // 22 Nov (DON: "when you fall, crash"): dropping into the gap is a crash (a shield or revive protection bounces you back up instead).
        if (z > GapFrom - .2f && z < GapTo + 2f && inLane && d.y < DeckHeight - 1f)
        {
            fell = true;
            if (player.TryAbsorbObstacleHit(null)) { player.LaunchFromPad(3f); RunFx.Say("SALO!", new Color(.55f, 1f, .45f)); }
            else { RunFx.Shout("NAHULOG!", new Color(1f, .3f, .25f)); player.TriggerGameOver(); }
        }
        if (z > GapTo + 2f) cleared = true;   // past the gap on the deck (or swiped off the bridge before it)
        if (!inLane && z < GapFrom) onDeck = false;
    }
}
