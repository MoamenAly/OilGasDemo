using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Compact data card that pops in at a tour point. Replaces the standing info panel.
[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Data Popup")]
public class DataPopup : MonoBehaviour
{
    public RTLTextMeshPro titleText;
    public RTLTextMeshPro descriptionText;
    public Transform rowRoot;
    public GameObject rowTemplate;
    public CanvasGroup canvasGroup;

    public Transform player;
    public float passDistance = 4.5f;

    Transform anchor;
    bool shown;
    Vector3 fullScale = Vector3.one;
    bool scaleCaptured;
    Coroutine reveal;
    TourPoint active;

    void Awake()
    {
        if (rowTemplate != null)
            rowTemplate.SetActive(false);
        HideImmediate();
    }

    public void Show(TourPoint point)
    {
        if (point == null) return;

        ClearCallouts();
        var oldCanvas = GetComponentInChildren<Canvas>(true);
        if (oldCanvas != null)
            oldCanvas.gameObject.SetActive(false);

        active = point;
        shown = true;
        RevealInOrder();
    }

    const float Step = 0.55f;

    void RevealInOrder()
    {
        var font = titleText != null ? titleText.font : TMP_Settings.defaultFontAsset;
        var items = active.callouts;
        var cam = Camera.main;
        if (items != null && items.Length > 0)
        {
            var live = new List<TourCallout>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null || items[i].target == null) continue;
                live.Add(items[i]);
            }
            var spots = new List<Vector3>(live.Count);
            for (int i = 0; i < live.Count; i++)
                spots.Add(NearTarget(live[i].target, cam, i, live.Count, live[i].labelOffset));
            Separate(spots, cam);
            for (int i = 0; i < live.Count; i++)
                Spawn(live[i].title, live[i].text, live[i].target, spots[i], font, i * Step);
            return;
        }

        var parts = active.CalloutParts();
        int count = 1 + (active.rows != null ? active.rows.Length : 0);
        var places = new List<Vector3>(count);
        places.Add(NearTarget(parts[0], cam, 0, count, Vector3.zero));
        if (active.rows != null)
        {
            for (int i = 0; i < active.rows.Length; i++)
                places.Add(NearTarget(parts[(i + 1) % parts.Length], cam, i + 1, count, Vector3.zero));
        }
        Separate(places, cam);
        Spawn(active.title, active.description, parts[0], places[0], font, 0f);
        if (active.rows == null) return;
        for (int i = 0; i < active.rows.Length; i++)
        {
            var part = parts[(i + 1) % parts.Length];
            Spawn(active.rows[i].key, active.rows[i].value, part, places[i + 1], font, (i + 1) * Step);
        }
    }

    static Vector3 NearTarget(Transform target, Camera cam, int index, int count, Vector3 preferred)
    {
        Vector3 origin = target.position;
        Vector3 toEye = cam != null ? cam.transform.position - origin : Vector3.back;
        toEye.y = 0f;
        if (toEye.sqrMagnitude < 0.04f)
            toEye = cam != null ? -cam.transform.forward : Vector3.forward;
        toEye.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, toEye);
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.right;
        right.Normalize();

        float side = (index - (count - 1) * 0.5f) * 0.28f;
        if (preferred.sqrMagnitude > 0.05f)
            side = Mathf.Sign(Vector3.Dot(preferred, right)) * Mathf.Max(Mathf.Abs(side), 0.22f);

        return origin + right * side + Vector3.up * 0.38f + toEye * 0.12f;
    }

    static void Separate(List<Vector3> spots, Camera cam)
    {
        if (cam == null || spots == null || spots.Count < 2) return;
        Vector3 right = cam.transform.right;
        Vector3 up = cam.transform.up;
        const float needX = 0.86f;
        const float needY = 0.28f;
        for (int pass = 0; pass < 12; pass++)
        {
            bool moved = false;
            for (int i = 1; i < spots.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    Vector3 delta = spots[i] - spots[j];
                    float x = Vector3.Dot(delta, right);
                    float y = Vector3.Dot(delta, up);
                    float overlapX = needX - Mathf.Abs(x);
                    float overlapY = needY - Mathf.Abs(y);
                    if (overlapX <= 0.001f || overlapY <= 0.001f) continue;
                    Vector3 push = overlapY <= overlapX
                        ? up * (y >= 0f ? 1f : -1f) * (overlapY + 0.03f)
                        : right * (x >= 0f ? 1f : -1f) * (overlapX + 0.03f);
                    if (Mathf.Abs(x) < 0.001f && Mathf.Abs(y) < 0.001f)
                        push = up * (overlapY + 0.03f);
                    spots[i] += push;
                    moved = true;
                }
            }
            if (!moved) return;
        }
    }

    public void Hide()
    {
        shown = false;
        active = null;
        anchor = null;
        if (reveal != null)
            StopCoroutine(reveal);
        HideImmediate();
    }

    void HideImmediate()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    void LateUpdate()
    {
        if (!shown || transform.Find("Callout") != null) return;
        FaceCamera();
    }

    void Spawn(string label, string detail, Transform part, Vector3 labelPosition, TMP_FontAsset font, float delay)
    {
        var go = new GameObject("Callout");
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        go.transform.position = labelPosition;
        var callout = go.AddComponent<PartCallout>();
        callout.part = part;
        callout.title = string.IsNullOrEmpty(label) ? "Part" : label;
        callout.detail = detail;
        callout.delay = delay;
        callout.font = font;
        go.SetActive(true);
    }

    static Vector3 LabelOffset(Transform point, Vector3 from, int index, float distance)
    {
        Vector3 outward = from - point.position;
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.05f)
            outward = Quaternion.Euler(0f, index * 52f, 0f) * point.forward;
        if (outward.sqrMagnitude < 0.05f)
            outward = Vector3.forward;
        return from + outward.normalized * distance + Vector3.up * (0.75f + index * 0.08f);
    }

    void ClearCallouts()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            if (child.name != "Callout") continue;
            DestroyImmediate(child.gameObject);
        }
    }

    void FaceCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = TourPanelChrome.Facing(transform.position, cam.transform.position);
    }

    IEnumerator Reveal()
    {
        var rect = canvasGroup != null ? canvasGroup.GetComponent<RectTransform>() : null;
        if (rect != null && !scaleCaptured)
        {
            fullScale = rect.localScale;
            scaleCaptured = true;
        }

        float duration = 0.34f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            if (canvasGroup != null)
                canvasGroup.alpha = k;
            if (rect != null)
                rect.localScale = fullScale * Mathf.Lerp(0.86f, 1f, k);
            yield return null;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        if (rect != null)
            rect.localScale = fullScale;
    }

    void RebuildRows(TourPointRow[] rows)
    {
        if (rowRoot == null || rowTemplate == null) return;

        for (int i = rowRoot.childCount - 1; i >= 0; i--)
        {
            var child = rowRoot.GetChild(i).gameObject;
            if (child == rowTemplate) continue;
            DestroyImmediate(child);
        }

        if (rows == null) return;
        foreach (var row in rows)
        {
            var item = Instantiate(rowTemplate, rowRoot);
            item.SetActive(true);
            var labels = item.GetComponentsInChildren<RTLTextMeshPro>(true);
            if (labels.Length > 0) labels[0].text = row.key;
            if (labels.Length > 1) labels[1].text = row.value;
        }

        if (rowRoot is RectTransform rect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }
}
