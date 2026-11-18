using RTLTMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Info Panel")]
public class InfoPanel : MonoBehaviour
{
    public RTLTextMeshPro titleText;
    public RTLTextMeshPro descriptionText;
    public Transform rowRoot;
    public GameObject rowTemplate;
    public CanvasGroup canvasGroup;
    public float followSharpness = 8f;

    Transform anchor;
    bool shown;
    Vector3 fullScale = Vector3.one;
    bool scaleCaptured;
    Coroutine reveal;

    void Awake()
    {
        EnsureChrome();
        if (rowTemplate != null)
            rowTemplate.SetActive(false);
        HideImmediate();
    }

    public void Show(TourPoint point)
    {
        if (point == null) return;

        if (titleText != null) titleText.text = point.title;
        if (descriptionText != null) descriptionText.text = point.description;
        RebuildRows(point.rows);

        anchor = point.panelAnchor != null ? point.panelAnchor : point.transform;
        transform.position = anchor.position;
        shown = true;

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        FaceCamera();
        if (reveal != null)
            StopCoroutine(reveal);
        reveal = StartCoroutine(Reveal());
    }

    public void Hide()
    {
        shown = false;
        anchor = null;
        HideImmediate();
    }

    void HideImmediate()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    void LateUpdate()
    {
        if (!shown || anchor == null) return;
        float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, anchor.position, t);
        FaceCamera();
    }

    void FaceCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 toCamera = cam.transform.position - transform.position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.0001f) return;
        transform.rotation = TourPanelChrome.Facing(transform.position, cam.transform.position);
    }

    System.Collections.IEnumerator Reveal()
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

    void EnsureChrome()
    {
        if (TourPanelChrome.HasChrome(transform)) return;

        var canvas = GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;

        TMPro.TMP_FontAsset font = titleText != null ? titleText.font : null;
        if (font == null && descriptionText != null)
            font = descriptionText.font;

        var built = TourPanelChrome.BuildInfo(canvas.transform, font, NewChild);
        titleText = built.title;
        descriptionText = built.description;
        rowRoot = built.rowRoot;
        rowTemplate = built.rowTemplate;
        canvasGroup = built.group;
    }

    static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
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
