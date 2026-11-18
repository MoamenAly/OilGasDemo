using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Tour Manager")]
public class TourManager : MonoBehaviour
{
    [Tooltip("Usually the first-person player.")]
    public Transform player;

    [Tooltip("Active Tour Point children of this object, top to bottom, are the tour order. Drag them to reorder.")]
    public Transform pointsRoot;

    public GuideArrow arrow;
    public DataPopup popup;
    public AudioSource uiSource;
    public AudioClip arriveClip;

    public UnityEvent onTourComplete;

    void Start()
    {
        if (player != null)
            WalkSounds.Ensure(player.gameObject);
        if (GetComponent<HandCursor>() == null)
            gameObject.AddComponent<HandCursor>();
    }

    TourPoint[] points;
    int targetIndex;
    bool running;

    public void Begin()
    {
        points = CollectPoints();

        if (points.Length == 0)
        {
            Debug.LogWarning("Tour Manager has no active points under Points.", this);
            running = false;
            return;
        }

        targetIndex = 0;
        running = true;
        PointArrowAt(points[0]);
    }

    void Update()
    {
        if (!running || player == null || points == null || targetIndex >= points.Length) return;

        var point = points[targetIndex];
        if (point == null) return;

        Vector3 offset = player.position - point.transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > point.reachRadius * point.reachRadius) return;

        ShowPopup(point);
        LookAtPopup(point);
        if (uiSource != null && arriveClip != null)
            uiSource.PlayOneShot(arriveClip);

        targetIndex++;
        if (targetIndex < points.Length)
        {
            PointArrowAt(points[targetIndex]);
        }
        else
        {
            running = false;
            if (arrow != null)
                arrow.Hide();
            onTourComplete.Invoke();
        }
    }

    TourPoint[] CollectPoints()
    {
        var list = new List<TourPoint>();
        if (pointsRoot == null) return list.ToArray();

        for (int i = 0; i < pointsRoot.childCount; i++)
        {
            var child = pointsRoot.GetChild(i);
            if (!child.gameObject.activeInHierarchy) continue;
            var point = child.GetComponent<TourPoint>();
            if (point != null)
                list.Add(point);
        }
        return list.ToArray();
    }

    void ShowPopup(TourPoint point)
    {
        if (popup == null)
            popup = GetComponentInChildren<DataPopup>(true);
        if (popup == null) return;
        popup.gameObject.SetActive(true);
        popup.player = player;
        popup.Show(point);
    }

    void LookAtPopup(TourPoint point)
    {
        if (player == null) return;
        var look = player.GetComponent<ArrivalLook>();
        if (look == null)
            look = player.gameObject.AddComponent<ArrivalLook>();

        Vector3 focus = point.PanelPosition;
        float nearest = float.MaxValue;
        if (point.callouts != null)
        {
            foreach (var callout in point.callouts)
            {
                if (callout == null || callout.target == null) continue;
                float distance = (callout.target.position - player.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                focus = callout.target.position + Vector3.up * 0.55f;
            }
        }
        look.LookAt(focus);
    }

    void PointArrowAt(TourPoint point)
    {
        if (arrow == null) return;
        arrow.Show(player, point.transform, point.waypoints);
    }
}
