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

    PlayerController player; bool cheered;

    void OnEnable() { cheered = false; }

    void Update()
    {
        if (cheered) return;
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        Vector3 d = player.transform.position - transform.position;
        float z = Vector3.Dot(d, transform.forward), x = Vector3.Dot(d, transform.right);
        if (z > RampLength && z < Length && Mathf.Abs(x) < 1.3f && d.y > DeckHeight - .4f)
        {
            cheered = true;
            RunFx.Say("SHORTCUT!", new Color(.55f, 1f, .45f));
            Lakas.Add(.3f, "bridge");
            AudioManager.PlayAccent(1.25f, .45f);
        }
    }
}
