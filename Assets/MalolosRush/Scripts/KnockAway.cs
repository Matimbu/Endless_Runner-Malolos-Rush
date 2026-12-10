using UnityEngine;

/// <summary>
/// 9 Dec 2026 (DON on the phone: "when crash it just boom disappear, awkward"): an obstacle the runner smashes while protected (Motorcycle /
/// Kalesa ride, revive shield, 2UP life) used to vanish in the frame of the hit. Now it is knocked away like in a cartoon: launched forward
/// and up, away from the runner's side, tumbling, then it shrinks out and goes back to its pool. Its colliders and its own mover are
/// switched off while it flies, and everything is put back before it is collected (or if the spawner recycles it first).
/// </summary>
public sealed class KnockAway : MonoBehaviour
{
    const float Life = .85f, ShrinkFrom = .55f, Gravity = 22f;
    Vector3 velocity, spinAxis, baseScale; float spinSpeed, t;
    Collider[] colliders; bool[] colliderWas; Behaviour[] paused; Rigidbody[] bodies; bool[] bodyWasKinematic; Quaternion baseRotation;
    bool finished;

    /// <summary>Knocks 'target' away from 'hitFrom' (the runner); 'forward' is the run direction, 'runnerSpeed' in m/s.</summary>
    public static void Launch(GameObject target, Vector3 hitFrom, Vector3 forward, float runnerSpeed)
    {
        if (target == null || !target.activeInHierarchy || target.GetComponent<KnockAway>() != null) { return; }
        var k = target.AddComponent<KnockAway>();
        k.Begin(hitFrom, forward, runnerSpeed);
    }

    void Begin(Vector3 hitFrom, Vector3 forward, float runnerSpeed)
    {
        baseScale = transform.localScale; baseRotation = transform.localRotation;
        colliders = GetComponentsInChildren<Collider>(true);
        colliderWas = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++) { colliderWas[i] = colliders[i].enabled; colliders[i].enabled = false; }
        // stop whatever drives it (traffic mover, pickups' spinners, rigidbodies) while it flies
        var movers = new System.Collections.Generic.List<Behaviour>();
        foreach (var b in GetComponentsInChildren<Behaviour>())
        {
            if (b == null || b == this || !b.enabled) continue;
            if (b is VehicleMover || b.GetType().Name.Contains("Mover") || b.GetType().Name.Contains("Spin")) { b.enabled = false; movers.Add(b); }
        }
        paused = movers.ToArray();
        bodies = GetComponentsInChildren<Rigidbody>(); bodyWasKinematic = new bool[bodies.Length];
        for (int i = 0; i < bodies.Length; i++) { bodyWasKinematic[i] = bodies[i].isKinematic; bodies[i].isKinematic = true; }

        // size decides how far it flies: a cone or a sign flips high, a bus only rocks up and slides
        float size = 2f;
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); size = b.size.magnitude; }
        float heavy = Mathf.InverseLerp(3f, 12f, size);   // 0 = small, 1 = bus-sized

        forward.y = 0f; forward = forward.sqrMagnitude > .01f ? forward.normalized : transform.forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        float s = Vector3.Dot(transform.position - hitFrom, side) >= 0f ? 1f : -1f;   // fly out to the side it was on
        // 9 Dec (phone clips: a float and a cart flew back into the camera): always faster than the runner, so it flies away ahead;
        // big pieces (floats, buses, arches) are shoved out to the side and only rock, small ones flip high
        velocity = forward * (runnerSpeed * 1.1f + Mathf.Lerp(8f, 5f, heavy))
                 + Vector3.up * Mathf.Lerp(8f, 2.5f, heavy)
                 + side * s * Mathf.Lerp(5f, 9f, heavy);
        spinAxis = (side * s + forward * .4f + Random.insideUnitSphere * .25f).normalized;
        spinSpeed = Mathf.Lerp(720f, 90f, heavy) * (Random.value < .5f ? 1f : -1f);
    }

    void Update()
    {
        if (finished) return;
        float dt = Time.deltaTime; t += dt;
        velocity += Vector3.down * Gravity * dt;
        transform.position += velocity * dt;
        transform.Rotate(spinAxis, spinSpeed * dt, Space.World);
        if (t > ShrinkFrom) transform.localScale = baseScale * Mathf.Max(.01f, 1f - Mathf.SmoothStep(0f, 1f, (t - ShrinkFrom) / (Life - ShrinkFrom)));
        if (t >= Life) Finish(true);
    }

    void Finish(bool collect)
    {
        if (finished) return;
        finished = true;
        Restore();
        var go = gameObject;
        Destroy(this);
        if (!collect || !go.activeInHierarchy) return;
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.CollectObject(go); else go.SetActive(false);
    }

    void Restore()
    {
        transform.localScale = baseScale; transform.localRotation = baseRotation;
        if (bodies != null) for (int i = 0; i < bodies.Length; i++) if (bodies[i] != null) bodies[i].isKinematic = bodyWasKinematic[i];
        if (colliders != null) for (int i = 0; i < colliders.Length; i++) if (colliders[i] != null) colliders[i].enabled = colliderWas[i];
        if (paused != null) foreach (var b in paused) if (b != null) b.enabled = true;
    }

    // recycled by the spawner (or the run reset) before the flight ended: put it back the way it was
    void OnDisable() { if (!finished) { finished = true; Restore(); Destroy(this); } }
}
