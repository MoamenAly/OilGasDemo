using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A dot in the centre of the screen that aims at world-space UI buttons. The aimed button is highlighted
/// the same way the mouse pointer would highlight it, and the dot grows and changes colour over it.
/// </summary>
public sealed class TourCrosshair
{
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private readonly GameObject root;
    private readonly RectTransform dot;
    private readonly Image image;
    private readonly float size;
    private readonly Color normalColor;
    private readonly Color hoverColor;
    private PointerEventData pointer;
    private static Sprite circle;

    public Button Aimed { get; private set; }

    public TourCrosshair(string name, float size, Color normalColor, Color hoverColor)
    {
        this.size = size;
        this.normalColor = normalColor;
        this.hoverColor = hoverColor;

        root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        // Same size on any screen: the size is in pixels of a 1920 x 1080 screen.
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject dotObject = new GameObject("Dot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dotObject.transform.SetParent(root.transform, false);
        dot = dotObject.GetComponent<RectTransform>();
        dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
        dot.sizeDelta = Vector2.one * size;
        image = dotObject.GetComponent<Image>();
        image.sprite = CircleSprite();
        image.color = normalColor;
        image.raycastTarget = false;
    }

    public void SetVisible(bool visible)
    {
        if (!visible)
            Aim(null);
        if (root != null)
            root.SetActive(visible);
    }

    public void Destroy()
    {
        if (root != null)
            Object.Destroy(root);
    }

    /// <summary>Finds the button under the centre of the screen that belongs to <paramref name="within"/> and highlights it.</summary>
    public Button UpdateAim(Transform within)
    {
        Button found = null;
        if (EventSystem.current != null && within != null && within.gameObject.activeInHierarchy)
        {
            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            hits.Clear();
            EventSystem.current.RaycastAll(pointer, hits);
            foreach (RaycastResult hit in hits)
            {
                Button button = hit.gameObject.GetComponentInParent<Button>();
                if (button != null && button.transform.IsChildOf(within))
                {
                    found = button;
                    break;
                }
            }
        }

        Aim(found);
        return Aimed;
    }

    /// <summary>Highlights the aimed button the same way the mouse pointer would.</summary>
    public void Aim(Button button)
    {
        if (button == Aimed)
            return;

        if (pointer == null && EventSystem.current != null)
            pointer = new PointerEventData(EventSystem.current);
        if (Aimed != null && pointer != null)
            ExecuteEvents.Execute(Aimed.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        Aimed = button;
        if (Aimed != null && pointer != null)
            ExecuteEvents.Execute(Aimed.gameObject, pointer, ExecuteEvents.pointerEnterHandler);

        if (image != null)
        {
            image.color = Aimed != null ? hoverColor : normalColor;
            dot.sizeDelta = Vector2.one * (Aimed != null ? size * 1.6f : size);
        }
    }

    public static Sprite CircleSprite()
    {
        if (circle != null)
            return circle;

        const int pixelsWide = 64;
        Texture2D texture = new Texture2D(pixelsWide, pixelsWide, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[pixelsWide * pixelsWide];
        float radius = pixelsWide * 0.5f;
        for (int y = 0; y < pixelsWide; y++)
        {
            for (int x = 0; x < pixelsWide; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                // White dot with a soft dark ring so it reads on bright and dark backgrounds.
                float dotAlpha = Mathf.Clamp01(radius * 0.62f - distance);
                float ringAlpha = Mathf.Clamp01(radius - distance) * 0.45f;
                float alpha = Mathf.Max(dotAlpha, ringAlpha);
                pixels[y * pixelsWide + x] = Color.Lerp(new Color(0f, 0f, 0f, alpha), new Color(1f, 1f, 1f, alpha), dotAlpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        circle = Sprite.Create(texture, new Rect(0, 0, pixelsWide, pixelsWide), new Vector2(0.5f, 0.5f));
        return circle;
    }
}
