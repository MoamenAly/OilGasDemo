using System;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the framed panel from the reference: white header, dark body, cyan corner brackets.
public static class TourPanelChrome
{
    public static readonly Color Cyan = new Color(0.16f, 0.86f, 0.95f, 1f);
    public static readonly Color Panel = new Color(0.035f, 0.055f, 0.08f, 0.94f);
    public static readonly Color Header = new Color(0.94f, 0.96f, 0.97f, 1f);
    public static readonly Color Ink = new Color(0.08f, 0.11f, 0.15f, 1f);
    public static readonly Color Body = new Color(0.84f, 0.9f, 0.93f, 1f);
    public const string HeaderLabel = "SIMULXR OWT";

    public static Vector2 HandHotspot = new Vector2(31f, 4f);

    static Sprite rounded;
    static Sprite glow;
    static Sprite hand;
    static Texture2D handTexture;

    public class WelcomeBuilt
    {
        public RTLTextMeshPro title;
        public RTLTextMeshPro message;
        public RTLTextMeshPro buttonLabel;
        public Button button;
        public RectTransform cursor;
        public CanvasGroup group;
    }

    public class InfoBuilt
    {
        public RTLTextMeshPro title;
        public RTLTextMeshPro description;
        public Transform rowRoot;
        public GameObject rowTemplate;
        public CanvasGroup group;
    }

