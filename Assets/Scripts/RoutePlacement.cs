using UnityEngine;

/// <summary>
/// Remembers where the Build Route tool placed a landmark. When you move or rotate the landmark by hand in the
/// editor, the tool keeps your adjustment (as an offset from this spot) every time the route is rebuilt, instead
/// of putting it back. Editor data only; it does nothing at runtime.
/// </summary>
[DisallowMultipleComponent]
public class RoutePlacement : MonoBehaviour
{
    [Tooltip("Where Build Route put this object (world). Your hand adjustment is measured from here.")]
    public Vector3 placedPosition;
    public Quaternion placedRotation = Quaternion.identity;
}
