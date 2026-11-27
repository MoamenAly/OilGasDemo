using UnityEngine;

// Uses Assets/DataFiles/UI/cursor.png as the mouse pointer whenever the cursor is visible.
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
[AddComponentMenu("SimulXR/Hand Cursor")]
public class HandCursor : MonoBehaviour
{
    public const string CursorPath = "Assets/DataFiles/UI/cursor.png";

    [Tooltip("Project cursor. The tip is the hotspot.")]
    public Texture2D cursorImage;

    static Texture2D texture;
    static Vector2 hotspot;
    static HandCursor active;

    void OnEnable()
    {
        active = this;
    }

    public static void Apply()
    {
        if (Cursor.lockState == CursorLockMode.Locked) return;
        if (active == null)
            active = FindObjectOfType<HandCursor>();
        EnsureTexture(active != null ? active.cursorImage : null);
        if (texture == null) return;
        Cursor.visible = true;
        Cursor.SetCursor(texture, hotspot, CursorMode.ForceSoftware);
    }

    void LateUpdate()
    {
        Apply();
    }

    static void EnsureTexture(Texture2D source)
    {
        if (texture != null) return;

#if UNITY_EDITOR
        if (source == null)
            source = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(CursorPath);
#endif
        if (source == null) return;

        const int size = 64;
        var temporary = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, temporary);
        var previous = RenderTexture.active;
        RenderTexture.active = temporary;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.name = "ProjectCursor";
        texture.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
        texture.Apply(false, false);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(temporary);

        // Tip of cursor.png, scaled from the 512 source. Hotspot is from the top-left.
        hotspot = new Vector2(100f / 512f * size, 64f / 512f * size);
    }
}
