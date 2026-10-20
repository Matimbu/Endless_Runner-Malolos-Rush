using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a low ceiling over the road - the underside of a flyover, footbridge or tunnel - so
/// CameraFollow ducks under it, Subway Surfers tunnel style: the camera drops lower and closer for
/// the pass, keeps the runner in the same spot on screen, then rises back to its normal height.
///
/// No collider or physics layer needed (the structures above the road have no colliders). The zone is
/// a box standing on the road: the GameObject's position is the middle of its floor, Size.x spans the
/// road, Size.z runs along it, and Size.y is the height of the ceiling's underside above that floor.
///
/// Setup: empty GameObject on the road under the structure, rotate it to face along the road, add
/// this, set Size so the box top touches the underside. Make it a few metres longer than the
/// structure, since the camera trails behind the runner.
/// </summary>
public class CameraDuckZone : MonoBehaviour
{
    [Tooltip("x = across the road, y = ceiling height above this object's position (the underside), z = along the road")]
    [SerializeField] private Vector3 size = new Vector3(20f, 5f, 10f);

    private static readonly List<CameraDuckZone> active = new List<CameraDuckZone>();

    /// <summary>World height of the ceiling's underside.</summary>
    public float CeilingY => transform.position.y + size.y;

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    /// <summary>True if the point is under this ceiling (height ignored - only the footprint matters).</summary>
    public bool Covers(Vector3 worldPoint)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPoint - transform.position);
        return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
    }

    /// <summary>Lowest ceiling over the point, or +infinity when nothing is overhead.</summary>
    public static float LowestCeilingOver(Vector3 worldPoint)
    {
        float lowest = float.PositiveInfinity;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Covers(worldPoint)) lowest = Mathf.Min(lowest, active[i].CeilingY);
        return lowest;
    }

    public static bool AnyActive => active.Count > 0;

    // Draws the zone in the Scene view so it's easy to fit under the structure.
    private void OnDrawGizmos()
    {
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Vector3 centre = new Vector3(0f, size.y * 0.5f, 0f);
        Gizmos.color = new Color(0.2f, 0.9f, 0.9f, 0.15f); // teal, distinct from the trigger colours
        Gizmos.DrawCube(centre, size);
        Gizmos.color = new Color(0.2f, 0.9f, 0.9f, 0.9f);
        Gizmos.DrawWireCube(centre, size);
    }
}
