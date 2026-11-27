using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One video-style label. A line grows out of the part, then the label pops in at the end of it.
[DisallowMultipleComponent]
public class PartCallout : MonoBehaviour
{
    public Transform part;
    public string title = "Part";
    public string detail;
    public float delay;
    public TMP_FontAsset font;

    LineRenderer line;
    CanvasGroup group;
    RectTransform canvasRect;
    Transform dot;
    Vector3 fullScale;
    float age;
    bool built;

    static Material lineMaterial;
    static Sprite rounded;

    void Start()
    {
        Build();
    }

    void LateUpdate()
    {
        if (!built) return;

        var cam = Camera.main;
        if (cam != null)
            transform.rotation = TourPanelChrome.Facing(transform.position, cam.transform.position);

        age += Time.deltaTime;
        float lineK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - delay) / 0.32f));
        float labelK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - delay - 0.1f) / 0.28f));
        if (group != null)
            group.alpha = labelK;
        if (canvasRect != null)
            canvasRect.localScale = fullScale * Mathf.Lerp(0.86f, 1f, labelK);

        Vector3 start = part != null ? part.position : transform.position;
        Vector3 end = EdgeMiddle(start);
        Vector3 knee = Vector3.Lerp(start, end, 0.5f);

        float legA = Vector3.Distance(start, knee);
        float legB = Vector3.Distance(knee, end);
        float drawn = (legA + legB) * lineK;
        Vector3 mid;
        Vector3 tip;
        if (drawn <= legA || legB < 0.0001f)
        {
            float t = legA < 0.0001f ? 1f : Mathf.Clamp01(drawn / legA);
            mid = Vector3.Lerp(start, knee, t);
            tip = mid;
        }
        else
        {
            mid = knee;
            tip = Vector3.Lerp(knee, end, Mathf.Clamp01((drawn - legA) / legB));
        }

        if (line != null)
        {
            line.positionCount = 3;
            line.SetPosition(0, start);
            line.SetPosition(1, mid);
            line.SetPosition(2, tip);
            line.widthMultiplier = Hairline(cam, start, tip);
        }
        if (dot != null)
        {
            dot.position = start;
            float size = Mathf.Lerp(0.008f, 0.028f, lineK);
            float parentScale = dot.parent != null ? Mathf.Max(0.001f, dot.parent.lossyScale.x) : 1f;
            dot.localScale = Vector3.one * (size / parentScale);
        }
    }

    static float Hairline(Camera cam, Vector3 start, Vector3 end)
    {
        if (cam == null) return 0.004f;
        float distance = Vector3.Distance(cam.transform.position, (start + end) * 0.5f);
        distance = Mathf.Max(0.4f, distance);
        float world = 1f * distance * 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
        return Mathf.Clamp(world, 0.001f, 0.006f);
    }

    Vector3 EdgeMiddle(Vector3 from)
    {
        if (canvasRect == null) return transform.position;
        Rect rect = canvasRect.rect;
        Vector3 left = canvasRect.TransformPoint(new Vector3(rect.xMin, rect.center.y, 0f));
        Vector3 right = canvasRect.TransformPoint(new Vector3(rect.xMax, rect.center.y, 0f));
        Vector3 bottom = canvasRect.TransformPoint(new Vector3(rect.center.x, rect.yMin, 0f));

        Vector3 local = canvasRect.InverseTransformPoint(from);
        if (local.y < -Mathf.Abs(local.x) * 0.35f)
            return bottom;
        return local.x >= 0f ? right : left;
    }

    void OnDestroy()
    {
        if (dot != null)
            Destroy(dot.gameObject);
    }

    void Build()
    {
        if (built) return;
        built = true;

        var canvasObject = new GameObject("Canvas");
        canvasObject.transform.SetParent(transform, false);
        canvasRect = canvasObject.AddComponent<RectTransform>();
        float textWidth = Mathf.Clamp((string.IsNullOrEmpty(title) ? 8 : title.Length) * 15f + 48f, 160f, 460f);
        canvasRect.sizeDelta = string.IsNullOrEmpty(detail) ? new Vector2(textWidth, 46f) : new Vector2(Mathf.Max(textWidth, 260f), 78f);
        fullScale = Vector3.one * 0.00235f;
        canvasRect.localScale = fullScale;

        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var cam = Camera.main;
        if (cam != null)
            canvas.worldCamera = cam;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        group = canvasObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var background = new GameObject("Background");
        background.transform.SetParent(canvasObject.transform, false);
        var backgroundRect = background.AddComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        var image = background.AddComponent<Image>();
        image.sprite = Rounded();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.06f, 0.07f, 0.08f, 0.94f);
        image.raycastTarget = false;

        AddLabel(background.transform, "Title", title, 22f, FontStyles.Bold, Color.white, string.IsNullOrEmpty(detail) ? 36f : 30f);
        if (!string.IsNullOrEmpty(detail))
            AddLabel(background.transform, "Detail", detail, 13f, FontStyles.Normal, new Color(0.82f, 0.86f, 0.9f, 1f), 28f);

        var layout = background.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 6, 6);
        layout.spacing = 0f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        line = AddLine(Color.white, 0.002f);
        dot = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        var collider = dot.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
        dot.gameObject.name = "Dot";
        dot.SetParent(part != null ? part : transform, true);
        dot.position = part != null ? part.position : transform.position;
        dot.localScale = Vector3.one * 0.02f;
        var dotRenderer = dot.GetComponent<Renderer>();
        if (dotRenderer != null)
            dotRenderer.sharedMaterial = lineMaterial;
    }

    static Sprite Rounded()
    {
        if (rounded != null) return rounded;
        const int size = 64;
        const int radius = 6;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < radius) dx = radius - x;
                else if (x > size - 1 - radius) dx = x - (size - 1 - radius);
                if (y < radius) dy = radius - y;
                else if (y > size - 1 - radius) dy = y - (size - 1 - radius);
                bool inside = (dx == 0f && dy == 0f) || dx * dx + dy * dy <= radius * radius;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        rounded = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return rounded;
    }

    void AddLabel(Transform parent, string name, string value, float size, FontStyles style, Color color, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var element = go.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.flexibleWidth = 1f;

        var text = go.AddComponent<RTLTextMeshPro>();
        if (font != null)
            text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
    }

    LineRenderer AddLine(Color color, float width)
    {
        if (lineMaterial == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            lineMaterial = new Material(shader);
            if (lineMaterial.HasProperty("_BaseMap"))
                lineMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (lineMaterial.HasProperty("_BaseColor"))
                lineMaterial.SetColor("_BaseColor", color);
            lineMaterial.color = color;
        }

        var renderer = gameObject.AddComponent<LineRenderer>();
        renderer.sharedMaterial = lineMaterial;
        renderer.useWorldSpace = true;
        renderer.positionCount = 3;
        renderer.widthMultiplier = width;
        renderer.numCapVertices = 2;
        renderer.alignment = LineAlignment.View;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.startColor = color;
        renderer.endColor = color;
        renderer.textureMode = LineTextureMode.Stretch;
        return renderer;
    }
}