    // uGUI draws its front on the opposite side of the transform forward axis.
    // Pointing forward at the camera shows the text mirrored.
    public static Quaternion Facing(Vector3 panelPosition, Vector3 cameraPosition)
    {
        Vector3 toCamera = cameraPosition - panelPosition;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.0001f)
            toCamera = Vector3.back;
        return Quaternion.LookRotation(-toCamera, Vector3.up);
    }

    public static bool HasChrome(Transform root)
    {
        if (root == null) return false;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == "Chrome")
                return true;
        }
        return false;
    }

    public static WelcomeBuilt BuildWelcome(Transform canvas, TMP_FontAsset font, Func<string, Transform, GameObject> create)
    {
        Clear(canvas);
        var canvasRect = canvas as RectTransform;
        if (canvasRect != null)
            canvasRect.sizeDelta = new Vector2(700f, 520f);

        var result = new WelcomeBuilt();
        var chrome = Child(create, "Chrome", canvas);
        Stretch(chrome);

        var header = Child(create, "Header", chrome);
        AnchorTop(header, 64f);
        AddImage(header.gameObject, Header, false);

        var headerText = AddText(create, header, "Header Label", font, 26f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Ink);
        Stretch(headerText.rectTransform);
        headerText.margin = new Vector4(26f, 0f, 16f, 0f);
        headerText.text = HeaderLabel;

        var body = Child(create, "Body", chrome);
        Stretch(body);
        body.offsetMax = new Vector2(0f, -64f);
        AddImage(body.gameObject, Panel, true);
        AddBrackets(create, body);

        var content = Child(create, "Content", body);
        Stretch(content);
        content.offsetMin = new Vector2(36f, 28f);
        content.offsetMax = new Vector2(-36f, -24f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.padding = new RectOffset(8, 8, 18, 8);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        result.title = AddText(create, content, "Title", font, 34f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        Preferred(result.title, 52f, 0f);
        result.message = AddText(create, content, "Message", font, 20f, FontStyles.Normal, TextAlignmentOptions.Center, Body);
        Preferred(result.message, 110f, 1f);

        var slot = Child(create, "Button Slot", content);
        var slotLayout = slot.gameObject.AddComponent<LayoutElement>();
        slotLayout.preferredHeight = 150f;
        slotLayout.flexibleWidth = 1f;

        var glowRect = Child(create, "Glow", slot);
        glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
        glowRect.sizeDelta = new Vector2(210f, 210f);
        var glowImage = glowRect.gameObject.AddComponent<Image>();
        glowImage.sprite = GlowSprite();
        glowImage.color = new Color(Cyan.r, Cyan.g, Cyan.b, 0.85f);
        glowImage.raycastTarget = false;

        var buttonRect = Child(create, "START", slot);
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(460f, 72f);
        var buttonImage = buttonRect.gameObject.AddComponent<Image>();
        buttonImage.sprite = RoundedSprite();
        buttonImage.type = Image.Type.Sliced;
        buttonImage.color = Cyan;
        result.button = buttonRect.gameObject.AddComponent<Button>();
        result.button.targetGraphic = buttonImage;
        var colors = result.button.colors;
        colors.highlightedColor = new Color(0.55f, 0.95f, 1f, 1f);
        colors.pressedColor = new Color(0.1f, 0.65f, 0.75f, 1f);
        colors.fadeDuration = 0.08f;
        result.button.colors = colors;

        result.buttonLabel = AddText(create, buttonRect, "Label", font, 28f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        Stretch(result.buttonLabel.rectTransform);
        result.buttonLabel.raycastTarget = false;

        result.cursor = Child(create, "Cursor", canvas);
        result.cursor.anchorMin = result.cursor.anchorMax = new Vector2(0.5f, 0.5f);
        result.cursor.sizeDelta = new Vector2(120f, 120f);
        result.cursor.pivot = new Vector2(0.48f, 0.92f);
        var cursorImage = result.cursor.gameObject.AddComponent<Image>();
        cursorImage.sprite = HandSprite();
        cursorImage.preserveAspect = true;
        cursorImage.raycastTarget = false;

        result.group = canvas.GetComponent<CanvasGroup>();
        if (result.group == null)
            result.group = canvas.gameObject.AddComponent<CanvasGroup>();
        result.group.alpha = 1f;
        result.group.interactable = true;
        result.group.blocksRaycasts = true;
        return result;
    }

    public static InfoBuilt BuildInfo(Transform canvas, TMP_FontAsset font, Func<string, Transform, GameObject> create)
    {
        Clear(canvas);
        var canvasRect = canvas as RectTransform;
        if (canvasRect != null)
            canvasRect.sizeDelta = new Vector2(700f, 460f);

        var result = new InfoBuilt();
        var chrome = Child(create, "Chrome", canvas);
        Stretch(chrome);

        var header = Child(create, "Header", chrome);
        AnchorTop(header, 58f);
        AddImage(header.gameObject, Header, false);
        var headerText = AddText(create, header, "Header Label", font, 24f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Ink);
        Stretch(headerText.rectTransform);
        headerText.margin = new Vector4(24f, 0f, 16f, 0f);
        headerText.text = HeaderLabel;

        var body = Child(create, "Body", chrome);
        Stretch(body);
        body.offsetMax = new Vector2(0f, -58f);
        AddImage(body.gameObject, Panel, false);
        AddBrackets(create, body);

        var content = Child(create, "Content", body);
        Stretch(content);
        content.offsetMin = new Vector2(32f, 22f);
        content.offsetMax = new Vector2(-32f, -18f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(8, 8, 16, 8);
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        result.title = AddText(create, content, "Title", font, 30f, FontStyles.Bold, TextAlignmentOptions.Left, Color.white);
        Preferred(result.title, 44f, 0f);
        result.description = AddText(create, content, "Description", font, 20f, FontStyles.Normal, TextAlignmentOptions.Left, Body);
        Preferred(result.description, 80f, 0f);

        var rows = Child(create, "Rows", content);
        var rowsLayout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        rowsLayout.spacing = 6f;
        rowsLayout.childControlWidth = true;
        rowsLayout.childControlHeight = true;
        rowsLayout.childForceExpandWidth = true;
        rowsLayout.childForceExpandHeight = false;
        var rowsElement = rows.gameObject.AddComponent<LayoutElement>();
        rowsElement.preferredHeight = 72f;
        rowsElement.flexibleWidth = 1f;
        result.rowRoot = rows;

        var row = Child(create, "RowTemplate", rows);
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = false;
        var rowElement = row.gameObject.AddComponent<LayoutElement>();
        rowElement.preferredHeight = 32f;
        rowElement.flexibleWidth = 1f;
        var key = AddText(create, row, "Key", font, 20f, FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
        Preferred(key, 32f, 0f);
        key.GetComponent<LayoutElement>().flexibleWidth = 0.8f;
        var value = AddText(create, row, "Value", font, 20f, FontStyles.Normal, TextAlignmentOptions.Left, Color.white);
        Preferred(value, 32f, 0f);
        value.GetComponent<LayoutElement>().flexibleWidth = 1.3f;
        result.rowTemplate = row.gameObject;

        result.group = canvas.GetComponent<CanvasGroup>();
        if (result.group == null)
            result.group = canvas.gameObject.AddComponent<CanvasGroup>();
        return result;
    }

    public static InfoBuilt BuildPopup(Transform canvas, TMP_FontAsset font, Func<string, Transform, GameObject> create)
    {
        Clear(canvas);
        var canvasRect = canvas as RectTransform;
        if (canvasRect != null)
            canvasRect.sizeDelta = new Vector2(460f, 280f);

        var result = new InfoBuilt();
        var card = Child(create, "Chrome", canvas);
        Stretch(card);
        var background = card.gameObject.AddComponent<Image>();
        background.sprite = RoundedSprite();
        background.type = Image.Type.Sliced;
        background.color = Color.white;
        background.raycastTarget = false;

        var content = Child(create, "Content", card);
        Stretch(content);
        content.offsetMin = new Vector2(22f, 16f);
        content.offsetMax = new Vector2(-22f, -16f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        result.title = AddText(create, content, "Title", font, 26f, FontStyles.Bold, TextAlignmentOptions.Left, Ink);
        Preferred(result.title, 36f, 0f);
        result.description = AddText(create, content, "Description", font, 18f, FontStyles.Normal, TextAlignmentOptions.Left, new Color(0.2f, 0.24f, 0.28f, 1f));
        Preferred(result.description, 64f, 0f);

        var rows = Child(create, "Rows", content);
        var rowsLayout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        rowsLayout.spacing = 4f;
        rowsLayout.childControlWidth = true;
        rowsLayout.childControlHeight = true;
        rowsLayout.childForceExpandWidth = true;
        rowsLayout.childForceExpandHeight = false;
        var rowsElement = rows.gameObject.AddComponent<LayoutElement>();
        rowsElement.preferredHeight = 64f;
        rowsElement.flexibleWidth = 1f;
        result.rowRoot = rows;

        var row = Child(create, "RowTemplate", rows);
        var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 12f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = false;
        var rowElement = row.gameObject.AddComponent<LayoutElement>();
        rowElement.preferredHeight = 28f;
        rowElement.flexibleWidth = 1f;
        var key = AddText(create, row, "Key", font, 18f, FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
        Preferred(key, 28f, 0f);
        key.GetComponent<LayoutElement>().flexibleWidth = 0.8f;
        var value = AddText(create, row, "Value", font, 18f, FontStyles.Normal, TextAlignmentOptions.Left, Ink);
        Preferred(value, 28f, 0f);
        value.GetComponent<LayoutElement>().flexibleWidth = 1.3f;
        result.rowTemplate = row.gameObject;

        result.group = canvas.GetComponent<CanvasGroup>();
        if (result.group == null)
            result.group = canvas.gameObject.AddComponent<CanvasGroup>();
        result.group.alpha = 1f;
        result.group.interactable = false;
        result.group.blocksRaycasts = false;
        return result;
    }

    public static Texture2D HandTexture()
    {
        if (handTexture == null)
            HandSprite();
        return handTexture;
    }

    public static Sprite HandSprite()
    {
        if (hand != null) return hand;
        handTexture = HandPixels();
        hand = Sprite.Create(handTexture, new Rect(0f, 0f, handTexture.width, handTexture.height), new Vector2(0.48f, 0.92f), 100f);
        hand.name = "TourHandCursor";
        return hand;
    }

    static void AddBrackets(Func<string, Transform, GameObject> create, RectTransform body)
    {
        Bracket(create, body, "Bracket TL", new Vector2(0f, 1f), new Vector2(18f, -18f), true, true);
        Bracket(create, body, "Bracket TR", new Vector2(1f, 1f), new Vector2(-18f, -18f), false, true);
        Bracket(create, body, "Bracket BL", new Vector2(0f, 0f), new Vector2(18f, 18f), true, false);
        Bracket(create, body, "Bracket BR", new Vector2(1f, 0f), new Vector2(-18f, 18f), false, false);
    }

    static void Bracket(Func<string, Transform, GameObject> create, RectTransform parent, string name, Vector2 anchor, Vector2 corner, bool toRight, bool toDown)
    {
        var root = Child(create, name, parent);
        root.anchorMin = root.anchorMax = anchor;
        root.anchoredPosition = corner;
        root.sizeDelta = Vector2.zero;

        var horizontal = Child(create, "H", root);
        horizontal.anchorMin = horizontal.anchorMax = new Vector2(0.5f, 0.5f);
        horizontal.sizeDelta = new Vector2(28f, 3f);
        horizontal.anchoredPosition = new Vector2(toRight ? 14f : -14f, 0f);
        AddImage(horizontal.gameObject, Cyan, false);

        var vertical = Child(create, "V", root);
        vertical.anchorMin = vertical.anchorMax = new Vector2(0.5f, 0.5f);
        vertical.sizeDelta = new Vector2(3f, 28f);
        vertical.anchoredPosition = new Vector2(0f, toDown ? -14f : 14f);
        AddImage(vertical.gameObject, Cyan, false);
    }

    static RTLTextMeshPro AddText(Func<string, Transform, GameObject> create, Transform parent, string name, TMP_FontAsset font, float size, FontStyles style, TextAlignmentOptions align, Color color)
    {
        var rect = Child(create, name, parent);
        var text = rect.gameObject.AddComponent<RTLTextMeshPro>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = align;
        text.color = color;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    static void Preferred(RTLTextMeshPro text, float height, float flexibleHeight)
    {
        var layout = text.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.flexibleHeight = flexibleHeight;
        layout.flexibleWidth = 1f;
    }

    static Image AddImage(GameObject go, Color color, bool raycast)
    {
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    static RectTransform Child(Func<string, Transform, GameObject> create, string name, Transform parent)
    {
        var go = create(name, parent);
        var rect = go.GetComponent<RectTransform>();
        if (rect == null)
            rect = go.AddComponent<RectTransform>();
        return rect;
    }

    static void Clear(Transform canvas)
    {
        for (int i = canvas.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(canvas.GetChild(i).gameObject);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    static void AnchorTop(RectTransform rect, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, height);
        rect.anchoredPosition = Vector2.zero;
    }

    static Sprite RoundedSprite()
    {
        if (rounded != null) return rounded;
        const int size = 64;
        const int radius = 14;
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
                bool inside = dx == 0f && dy == 0f || dx * dx + dy * dy <= radius * radius;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        rounded = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        rounded.name = "TourRounded";
        return rounded;
    }

    static Sprite GlowSprite()
    {
        if (glow != null) return glow;
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / radius;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.72f) / 0.07f, 2f));
                float fill = Mathf.Clamp01(1f - d) * 0.18f;
                float alpha = Mathf.Clamp01(fill + ring * 0.9f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        glow = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        glow.name = "TourGlow";
        return glow;
    }

    static Texture2D HandPixels()
    {
        // Finger at the top, palm below, thumb to the left. 1 is filled.
        string[] rows =
        {
            "0000000111000000",
            "0000001111100000",
            "0000001111100000",
            "0000001111100000",
            "0000001111100000",
            "0000001111110000",
            "0001111111110000",
            "0011111111110000",
            "0111111111110000",
            "0111111111110000",
            "0111111111100000",
            "0011111111000000",
            "0001111111000000",
            "0000111110000000",
            "0000011100000000",
            "0000001000000000"
        };

        const int scale = 4;
        int width = rows[0].Length * scale;
        int height = rows.Length * scale;
        bool[,] fill = new bool[width, height];
        for (int row = 0; row < rows.Length; row++)
        {
            int yTop = (rows.Length - 1 - row) * scale;
            for (int col = 0; col < rows[row].Length; col++)
            {
                if (rows[row][col] != '1') continue;
                for (int y = 0; y < scale; y++)
                    for (int x = 0; x < scale; x++)
                        fill[col * scale + x, yTop + y] = true;
            }
        }

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var ink = new Color(0.12f, 0.16f, 0.2f, 1f);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (fill[x, y])
                {
                    tex.SetPixel(x, y, Color.white);
                    continue;
                }

                bool edge = false;
                for (int oy = -2; oy <= 2 && !edge; oy++)
                {
                    for (int ox = -2; ox <= 2; ox++)
                    {
                        int sx = x + ox;
                        int sy = y + oy;
                        if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                        if (fill[sx, sy])
                        {
                            edge = true;
                            break;
                        }
                    }
                }
                tex.SetPixel(x, y, edge ? ink : Color.clear);
            }
        }
        tex.Apply();
        HandHotspot = new Vector2(width * 0.48f, height * 0.08f);
        return tex;
    }
}
