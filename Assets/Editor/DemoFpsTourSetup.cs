using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DemoFpsTourSetup
{
    private const string ScenePath = "Assets/DataFiles/Scenes/Demo_Fps.unity";
    private const string PlayerPrefabPath = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerCapsule.prefab";
    private const string CameraPrefabPath = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/MainCamera.prefab";
    private const string FollowPrefabPath = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerFollowCamera.prefab";
    private const string HandsPrefabPath = "Assets/HandyHands/hand_leftandright_prefab.prefab";
    private const string LineMaterialPath = "Assets/DataFiles/Materials/GuideArrow.mat";
    private const string CursorPath = "Assets/DataFiles/UI/cursor.png";
    private const string ClickPath = "Assets/DataFiles/SFX/Clicks/Button Tap.mp3";
    private const string GateClipPath = "Assets/DataFiles/SFX/Slides/Synthesized Whir.mp3";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string FootstepFolder = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx";

    [MenuItem("Tools/Setup Demo FPS Tour")]
    public static void Setup()
    {
        if (!EditorUtility.DisplayDialog(
                "Rebuild the tour?",
                "This deletes TourRoot, with its parts and tooltips, plus the player, cameras, subtitles and guide arrow, and rebuilds them with placeholders.",
                "Rebuild",
                "Cancel"))
            return;

        Scene active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        SetupSceneContents();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Demo FPS tour setup saved to Demo_Fps.");
    }

    public static void SetupBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SetupSceneContents();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        EditorApplication.Exit(0);
    }

    private static void SetupSceneContents()
    {
        MakeCursorReadable();

        DestroyNamed("TourPlayer");
        DestroyNamed("TourMainCamera");
        DestroyNamed("TourFollowCamera");
        DestroyNamed("TourSubtitleCanvas");
        DestroyNamed("TourGuidanceLine");
        DestroyNamed("TourRoot");

        Transform welcome = FindNamed("Welcome");
        Transform gateTransform = FindNamed("Frontier Pitts LoTracker Sliding Gate (1)");
        if (welcome == null)
            Debug.LogError("Demo FPS tour setup could not find Welcome.");
        if (gateTransform == null)
            Debug.LogError("Demo FPS tour setup could not find Frontier Pitts LoTracker Sliding Gate (1).");

        Vector3 spawn = welcome != null
            ? welcome.position - welcome.forward * 4f + Vector3.up * 0.2f
            : new Vector3(37.15f, 6.75f, -56f);

        GameObject player = InstantiatePrefab(PlayerPrefabPath, "TourPlayer");
        player.transform.position = spawn;
        if (welcome != null)
            player.transform.rotation = Quaternion.LookRotation(welcome.position - spawn, Vector3.up);
        else
            player.transform.rotation = Quaternion.identity;

        Transform cameraRoot = player.transform.Find("PlayerCameraRoot");
        Transform capsule = player.transform.Find("Capsule");
        if (capsule != null)
        {
            MeshRenderer capsuleRenderer = capsule.GetComponent<MeshRenderer>();
            if (capsuleRenderer != null)
                capsuleRenderer.enabled = false;

            Collider capsuleCollider = capsule.GetComponent<Collider>();
            if (capsuleCollider != null)
                capsuleCollider.enabled = false;
        }

        GameObject cameraObject = InstantiatePrefab(CameraPrefabPath, "TourMainCamera");
        cameraObject.tag = "MainCamera";

        GameObject hands = InstantiatePrefab(HandsPrefabPath, "TourHands");
        hands.transform.SetParent(cameraObject.transform, false);
        hands.transform.localPosition = new Vector3(0.02f, -0.22f, 0.45f);
        hands.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        hands.transform.localScale = Vector3.one;

        GameObject followObject = InstantiatePrefab(FollowPrefabPath, "TourFollowCamera");
        CinemachineCamera virtualCamera = followObject.GetComponent<CinemachineCamera>();
        if (virtualCamera != null && cameraRoot != null)
            virtualCamera.Follow = cameraRoot;

        PlayerLocomotionLock locomotion = player.AddComponent<PlayerLocomotionLock>();
        FootstepPlayer footsteps = player.AddComponent<FootstepPlayer>();
        AssignFootsteps(footsteps);

        Canvas welcomeCanvas = welcome != null ? welcome.GetComponentInChildren<Canvas>(true) : null;
        if (welcomeCanvas != null)
        {
            welcomeCanvas.worldCamera = cameraObject.GetComponent<Camera>();
            if (welcomeCanvas.GetComponent<GraphicRaycaster>() == null)
                welcomeCanvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        Button enterButton = FindEnterButton(welcome);
        if (enterButton == null && welcomeCanvas != null)
            enterButton = CreateEnterButton(welcomeCanvas.transform);

        GameObject subtitleCanvas = CreateSubtitleCanvas(out RTLTextMeshPro subtitle);
        GameObject guidanceObject = CreateGuidanceLine();
        TourGuideLine guidance = guidanceObject.GetComponent<TourGuideLine>();

        GameObject tourRoot = new GameObject("TourRoot");
        GameObject partOneObject = CreateTarget(tourRoot.transform, "Tour Part 1", spawn + new Vector3(0f, 1f, 8f));
        GameObject partTwoObject = CreateTarget(tourRoot.transform, "Tour Part 2", spawn + new Vector3(6f, 1f, 14f));

        WelcomeGate welcomeGate = tourRoot.AddComponent<WelcomeGate>();
        AudioSource narration = tourRoot.AddComponent<AudioSource>();
        narration.playOnAwake = false;
        narration.spatialBlend = 0f;

        SlidingGate slidingGate = null;
        if (gateTransform != null)
        {
            slidingGate = gateTransform.GetComponent<SlidingGate>();
            if (slidingGate == null)
                slidingGate = gateTransform.gameObject.AddComponent<SlidingGate>();
            AssignClip(slidingGate, "slideClip", GateClipPath);
        }

        TourDirector director = tourRoot.AddComponent<TourDirector>();
        WireWelcome(welcomeGate, welcome != null ? welcome.gameObject : null, enterButton, locomotion);
        WireDirector(director, welcomeGate, slidingGate, locomotion, player.transform, guidance, subtitle, narration, partOneObject.transform, partTwoObject.transform);

        Selection.activeGameObject = tourRoot;
    }

    private static void MakeCursorReadable()
    {
        TextureImporter importer = AssetImporter.GetAtPath(CursorPath) as TextureImporter;
        if (importer == null || importer.isReadable)
            return;

        importer.isReadable = true;
        importer.SaveAndReimport();
    }

    private static GameObject InstantiatePrefab(string path, string objectName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            throw new System.InvalidOperationException("Missing prefab at " + path);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = objectName;
        return instance;
    }

    private static Button FindEnterButton(Transform welcome)
    {
        if (welcome == null)
            return null;

        Button fallback = null;
        foreach (Button button in welcome.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "START" || button.name == "Enter")
                return button;
            if (fallback == null)
                fallback = button;
        }

        return fallback;
    }

    private static Button CreateEnterButton(Transform canvas)
    {
        TMP_FontAsset font = LoadFont();

        GameObject buttonObject = new GameObject("Enter", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 36f);
        rect.sizeDelta = new Vector2(280f, 84f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.42f, 0.24f, 0.95f);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = "Enter";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 36f;
        label.color = Color.white;
        if (font != null)
            label.font = font;

        return buttonObject.GetComponent<Button>();
    }

    private static GameObject CreateSubtitleCanvas(out RTLTextMeshPro subtitle)
    {
        TMP_FontAsset font = LoadFont();
        GameObject canvasObject = new GameObject("TourSubtitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject textObject = new GameObject("Subtitle", typeof(RectTransform));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.12f, 0.06f);
        rect.anchorMax = new Vector2(0.88f, 0.24f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        subtitle = textObject.AddComponent<RTLTextMeshPro>();
        subtitle.text = string.Empty;
        subtitle.fontSize = 36f;
        subtitle.alignment = TextAlignmentOptions.Center;
        subtitle.color = Color.white;
        subtitle.textWrappingMode = TextWrappingModes.Normal;
        if (font != null)
            subtitle.font = font;

        return canvasObject;
    }

    private static GameObject CreateGuidanceLine()
    {
        GameObject lineObject = new GameObject("TourGuidanceLine");
        lineObject.AddComponent<MeshFilter>();
        MeshRenderer line = lineObject.AddComponent<MeshRenderer>();
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LineMaterialPath);
        lineObject.AddComponent<TourGuideLine>();
        return lineObject;
    }

    private static GameObject CreateTarget(Transform parent, string objectName, Vector3 position)
    {
        GameObject target = new GameObject(objectName);
        target.transform.SetParent(parent, false);
        target.transform.position = position;
        return target;
    }

    private static void AssignFootsteps(FootstepPlayer footsteps)
    {
        List<AudioClip> clips = new List<AudioClip>();
        for (int i = 1; i <= 10; i++)
        {
            string path = FootstepFolder + "/Player_Footstep_" + i.ToString("00") + ".wav";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                clips.Add(clip);
        }

        SerializedObject serialized = new SerializedObject(footsteps);
        SerializedProperty property = serialized.FindProperty("footsteps");
        property.arraySize = clips.Count;
        for (int i = 0; i < clips.Count; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireWelcome(WelcomeGate welcomeGate, GameObject welcomeRoot, Button enterButton, PlayerLocomotionLock locomotion)
    {
        SerializedObject serialized = new SerializedObject(welcomeGate);
        serialized.FindProperty("cursorTexture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(CursorPath);
        serialized.FindProperty("enterButton").objectReferenceValue = enterButton;
        serialized.FindProperty("welcomeRoot").objectReferenceValue = welcomeRoot;
        serialized.FindProperty("clickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath);
        serialized.FindProperty("locomotion").objectReferenceValue = locomotion;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireDirector(
        TourDirector director,
        WelcomeGate welcomeGate,
        SlidingGate gate,
        PlayerLocomotionLock locomotion,
        Transform player,
        TourGuideLine guidance,
        RTLTextMeshPro subtitle,
        AudioSource narration,
        Transform partOne,
        Transform partTwo)
    {
        SerializedObject serialized = new SerializedObject(director);
        serialized.FindProperty("welcome").objectReferenceValue = welcomeGate;
        serialized.FindProperty("gate").objectReferenceValue = gate;
        serialized.FindProperty("locomotion").objectReferenceValue = locomotion;
        serialized.FindProperty("player").objectReferenceValue = player;
        serialized.FindProperty("guidance").objectReferenceValue = guidance;
        serialized.FindProperty("subtitleLabel").objectReferenceValue = subtitle;
        serialized.FindProperty("narrationSource").objectReferenceValue = narration;

        SerializedProperty parts = serialized.FindProperty("parts");
        parts.arraySize = 2;
        WritePart(parts.GetArrayElementAtIndex(0), "Part 1", partOne, "This is the first stop on the tour.", "Look around the equipment, then follow the next line.");
        WritePart(parts.GetArrayElementAtIndex(1), "Part 2", partTwo, "This is the second stop.", "The tour pauses here until you replace these placeholder lines.");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WritePart(SerializedProperty part, string partName, Transform target, string firstLine, string secondLine)
    {
        part.FindPropertyRelative("partName").stringValue = partName;
        part.FindPropertyRelative("target").objectReferenceValue = target;
        part.FindPropertyRelative("reachDistance").floatValue = 3f;
        part.FindPropertyRelative("tooltips").arraySize = 0;
        SerializedProperty subtitles = part.FindPropertyRelative("subtitles");
        subtitles.arraySize = 2;
        WriteSubtitle(subtitles.GetArrayElementAtIndex(0), firstLine);
        WriteSubtitle(subtitles.GetArrayElementAtIndex(1), secondLine);
    }

    private static void WriteSubtitle(SerializedProperty subtitle, string text)
    {
        subtitle.FindPropertyRelative("text").stringValue = text;
        subtitle.FindPropertyRelative("narration").objectReferenceValue = null;
        subtitle.FindPropertyRelative("extraDelay").floatValue = 0.5f;
    }

    private static void AssignClip(Component component, string propertyName, string path)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(propertyName).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TMP_FontAsset LoadFont()
    {
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
    }

    private static Transform FindNamed(string objectName)
    {
        foreach (Transform transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (transform.name == objectName && transform.gameObject.scene.IsValid())
                return transform;
        }

        return null;
    }

    private static void DestroyNamed(string objectName)
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
                Object.DestroyImmediate(root);
        }
    }
}
