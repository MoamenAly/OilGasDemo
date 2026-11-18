using System;
using System.Collections.Generic;
using Cinemachine;
using RTLTMPro;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DemoFpsTourBuilder
{
    const string MenuPath = "Tools/SimulXR/Build Demo_Fps Tour";
    const string HandsMaterialPath = "Assets/DataFiles/Materials/Hands_URP.mat";
    const string ArrowMaterialPath = "Assets/DataFiles/Materials/TourArrow.mat";
    const string DashTexturePath = "Assets/DataFiles/Materials/TourArrowDash.asset";
    const string ArrowMeshPath = "Assets/DataFiles/Materials/ArrowHead.asset";

    const string PlayerPrefab = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerCapsule.prefab";
    const string CameraPrefab = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/MainCamera.prefab";
    const string FollowPrefab = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerFollowCamera.prefab";
    const string HandsPrefab = "Assets/HandyHands/hand_leftandright_prefab.prefab";

    const string MoveClipPath = "Assets/DataFiles/SFX/Slides/Synthesized Whir.mp3";
    const string StopClipPath = "Assets/DataFiles/SFX/Clicks/Clack.mp3";
    const string ShowClipPath = "Assets/DataFiles/SFX/Alerts/Positive Pop Reveal.mp3";
    const string ClickClipPath = "Assets/DataFiles/SFX/Clicks/Button Tap.mp3";
    const string ArriveClipPath = "Assets/DataFiles/SFX/Alerts/Confirmation Tone.mp3";

    static readonly Color Cyan = new Color(0.1f, 0.88f, 0.98f, 1f);

    [MenuItem(MenuPath)]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Demo_Fps")
        {
            EditorUtility.DisplayDialog("SimulXR", "Open the Demo_Fps scene, then run this again.", "OK");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("SimulXR", "Exit Play mode first.", "OK");
            return;
        }

        if (GameObject.Find("Tour") != null)
        {
            EditorUtility.DisplayDialog("SimulXR", "A Tour object is already in this scene. Delete it first if you want to rebuild. Nothing was changed.", "OK");
            return;
        }

        var gate = GameObject.Find("Frontier Pitts LoTracker Sliding Gate (1)");
        var spawn = GameObject.Find("InitialPosition");
        if (gate == null || spawn == null)
        {
            EditorUtility.DisplayDialog("SimulXR", "Demo_Fps is missing the south gate or Positions/InitialPosition. Nothing was changed.", "OK");
            return;
        }

        if (gate.GetComponent<GateOpener>() != null)
        {
            EditorUtility.DisplayDialog("SimulXR", "The south gate already has a Gate Opener. Remove that component and its BlockingCollider child, then run this again.", "OK");
            return;
        }

        var font = LoadFont();
        if (font == null)
        {
            EditorUtility.DisplayDialog("SimulXR", "No TextMeshPro font was found. Nothing was changed.", "OK");
            return;
        }

        foreach (var path in new[] { PlayerPrefab, CameraPrefab, FollowPrefab, HandsPrefab })
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
            EditorUtility.DisplayDialog("SimulXR", "Missing prefab:\n" + path, "OK");
            return;
        }

        if (Shader.Find("Universal Render Pipeline/Lit") == null || Shader.Find("Universal Render Pipeline/Unlit") == null)
        {
            EditorUtility.DisplayDialog("SimulXR", "The URP shaders are not loaded yet. Give Unity a moment, then run this again.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("SimulXR", "Add the first-person player, the gate opener, the welcome panel and three sample stops to Demo_Fps?", "Build", "Cancel"))
            return;

        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Demo_Fps Tour");
        try
        {
            var notes = new List<string>();
            Material handsMaterial = CreateHandsMaterial();
            Material arrowMaterial = CreateArrowMaterial();
            Mesh arrowMesh = CreateArrowMesh();

            var tour = CreateObject("Tour", null);
            var uiSource = AddSource(tour, false);

            var player = SpawnPrefab(PlayerPrefab, tour.transform);
            player.name = "Player";
            var controller = player.GetComponent<FirstPersonController>();
            var body = player.GetComponent<CharacterController>();
            Transform cameraRoot = controller.CinemachineCameraTarget.transform;

            string groundNote = PlacePlayer(player, body, spawn.transform, gate.transform);
            if (!string.IsNullOrEmpty(groundNote))
                notes.Add(groundNote);

            HideBodyCapsule(player);
            SetupWalkSounds(player);

            var mainCamera = SpawnPrefab(CameraPrefab, tour.transform);
            var follow = SpawnPrefab(FollowPrefab, tour.transform);
            WireCamera(mainCamera, follow, cameraRoot, player.transform);

            var hands = SpawnPrefab(HandsPrefab, mainCamera.transform);
            hands.transform.localPosition = new Vector3(0f, -0.28f, 0.42f);
            hands.transform.localRotation = Quaternion.identity;
            hands.transform.localScale = Vector3.one;
            SaveInstance(hands.transform);
            ApplyHands(hands, handsMaterial);

            var gateOpener = SetupGate(gate, notes);
            var welcome = CreateWelcome(tour.transform, mainCamera.GetComponent<Camera>(), uiSource, font, player.transform, cameraRoot, notes);
            var pointsRoot = CreateObject("Points", tour.transform).transform;
            var samples = CreateSamplePoints(pointsRoot, player.transform, gate.transform);

            var arrow = CreateArrow(tour.transform, arrowMaterial, arrowMesh, samples);
            var popup = CreateDataPopup(tour.transform, mainCamera.GetComponent<Camera>(), font, samples[0]);
            popup.transform.position = samples[0].PanelPosition;
            Vector3 eyes = player.transform.position + Vector3.up * cameraRoot.localPosition.y;
            popup.transform.rotation = TourPanelChrome.Facing(popup.transform.position, eyes);
            Undo.AddComponent<ArrivalLook>(player);

            var manager = tour.AddComponent<TourManager>();
            manager.player = player.transform;
            manager.pointsRoot = pointsRoot;
            manager.arrow = arrow;
            manager.popup = popup;
            manager.uiSource = uiSource;
            manager.arriveClip = LoadClip(ArriveClipPath, notes);

            UnityEventTools.AddPersistentListener(welcome.onStart, gateOpener.Open);
            UnityEventTools.AddPersistentListener(gateOpener.onOpened, manager.Begin);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Selection.activeGameObject = tour;
            EditorGUIUtility.PingObject(tour);

            string message =
                "Tour added. The scene was saved.\n\n" +
                "Press Play, then START or Enter. The gate opens. Walk into a stop and the camera turns to a data popup.\n\n" +
                "Change any of it from the scene:\n" +
                "- Player, and the hands under Main Camera\n" +
                "- Gate Opener on the south gate. The cyan gizmo is where the gate slides to\n" +
                "- Welcome text on Tour/Welcome\n" +
                "- Drag the children of Tour/Points to reorder the stops\n" +
                "- Tour Point text on each stop\n" +
                "- Guide Arrow colour and width\n\n" +
                "The info panel is visible now so you can restyle it. It stays hidden during play until a stop is reached.";
            if (notes.Count > 0)
                message += "\n\n" + string.Join("\n", notes);

            Debug.Log("SimulXR tour built in Demo_Fps.\n" + message);
            EditorUtility.DisplayDialog("SimulXR", message, "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("SimulXR", "The builder stopped with an error. Use Ctrl+Z to remove the partial result, then check the Console.\n\n" + exception.Message, "OK");
        }
        finally
        {
            Undo.CollapseUndoOperations(group);
        }
    }

    static string PlacePlayer(GameObject player, CharacterController body, Transform spawn, Transform gate)
    {
        float bottom = body.center.y - body.height * 0.5f;
        Vector3 position = spawn.position;
        position.y = spawn.position.y - bottom;
        string note = null;

        Vector3 origin = spawn.position + Vector3.up * 3f;
        if (Physics.Raycast(origin, Vector3.down, out var hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            position.y = hit.point.y - bottom;
            if (hit.collider.gameObject.layer != 0)
                note = "The floor under the player is not on the Default layer. Ground Layers on the Player only includes Default, so add that layer or the player will fall.";
        }
        else
        {
            note = "No collider was found under Positions/InitialPosition. The player was still placed there.";
        }

        Vector3 look = gate.position - position;
        look.y = 0f;
        Quaternion rotation = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : player.transform.rotation;
        player.transform.SetPositionAndRotation(position, rotation);
        SaveInstance(player.transform);
        return note;
    }

    static void HideBodyCapsule(GameObject player)
    {
        var capsule = player.transform.Find("Capsule");
        if (capsule == null) return;
        var renderer = capsule.GetComponent<MeshRenderer>();
        if (renderer == null) return;
        renderer.enabled = false;
        SaveInstance(renderer);
    }

    static void SetupWalkSounds(GameObject player)
    {
        var sounds = Undo.AddComponent<WalkSounds>(player);
        var clips = new List<AudioClip>();
        for (int i = 1; i <= 10; i++)
        {
            string path = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Footstep_" + i.ToString("00") + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                clips.Add(clip);
        }
        sounds.clips = clips.ToArray();
        sounds.stride = 1.65f;
        sounds.volume = 0.45f;
    }

    static void WireCamera(GameObject mainCamera, GameObject follow, Transform cameraRoot, Transform player)
    {
        Vector3 eye = player.position + Vector3.up * cameraRoot.localPosition.y;
        mainCamera.transform.SetPositionAndRotation(eye, player.rotation);
        SaveInstance(mainCamera.transform);

        var camera = mainCamera.GetComponent<Camera>();
        camera.nearClipPlane = 0.05f;
        SaveInstance(camera);

        if (mainCamera.GetComponent<AudioListener>() == null)
            Undo.AddComponent<AudioListener>(mainCamera);

        var vcam = follow.GetComponentInChildren<CinemachineVirtualCamera>(true);
        vcam.Follow = cameraRoot;
        var lens = vcam.m_Lens;
        lens.NearClipPlane = 0.05f;
        vcam.m_Lens = lens;
        SaveInstance(vcam);

        var noise = follow.GetComponentInChildren<CinemachineBasicMultiChannelPerlin>(true);
        if (noise != null)
        {
            noise.m_AmplitudeGain = 0f;
            SaveInstance(noise);
        }
    }

    static void ApplyHands(GameObject hands, Material material)
    {
        foreach (var renderer in hands.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
            SaveInstance(renderer);
        }

        foreach (var joint in hands.GetComponentsInChildren<VisualizeJoint>(true))
        {
            joint.enabled = false;
            SaveInstance(joint);
        }
    }

    static GateOpener SetupGate(GameObject gate, List<string> notes)
    {
        foreach (var transform in gate.GetComponentsInChildren<Transform>(true))
        {
            if (GameObjectUtility.GetStaticEditorFlags(transform.gameObject) == 0) continue;
            Undo.RecordObject(transform.gameObject, "Build Demo_Fps Tour");
            GameObjectUtility.SetStaticEditorFlags(transform.gameObject, 0);
            SaveInstance(transform.gameObject);
        }

        var opener = Undo.AddComponent<GateOpener>(gate);
        opener.duration = 3f;
        opener.ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        opener.moveClip = LoadClip(MoveClipPath, notes);
        opener.stopClip = LoadClip(StopClipPath, notes);
        opener.volume = 0.8f;

        var source = AddSource(gate, true);
        source.loop = true;
        opener.moveSource = source;

        Bounds bounds = CombinedBounds(gate);
        bool usable = bounds.size.sqrMagnitude > 0.04f && bounds.size.magnitude < 40f;
        if (usable)
        {
            Vector3 worldSlide = bounds.size.x >= bounds.size.z ? Vector3.right : Vector3.forward;
            float distance = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.9f, 2f, 8f);
            worldSlide *= distance;
            opener.slideOffset = gate.transform.parent != null
                ? gate.transform.parent.InverseTransformVector(worldSlide)
                : worldSlide;
        }
        else
        {
            opener.slideOffset = new Vector3(4f, 0f, 0f);
            notes.Add("The gate size could not be measured, so the slide distance is 4 m. Drag the cyan gizmo value on Gate Opener if it opens the wrong way.");
        }

        var blocker = CreateObject("BlockingCollider", gate.transform);
        if (usable)
        {
            blocker.transform.position = bounds.center;
            blocker.transform.rotation = gate.transform.rotation;
            var box = blocker.AddComponent<BoxCollider>();
            Vector3 scale = gate.transform.lossyScale;
            box.center = Vector3.zero;
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                Mathf.Max(1.2f, bounds.size.y / Mathf.Max(0.001f, Mathf.Abs(scale.y))),
                bounds.size.z / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
            opener.blockingCollider = box;
        }
        else
        {
            blocker.transform.localPosition = Vector3.zero;
            blocker.transform.localRotation = Quaternion.identity;
            var box = blocker.AddComponent<BoxCollider>();
            box.size = new Vector3(4f, 1.4f, 0.6f);
            opener.blockingCollider = box;
        }

        SaveInstance(opener);
        return opener;
    }

    static WelcomePanel CreateWelcome(Transform tour, Camera camera, AudioSource uiSource, TMP_FontAsset font, Transform player, Transform cameraRoot, List<string> notes)
    {
        var root = CreateObject("Welcome", tour);
        var panel = root.AddComponent<WelcomePanel>();
        var canvas = CreateCanvas(root.transform, "Canvas", new Vector2(700f, 520f), 0.0026f, camera);
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var built = TourPanelChrome.BuildWelcome(canvas.transform, font, (name, parent) => CreateObject(name, parent));
        panel.titleText = built.title;
        panel.messageText = built.message;
        panel.buttonText = built.buttonLabel;
        panel.startButton = built.button;
        panel.cursor = built.cursor;
        panel.panelRoot = canvas.gameObject;
        panel.uiSource = uiSource;
        panel.showClip = LoadClip(ShowClipPath, notes);
        panel.clickClip = LoadClip(ClickClipPath, notes);

        UnityEventTools.AddPersistentListener(built.button.onClick, panel.StartTour);

        Vector3 eye = player.position + Vector3.up * cameraRoot.localPosition.y;
        root.transform.position = eye + player.forward * 2.3f;
        root.transform.rotation = TourPanelChrome.Facing(root.transform.position, eye);
        panel.ApplyText();
        return panel;
    }

    static TourPoint[] CreateSamplePoints(Transform root, Transform player, Transform gate)
    {
        Vector3 forward = player.forward;
        Vector3 right = player.right;
        float ground = gate.position.y;

        var first = CreatePoint(root, "Gate", "The Gate",
            "This is a sample stop. Move this object onto the equipment you want, then edit the title, description and rows.",
            "Location", "Plant entrance", "Next", "Follow the cyan arrow",
            OnGround(gate.position + forward * 8f, ground));

        var secondPosition = OnGround(gate.position + forward * 16f + right * 4f, ground);
        var second = CreatePoint(root, "Equipment A", "Equipment A",
            "Drag this point onto a tank or a pump. Drag the objects under Tour/Points to change the order.",
            "Equipment", "Replace me", "Purpose", "What this stage does",
            secondPosition);

        var bend = CreateObject("Waypoint", second.transform);
        bend.transform.position = OnGround(Vector3.Lerp(first.transform.position, secondPosition, 0.5f) + right * 3f, ground);
        second.waypoints = new[] { bend.transform };

        var third = CreatePoint(root, "Equipment B", "Equipment B",
            "The arrow hides after the last stop. Duplicate a point to add another one.",
            "Observe", "What the operator checks", "Status", "Normal",
            OnGround(gate.position + forward * 26f, ground));

        return new[] { first, second, third };
    }

    static TourPoint CreatePoint(Transform root, string objectName, string title, string description, string key, string value, string key2, string value2, Vector3 position)
    {
        var go = CreateObject(objectName, root);
        go.transform.position = position;
        var point = go.AddComponent<TourPoint>();
        point.title = title;
        point.description = description;
        point.reachRadius = 3f;
        point.rows = new[]
        {
            new TourPointRow { key = key, value = value },
            new TourPointRow { key = key2, value = value2 }
        };

        var anchor = CreateObject("Panel Anchor", go.transform);
        anchor.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        point.panelAnchor = anchor.transform;
        return point;
    }

    static GuideArrow CreateArrow(Transform tour, Material material, Mesh mesh, TourPoint[] points)
    {
        var root = CreateObject("GuideArrow", tour);
        var arrow = root.AddComponent<GuideArrow>();
        arrow.arrowMaterial = material;
        arrow.color = Cyan;
        arrow.width = 0.045f;
        arrow.flowSpeed = 1.4f;
        arrow.groundOffset = 0.08f;
        arrow.ringRadius = 0.85f;

        var pathObject = CreateObject("Path", root.transform);
        arrow.path = AddLine(pathObject, material, 0.045f, true);
        arrow.path.positionCount = 2;
        arrow.path.SetPosition(0, points[0].transform.position + Vector3.up * 0.08f);
        arrow.path.SetPosition(1, points[1].transform.position + Vector3.up * 0.08f);

        var head = CreateMeshObject("ArrowHead", root.transform, mesh, material, 1f);
        head.transform.position = points[1].transform.position + Vector3.up * 0.08f;
        arrow.arrowHead = head.transform;

        var ringObject = CreateObject("Ring", root.transform);
        ringObject.transform.position = points[0].transform.position + Vector3.up * 0.08f;
        arrow.ring = AddLine(ringObject, material, 0.08f, false);
        arrow.ring.loop = true;

        var marker = CreateMeshObject("Marker", root.transform, mesh, material, 0.7f);
        marker.transform.position = points[0].transform.position + Vector3.up * 1.35f;
        arrow.marker = marker.transform;
        arrow.path.gameObject.SetActive(false);
        arrow.arrowHead.gameObject.SetActive(false);

        arrow.ApplyStyle();
        return arrow;
    }

    static DataPopup CreateDataPopup(Transform tour, Camera camera, TMP_FontAsset font, TourPoint preview)
    {
        var root = CreateObject("DataPopup", tour);
        var panel = root.AddComponent<DataPopup>();

        var canvas = CreateCanvas(root.transform, "Canvas", new Vector2(460f, 280f), 0.0022f, camera);
        var built = TourPanelChrome.BuildPopup(canvas.transform, font, (name, parent) => CreateObject(name, parent));
        panel.titleText = built.title;
        panel.descriptionText = built.description;
        panel.rowRoot = built.rowRoot;
        panel.rowTemplate = built.rowTemplate;
        panel.canvasGroup = built.group;
        built.group.alpha = 1f;
        built.group.interactable = false;
        built.group.blocksRaycasts = false;

        if (preview != null)
        {
            built.title.text = preview.title;
            built.description.text = preview.description;
            var labels = built.rowTemplate.GetComponentsInChildren<RTLTextMeshPro>(true);
            var first = preview.rows != null && preview.rows.Length > 0 ? preview.rows[0] : new TourPointRow { key = "Key", value = "Value" };
            if (labels.Length > 0) labels[0].text = first.key;
            if (labels.Length > 1) labels[1].text = first.value;
        }
        return panel;
    }

    static Canvas CreateCanvas(Transform parent, string name, Vector2 size, float scale, Camera camera)
    {
        var go = CreateObject(name, parent);
        var rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * scale;
        rect.localPosition = Vector3.zero;
        rect.localRotation = Quaternion.identity;

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        scaler.referencePixelsPerUnit = 100f;
        return canvas;
    }

    static LineRenderer AddLine(GameObject go, Material material, float width, bool world)
    {
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = world;
        line.widthMultiplier = width;
        line.textureMode = LineTextureMode.Tile;
        line.numCornerVertices = 4;
        line.numCapVertices = 2;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startColor = Color.white;
        line.endColor = Color.white;
        return line;
    }

    static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material, float scale)
    {
        var go = CreateObject(name, parent);
        go.transform.localScale = Vector3.one * scale;
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static Material CreateHandsMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(HandsMaterialPath);
        if (existing != null) return existing;

        EnsureFolder("Assets/DataFiles", "Materials");
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Hands_URP" };
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HandyHands/models/Materials/hands.tga");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HandyHands/models/Materials/hands_normal.tga");
        if (albedo != null)
        {
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
        }
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        material.SetFloat("_Smoothness", 0.35f);
        material.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(material, HandsMaterialPath);
        return material;
    }

    static Material CreateArrowMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(ArrowMaterialPath);
        if (existing != null) return existing;

        EnsureFolder("Assets/DataFiles", "Materials");
        var dash = AssetDatabase.LoadAssetAtPath<Texture2D>(DashTexturePath);
        if (dash == null)
        {
            dash = new Texture2D(64, 4, TextureFormat.RGBA32, false)
            {
                name = "TourArrowDash",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.None
            };
            var bright = Color.white;
            var dark = new Color(0.18f, 0.18f, 0.18f, 1f);
            for (int x = 0; x < 64; x++)
            {
                Color pixel = (x % 32) < 16 ? bright : dark;
                for (int y = 0; y < 4; y++)
                    dash.SetPixel(x, y, pixel);
            }
            dash.Apply();
            AssetDatabase.CreateAsset(dash, DashTexturePath);
        }

        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "TourArrow" };
        material.SetTexture("_BaseMap", dash);
        material.SetColor("_BaseColor", Cyan);
        material.SetFloat("_Surface", 0f);
        material.SetFloat("_ZWrite", 1f);
        AssetDatabase.CreateAsset(material, ArrowMaterialPath);
        return material;
    }

    static Mesh CreateArrowMesh()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(ArrowMeshPath);
        if (existing != null) return existing;

        EnsureFolder("Assets/DataFiles", "Materials");
        var mesh = new Mesh { name = "ArrowHead" };
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.02f, 0.48f),
            new Vector3(0.2f, 0.02f, 0f),
            new Vector3(-0.2f, 0.02f, 0f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 1 };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up };
        mesh.uv = new[] { new Vector2(0.1f, 0.5f), new Vector2(0.1f, 0.5f), new Vector2(0.1f, 0.5f) };
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, ArrowMeshPath);
        return mesh;
    }

    static TMP_FontAsset LoadFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RTLTMPro/Fonts/segoeui SDF Arabic.asset");
        if (font != null) return font;
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    static AudioClip LoadClip(string path, List<string> notes)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null && notes != null)
            notes.Add("Missing sound, left empty: " + path);
        return clip;
    }

    static Vector3 OnGround(Vector3 world, float fallbackY)
    {
        var hits = Physics.RaycastAll(new Vector3(world.x, fallbackY + 40f, world.z), Vector3.down, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        bool found = false;
        float best = float.MaxValue;
        Vector3 point = new Vector3(world.x, fallbackY, world.z);
        foreach (var hit in hits)
        {
            float score = Mathf.Abs(hit.point.y - fallbackY);
            if (score >= best) continue;
            best = score;
            point = hit.point;
            found = true;
        }
        return found ? point : new Vector3(world.x, fallbackY, world.z);
    }

    static Bounds CombinedBounds(GameObject root)
    {
        Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
        bool any = false;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer) continue;
            if (!any)
            {
                bounds = renderer.bounds;
                any = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }
        return bounds;
    }

    static GameObject CreateObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Build Demo_Fps Tour");
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject SpawnPrefab(string path, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Build Demo_Fps Tour");
        instance.transform.SetParent(parent, false);
        return instance;
    }

    static AudioSource AddSource(GameObject go, bool spatial)
    {
        var source = Undo.AddComponent<AudioSource>(go);
        source.playOnAwake = false;
        source.spatialBlend = spatial ? 1f : 0f;
        source.dopplerLevel = 0f;
        source.minDistance = 1.5f;
        source.maxDistance = 30f;
        source.rolloffMode = AudioRolloffMode.Linear;
        return source;
    }

    static void SaveInstance(UnityEngine.Object target)
    {
        if (target != null && PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
