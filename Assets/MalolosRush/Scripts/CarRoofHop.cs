using UnityEngine;

/// <summary>
/// 27 Nov 2026 (Claude Code, DON: "build cars so they jump over and run over it on the roads").
/// On a parked car obstacle (Obs_ParkedSedan_Game / Obs_ParkedSUV_Game, made by Editor/JumpObstaclesBuilder.cs).
/// The car is a stopped vehicle in a side lane: dodge it, or JUMP before it and this gives a small lift so the runner lands on
/// the roof (PlayerController's rooftop run then lets them run across it and drop off the back). Running into it without jumping
/// is still a crash, like every stopped vehicle. Landing on top the first time shows "SAKAY!" and a gold burst.
/// No trigger colliders (they could confuse the spawner's lane checks): it just watches the runner's position each frame.
/// </summary>
public class CarRoofHop : MonoBehaviour
{
    [Tooltip("How far before the car's near end a jump still gets the lift onto the roof (m)")]
    [SerializeField] float assistReach = 3.2f;
    [Tooltip("Apex above the roof for the lift (m)")]
    [SerializeField] float apexAboveRoof = .3f;   // low, so the arc comes down ON the roof instead of sailing over

    static PlayerController player;
    static CharacterController playerBody;
    Collider body;
    float roofTop = -1f, halfLen, halfWidth, ignoreUntil;
    bool lifted, praised, ignoring, dropped;

    void OnEnable() { lifted = false; praised = false; dropped = false; roofTop = -1f; StopIgnoring(); }
    void OnDisable() => StopIgnoring();

    // while the lifted runner rises past the bumper the car does not block them (like PlayerController's roof hop); collisions come back
    // as soon as the feet are at roof height, so they land on top, or after a short time if they somehow never get there
    void StopIgnoring()
    {
        if (ignoring && body != null && playerBody != null) Physics.IgnoreCollision(playerBody, body, false);
        ignoring = false;
    }

    void Measure()
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { roofTop = 1.5f; halfLen = 2.2f; halfWidth = .9f; return; }
        Bounds b = default; bool any = false;
        foreach (var r in rs)
        {
            if (r is ParticleSystemRenderer || r.name.StartsWith("Hazard")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        roofTop = b.max.y - transform.position.y;
        halfLen = Mathf.Max(b.extents.x, b.extents.z);
        halfWidth = Mathf.Min(b.extents.x, b.extents.z);
    }

    void Update()
    {
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; playerBody = player.GetComponent<CharacterController>(); }
        if (body == null) body = GetComponent<Collider>();
        if (player.IsGameOver || Time.timeScale <= 0f) return;
        if (roofTop < 0f) Measure();

        var pt = player.transform;
        Vector3 f = pt.forward; f.y = 0f; if (f.sqrMagnitude < .01f) return; f.Normalize();
        Vector3 d = transform.position - pt.position; d.y = 0f;
        float ahead = Vector3.Dot(d, f);
        float side = Vector3.Dot(d, Vector3.Cross(Vector3.up, f));
        if (Mathf.Abs(side) > halfWidth + .45f) return;   // another lane
        float feet = pt.position.y - transform.position.y;
        float nearEnd = ahead - halfLen;                  // metres from the runner to the car's near bumper

        // a jump before the car: lift the arc so it lands on the roof instead of the bonnet
        if (!lifted && player.IsAirborne && nearEnd > -.3f && nearEnd < assistReach && feet > .04f && feet < roofTop - .05f)
        {
            lifted = true;
            player.LaunchFromPad(roofTop - feet + apexAboveRoof);
            if (body != null && playerBody != null) { Physics.IgnoreCollision(playerBody, body, true); ignoring = true; ignoreUntil = Time.time + .6f; }
        }
        if (ignoring && (feet >= roofTop - .05f || Time.time > ignoreUntil || nearEnd < -2f * halfLen)) StopIgnoring();
        // over the front half of the roof and still above it: drop onto the roof (a 4 m car is crossed in 0.2 s at full speed)
        if (lifted && !dropped && !ignoring && Mathf.Abs(ahead) < halfLen * .7f && feet > roofTop + .08f)
        {
            dropped = true;
            player.SnapDown(9f);
        }
        // first landing on top: a little celebration
        if (!praised && player.IsOnRoof && Mathf.Abs(ahead) < halfLen + .3f && feet > roofTop - .6f)
        {
            praised = true;
            RunFx.Say("SAKAY!", new Color(1f, .82f, .2f));
            RunFx.Burst(pt.position + Vector3.up * 1.2f, new Color(1f, .78f, .15f), 14);
        }
    }
}
