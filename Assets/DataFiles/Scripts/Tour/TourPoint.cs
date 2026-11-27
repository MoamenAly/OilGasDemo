using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TourPointRow
{
    public string key;
    public string value;
}

[Serializable]
public class TourCallout
{
    [Tooltip("The object this popup points at. The line starts here.")]
    public Transform target;

    public string title;

    [TextArea(1, 3)]
    public string text;

    [Tooltip("Preferred side. While playing, the label is placed where it is clearest from where you are standing.")]
    public Vector3 labelOffset = new Vector3(1.1f, 0.85f, 0f);
}

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Tour Point")]
public class TourPoint : MonoBehaviour
{
    public string title = "Point";

    [TextArea(2, 5)]
    public string description;

    public TourPointRow[] rows;

    [Header("Popups")]
    [Tooltip("One popup per object. Assign the object, then type the text. The label appears beside that object with a line back to it.")]
    public TourCallout[] callouts;

    [Tooltip("How close the player must walk, in metres, before this point opens.")]
    public float reachRadius = 3f;

    [Tooltip("Where the shared info panel stands. Defaults to 1.7 m above this point.")]
    public Transform panelAnchor;

    [Tooltip("Where the floor guide begins. Leave empty and it starts in front of the player.")]
    public Transform guideStart;

    [Tooltip("Bends between the guide start and this point. No bends is a straight line. One bend curves around that point.")]
    public Transform[] waypoints;

    public Vector3 PanelPosition => panelAnchor != null
        ? panelAnchor.position
        : transform.position + Vector3.up * 1.7f;

    static readonly List<Vector3> preview = new List<Vector3>(8);
    static readonly List<Vector3> curved = new List<Vector3>(64);

    public Transform[] CalloutParts()
    {
        var list = new List<Transform>();
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (child.name.StartsWith("Part"))
                list.Add(child);
        }
        if (list.Count > 0) return list.ToArray();

        Vector3[] local =
        {
            new Vector3(-1.1f, 0.7f, 0.3f),
            new Vector3(1.15f, 1.0f, -0.2f),
            new Vector3(0.15f, 1.35f, 0.9f)
        };
        for (int i = 0; i < local.Length; i++)
        {
            var marker = new GameObject("Part " + (i + 1));
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = local[i];
            list.Add(marker.transform);
        }
        return list.ToArray();
    }

    void OnValidate()
    {
        reachRadius = Mathf.Max(0.2f, reachRadius);
        WirePathFromChildren();
    }

    public void WirePathFromChildren()
    {
        var bends = new List<Transform>();
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (child.name == "Guide Start")
                guideStart = child;
            else if (child.name.StartsWith("Waypoint"))
                bends.Add(child);
        }
        waypoints = bends.ToArray();
    }

    public TourPoint NextPoint()
    {
        if (transform.parent == null) return null;
        for (int i = transform.GetSiblingIndex() + 1; i < transform.parent.childCount; i++)
        {
            var next = transform.parent.GetChild(i).GetComponent<TourPoint>();
            if (next != null && next.gameObject.activeInHierarchy)
                return next;
        }
        return null;
    }

    void OnDrawGizmos()
    {
        Draw(false);
    }

    void OnDrawGizmosSelected()
    {
        Draw(true);
    }

    void DrawGuide(Vector3 from, Transform[] bends, Vector3 to, bool selected)
    {
        Gizmos.color = new Color(0.1f, 0.9f, 1f, selected ? 0.8f : 0.3f);
        preview.Clear();
        preview.Add(from);
        if (bends != null)
        {
            foreach (var waypoint in bends)
            {
                if (waypoint == null) continue;
                preview.Add(waypoint.position);
            }
        }
        preview.Add(to);
        float radius = 0.8f;
        var arrow = FindObjectOfType<GuideArrow>();
        if (arrow != null)
            radius = arrow.curveRadius;
        GuideArrow.Sample(preview, curved, radius);
        for (int i = 1; i < curved.Count; i++)
            Gizmos.DrawLine(curved[i - 1], curved[i]);
    }

    void Draw(bool selected)
    {
        Gizmos.color = selected
            ? new Color(0.1f, 0.95f, 1f, 0.95f)
            : new Color(0.1f, 0.9f, 1f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, reachRadius);
        Gizmos.DrawLine(transform.position, PanelPosition);
        if (callouts != null)
        {
            foreach (var callout in callouts)
            {
                if (callout == null || callout.target == null) continue;
                Vector3 label = callout.target.position + callout.labelOffset;
                Gizmos.DrawLine(callout.target.position, label);
                Gizmos.DrawWireSphere(callout.target.position, 0.06f);
                Gizmos.DrawWireCube(label, new Vector3(0.7f, 0.22f, 0.02f));
            }
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (!child.name.StartsWith("Part")) continue;
            Gizmos.DrawSphere(child.position, 0.12f);
            Gizmos.DrawLine(child.position, child.position + Vector3.up * 0.7f);
        }
        if (guideStart != null)
            Gizmos.DrawWireSphere(guideStart.position, 0.18f);
        if (waypoints != null)
        {
            foreach (var waypoint in waypoints)
            {
                if (waypoint == null) continue;
                Gizmos.DrawWireSphere(waypoint.position, 0.2f);
            }
        }

        if (guideStart != null)
            DrawGuide(guideStart.position, waypoints, transform.position, selected);

        var next = NextPoint();
        if (next != null && next.guideStart == null)
            DrawGuide(transform.position, next.waypoints, next.transform.position, selected);

#if UNITY_EDITOR
        int order = 1;
        if (transform.parent != null)
        {
            order = 0;
            for (int i = 0; i <= transform.GetSiblingIndex() && i < transform.parent.childCount; i++)
            {
                var sibling = transform.parent.GetChild(i);
                if (!sibling.gameObject.activeInHierarchy) continue;
                if (sibling.GetComponent<TourPoint>() != null)
                    order++;
            }
        }
        UnityEditor.Handles.Label(transform.position + Vector3.up * (reachRadius + 0.15f), order + ". " + title);
#endif
    }
}
