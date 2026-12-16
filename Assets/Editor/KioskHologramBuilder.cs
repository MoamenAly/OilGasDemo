using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds a kiosk hologram (station plan + Open Gate button) above the selected kiosk, adds a plan camera
/// above the station and hands the hologram to the first tour part.
/// </summary>
public static class KioskHologramBuilder
{
    private const string Folder = "Assets/DataFiles/UI/Hologram/";
    private const string AppearClipPath = "Assets/DataFiles/SFX/Slides/Crystal Appear Whiz.mp3";
    private const string ButtonClipPath = "Assets/DataFiles/SFX/Slides/SciFi Button.mp3";
    private const string CloseClipPath = "Assets/DataFiles/SFX/Alerts/Deactivate.mp3";

    private static readonly Color Holo = new Color(0.25f, 0.85f, 1f, 1f);

    // Canvas units; the canvas is scaled so 1000 units = 1.2 m.
    private const float CanvasScale = 0.0012f;
    private const float PanelWidth = 1000f;
    private const float PanelHeight = 640f;
    private const float PanelLift = 140f;

    [MenuItem("Tools/Tour/Create Kiosk Hologram")]
    public static void Create()
    {
        Transform kiosk = Selection.activeTransform;
        if (kiosk == null)
        {
            EditorUtility.DisplayDialog("Create Kiosk Hologram", "Select the kiosk in the Hierarchy first.", "OK");
            return;
        }

        PrepareSprites();
        TourDirector director = Object.FindFirstObjectByType<TourDirector>();
        Transform firstTarget = FirstTarget(director);

        Bounds bounds = BoundsOf(kiosk);
        Vector3 top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        // Face the first teleport, where the player stands to read it.
        Vector3 viewer = firstTarget != null ? firstTarget.position : top - kiosk.forward * 3f;
        Vector3 facing = top - viewer;
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.0001f)
            facing = kiosk.forward;
        Quaternion rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);

        GameObject root = new GameObject("Kiosk Hologram");
        Undo.RegisterCreatedObjectUndo(root, "Create Kiosk Hologram");
        root.transform.SetPositionAndRotation(top, rotation);
        KioskHologram hologram = root.AddComponent<KioskHologram>();
        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0.8f;

        // World-space canvas whose bottom sits on top of the kiosk.
        GameObject canvasObject = new GameObject("Hologram Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(root.transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        RectTransform canvasRect = (RectTransform)canvasObject.transform;
        canvasRect.pivot = new Vector2(0.5f, 0f);
        canvasRect.sizeDelta = new Vector2(PanelWidth + 100f, PanelLift + PanelHeight + 60f);
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localScale = Vector3.one * CanvasScale;

        // Light beam from the kiosk up into the panel.
        Image beam = NewImage("Beam", canvasRect, Load("HoloBeam.png"), WithAlpha(Holo, 0.55f));
        beam.raycastTarget = false;
        RectTransform beamRect = beam.rectTransform;
        Anchor(beamRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        beamRect.sizeDelta = new Vector2(PanelWidth * 0.8f, PanelLift + PanelHeight * 0.5f);
        beamRect.anchoredPosition = Vector2.zero;

        // The hologram sheet.
        Image panelImage = NewImage("Panel", canvasRect, Load("HoloPanel.png"), WithAlpha(Holo, 0.85f));
        panelImage.type = Image.Type.Sliced;
        RectTransform panel = panelImage.rectTransform;
        Anchor(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f));
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panel.anchoredPosition = new Vector2(0f, PanelLift + PanelHeight * 0.5f);
        panel.gameObject.AddComponent<CanvasGroup>();
        panel.gameObject.AddComponent<RectMask2D>();

        TMP_Text title = NewText("Title", panel, "Station Plan", 46f);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        title.rectTransform.sizeDelta = new Vector2(PanelWidth - 80f, 80f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -20f);

        // Station plan, with a You Are Here marker.
        GameObject planObject = new GameObject("Plan", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        planObject.transform.SetParent(panel, false);
        RawImage plan = planObject.GetComponent<RawImage>();
        plan.color = new Color(0.75f, 1f, 1f, 0.92f);
        plan.raycastTarget = false;
        RectTransform planRect = plan.rectTransform;
        Anchor(planRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        planRect.sizeDelta = new Vector2(500f, 500f);
        planRect.anchoredPosition = new Vector2(40f, -35f);
        Image planFrame = NewImage("Frame", planRect, Load("HoloPanel.png"), WithAlpha(Holo, 0.9f));
        planFrame.type = Image.Type.Sliced;
        planFrame.fillCenter = false;
        planFrame.raycastTarget = false;
        Stretch(planFrame.rectTransform, -6f);
        Image marker = NewImage("You Are Here", planRect, Load("HoloRing.png"), new Color(1f, 0.6f, 0.15f, 1f));
        marker.raycastTarget = false;
        marker.rectTransform.sizeDelta = new Vector2(34f, 34f);

        // Open Gate button: a ring with the gate icon and a label under it.
        Image ring = NewImage("Open Gate Button", panel, Load("HoloRing.png"), Color.white);
        RectTransform ringRect = ring.rectTransform;
        Anchor(ringRect, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
        ringRect.sizeDelta = new Vector2(240f, 240f);
        ringRect.anchoredPosition = new Vector2(-215f, 0f);
        Button button = ring.gameObject.AddComponent<Button>();
        button.targetGraphic = ring;
        ColorBlock colors = button.colors;
        colors.normalColor = Holo;
        colors.highlightedColor = new Color(0.7f, 1f, 1f, 1f);
        colors.pressedColor = new Color(1f, 0.8f, 0.3f, 1f);
        colors.selectedColor = Holo;
        colors.disabledColor = WithAlpha(Holo, 0.4f);
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        Image icon = NewImage("Gate Icon", ringRect, Load("GateIcon.png"), new Color(0.85f, 1f, 1f, 1f));
        icon.raycastTarget = false;
        icon.rectTransform.sizeDelta = new Vector2(140f, 140f);
        icon.preserveAspect = true;

        TMP_Text label = NewText("Label", ringRect, "Open Gate", 36f);
        label.rectTransform.sizeDelta = new Vector2(320f, 60f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -165f);

        // Sweeping scan line, clipped by the panel.
        Image scan = NewImage("Scanline", panel, Load("HoloScanline.png"), WithAlpha(Holo, 0.35f));
        scan.raycastTarget = false;
        RectTransform scanRect = scan.rectTransform;
        scanRect.anchorMin = new Vector2(0f, 0.5f);
        scanRect.anchorMax = new Vector2(1f, 0.5f);
        scanRect.sizeDelta = new Vector2(0f, 46f);
        scanRect.anchoredPosition = Vector2.zero;

        Camera planCamera = CreatePlanCamera(director, top, rotation);

        SerializedObject so = new SerializedObject(hologram);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("beam").objectReferenceValue = beamRect;
        so.FindProperty("scanline").objectReferenceValue = scanRect;
        so.FindProperty("openGateButton").objectReferenceValue = button;
        so.FindProperty("buttonIcon").objectReferenceValue = icon.transform;
        so.FindProperty("titleLabel").objectReferenceValue = title;
        so.FindProperty("buttonLabel").objectReferenceValue = label;
        so.FindProperty("planImage").objectReferenceValue = plan;
        so.FindProperty("planCamera").objectReferenceValue = planCamera;
        so.FindProperty("youAreHere").objectReferenceValue = marker.rectTransform;
        if (director != null && director.Player != null)
            so.FindProperty("player").objectReferenceValue = director.Player;
        so.FindProperty("appearClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AppearClipPath);
        so.FindProperty("buttonClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ButtonClipPath);
        so.FindProperty("closeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(CloseClipPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        AddMissingLabels(hologram);
        EnsureEventSystem();
        AssignToFirstPart(director, hologram);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Kiosk Hologram created. Check the Plan Camera framing, then save the scene.", root);
    }

    [MenuItem("Tools/Tour/Add Kiosk Hologram Labels")]
    public static void AddLabels()
    {
        KioskHologram hologram = Selection.activeTransform != null
            ? Selection.activeTransform.GetComponentInParent<KioskHologram>()
            : null;
        if (hologram == null)
            hologram = Object.FindFirstObjectByType<KioskHologram>();
        if (hologram == null)
        {
            EditorUtility.DisplayDialog("Add Kiosk Hologram Labels", "There is no Kiosk Hologram in the scene. Use Tools > Tour > Create Kiosk Hologram first.", "OK");
            return;
        }

        int added = AddMissingLabels(hologram);
        Selection.activeGameObject = hologram.gameObject;
        EditorSceneManager.MarkSceneDirty(hologram.gameObject.scene);
        Debug.Log(added > 0 ? "Added " + added + " localized label(s) to the Kiosk Hologram. Save the scene." : "The Kiosk Hologram already has all its labels.", hologram);
    }

    // The instruction under the button and the label on the You Are Here marker; both switch language with the tour.
    private static int AddMissingLabels(KioskHologram hologram)
    {
        SerializedObject so = new SerializedObject(hologram);
        RectTransform panel = so.FindProperty("panel").objectReferenceValue as RectTransform;
        RectTransform marker = so.FindProperty("youAreHere").objectReferenceValue as RectTransform;
        int added = 0;

        SerializedProperty hint = so.FindProperty("hintLabel");
        if (hint.objectReferenceValue == null && panel != null)
        {
            TMP_Text label = NewText("Hint", panel, "Click the icon to open the gate", 28f);
            Anchor(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            label.rectTransform.sizeDelta = new Vector2(400f, 60f);
            label.rectTransform.anchoredPosition = new Vector2(-215f, -250f);
            label.color = new Color(0.85f, 1f, 1f, 0.75f);
            // One line that shrinks to fit: Arabic lines are not wrapped.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 28f;
            Undo.RegisterCreatedObjectUndo(label.gameObject, "Add Kiosk Hologram Labels");
            hint.objectReferenceValue = label;
            added++;
        }

        SerializedProperty here = so.FindProperty("youAreHereLabel");
        if (here.objectReferenceValue == null && marker != null)
        {
            TMP_Text label = NewText("You Are Here Label", marker, "You are here", 24f);
            label.rectTransform.sizeDelta = new Vector2(240f, 40f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            label.color = new Color(1f, 0.75f, 0.35f, 1f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Undo.RegisterCreatedObjectUndo(label.gameObject, "Add Kiosk Hologram Labels");
            here.objectReferenceValue = label;
            added++;
        }

        so.ApplyModifiedProperties();
        return added;
    }

    // An orthographic camera high above the station, turned so "up" on the plan is the way the player faces the kiosk.
    private static Camera CreatePlanCamera(TourDirector director, Vector3 kioskTop, Quaternion facing)
    {
        Bounds area = new Bounds(kioskTop, Vector3.one * 20f);
        if (director != null)
        {
            foreach (TourPart part in director.Parts)
            {
                if (part != null && part.target != null)
                    area.Encapsulate(part.target.position);
            }
        }

        GameObject cameraObject = new GameObject("Kiosk Plan Camera");
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create Kiosk Hologram");
        cameraObject.transform.SetPositionAndRotation(
            new Vector3(area.center.x, kioskTop.y + 150f, area.center.z),
            Quaternion.Euler(90f, facing.eulerAngles.y, 0f));

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(area.extents.x, area.extents.z) + 15f;
        camera.nearClipPlane = 1f;
        camera.farClipPlane = 400f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.08f, 0.12f, 1f);
        camera.enabled = false;
        return camera;
    }

    private static void AssignToFirstPart(TourDirector director, KioskHologram hologram)
    {
        if (director == null)
        {
            Debug.LogWarning("No Tour Director found: assign the Kiosk Hologram to a part's Gate Panel by hand.");
            return;
        }

        SerializedObject so = new SerializedObject(director);
        SerializedProperty parts = so.FindProperty("parts");
        if (parts.arraySize == 0)
        {
            Debug.LogWarning("The Tour Director has no parts: assign the Kiosk Hologram to a part's Gate Panel by hand.", director);
            return;
        }

        parts.GetArrayElementAtIndex(0).FindPropertyRelative("gatePanel").objectReferenceValue = hologram;
        so.ApplyModifiedProperties();
    }

    private static Transform FirstTarget(TourDirector director)
    {
        if (director == null)
            return null;

        foreach (TourPart part in director.Parts)
        {
            if (part != null && part.target != null)
                return part.target;
        }

        return null;
    }

    private static Bounds BoundsOf(Transform target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(target.position + Vector3.up * 1.5f, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        // Same input module the rest of the scene would use.
        System.Type module = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        eventSystem.AddComponent(module ?? typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create Kiosk Hologram");
    }

    private static void PrepareSprites()
    {
        foreach (string name in new[] { "GateIcon.png", "HoloRing.png", "HoloBeam.png", "HoloScanline.png", "HoloPanel.png" })
        {
            string path = Folder + name;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                continue;

            bool panel = name == "HoloPanel.png";
            Vector4 border = panel ? new Vector4(28f, 28f, 28f, 28f) : Vector4.zero;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == border && !importer.mipmapEnabled)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
    }

    private static Sprite Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name);
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, string text, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = new Color(0.85f, 1f, 1f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        return label;
    }

    private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = -Vector2.one * inset;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
