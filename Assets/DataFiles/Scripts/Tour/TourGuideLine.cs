using UnityEngine;

/// <summary>
/// A single arc from the player to the current part. Width, height, and color update in the editor.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class TourGuideLine : MonoBehaviour
{
    [SerializeField] private float width = 0.2f;
    [SerializeField] private float arcHeight = 2f;
    [SerializeField, Range(4, 48)] private int detail = 20;
    [SerializeField] private Color color = new Color(1f, 0.85f, 0.2f, 1f);

    private LineRenderer lineRenderer;
    private Transform from;
    private Transform to;
    private Vector3 lastFrom;
    private Vector3 lastTo;
    private float lastWidth;
    private float lastArc;
    private Color lastColor;

    public void Show(Transform start, Transform end)
    {
        from = start;
        to = end;
        enabled = true;
        Draw(false);
    }

    public void Hide()
    {
        from = null;
        to = null;
        CacheLine();
        if (lineRenderer != null)
            lineRenderer.positionCount = 0;
    }

    private void LateUpdate()
    {
        Draw(false);
    }

    private void OnValidate()
    {
        Draw(true);
    }

    private void Draw(bool force)
    {
        CacheLine();
        if (lineRenderer == null || from == null || to == null)
            return;

        Vector3 start = from.position;
        Vector3 end = to.position;
        if (!force && start == lastFrom && end == lastTo && Mathf.Approximately(lastWidth, width) && Mathf.Approximately(lastArc, arcHeight) && lastColor == color)
            return;

        lastFrom = start;
        lastTo = end;
        lastWidth = width;
        lastArc = arcHeight;
        lastColor = color;

        lineRenderer.enabled = true;
        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = Mathf.Max(2, detail);
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;

        Vector3 control = (start + end) * 0.5f + Vector3.up * arcHeight;
        int count = lineRenderer.positionCount;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : i / (float)(count - 1);
            Vector3 point = Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, end, t), t);
            lineRenderer.SetPosition(i, point);
        }
    }

    private void CacheLine()
    {
        if (lineRenderer == null)
            lineRenderer = GetComponent<LineRenderer>();
    }
}
