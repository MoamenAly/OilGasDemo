using UnityEngine;

/// <summary>
/// Optional settings on a guide path point. When Steer is on, the arrow passes through this point
/// in the direction the point faces (its blue Z axis, kept level).
/// </summary>
[DisallowMultipleComponent]
public class TourPathPoint : MonoBehaviour
{
    [Tooltip("Use this point's rotation to set the direction of the arrow here. Off = automatic smooth curve.")]
    public bool steer = true;

    [Tooltip("How far the bend reaches. Lower = tighter turn at this point, higher = wider sweep.")]
    [Range(0.2f, 2f)]
    public float curveStrength = 1f;

    /// <summary>Level direction the arrow follows through this point, or zero when the point does not steer.</summary>
    public Vector3 SteerDirection
    {
        get
        {
            if (!steer || !isActiveAndEnabled)
                return Vector3.zero;

            Vector3 forward = transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude < 0.0001f ? Vector3.zero : forward.normalized;
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 direction = SteerDirection;
        if (direction == Vector3.zero)
            return;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Vector3 start = transform.position + Vector3.up * 0.1f;
        Vector3 end = start + direction * curveStrength;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawLine(end, end - Quaternion.Euler(0f, 25f, 0f) * direction * 0.25f);
        Gizmos.DrawLine(end, end - Quaternion.Euler(0f, -25f, 0f) * direction * 0.25f);
    }
}
