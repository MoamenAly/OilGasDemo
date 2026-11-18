using System.Collections;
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
    bool[] revealed;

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
        revealed = point.callouts != null ? new bool[point.callouts.Length] : null;
        shown = true;
        RevealPassedTargets();
    }

    void Update()
    {
        if (!shown || active == null) return;
        RevealPassedTargets();
    }

    void RevealPassedTargets()
    {
        var font = titleText != null ? titleText.font : TMP_Settings.defaultFontAsset;
        var items = active.callouts;
        if (items != null && items.Length > 0)
        {
            var cam = Camera.main;
            for (int i = 0; i < items.Length; i++)
            {
                if (revealed != null && revealed[i]) continue;
                var item = items[i];
                if (item == null || item.target == null) continue;
                if (player != null && Vector3.Distance(player.position, item.target.position) > passDistance)
                    continue;

                Spawn(item.title, item.text, item.target, BestLabel(item.target, cam, i, items.Length, item.labelOffset), font, 0f);
                if (revealed != null)
                    revealed[i] = true;
            }
            return;
        }

        if (revealed != null && revealed.Length == 1 && revealed[0]) return;
        var parts = active.CalloutParts();
        var camera = Camera.main;
        Spawn(active.title, active.description, parts[0], BestLabel(parts[0], camera, 0, parts.Length + 1, Vector3.zero), font, 0f);
        if (active.rows != null)
        {
            for (int i = 0; i < active.rows.Length; i++)
            {
                var part = parts[(i + 1) % parts.Length];
                Spawn(active.rows[i].key, active.rows[i].value, part, BestLabel(part, camera, i + 1, parts.Length + 1, Vector3.zero), font, 0.1f * (i + 1));
            }
        }
        revealed = new[] { true };
    }

    public static Vector3 BestLabel(Transform target, Camera cam, int index, int count, Vector3 preferred)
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

        float side = (index - (count - 1) * 0.5f) * 1.2f;
        if (preferred.sqrMagnitude > 0.05f && Mathf.Abs(Vector3.Dot(preferred, right)) > 0.2f)
            side = Mathf.Sign(Vector3.Dot(preferred, right)) * Mathf.Max(Mathf.Abs(side), 0.9f);

        float lift = 0.65f + (index % 3) * 0.32f;
        return origin + right * side + Vector3.up * lift + toEye * 0.4f;
    }

    public void Hide()
    {
        shown = false;
        active = null;
        revealed = null;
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
