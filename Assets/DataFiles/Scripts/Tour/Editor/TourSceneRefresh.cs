using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Writes the framed welcome panel and the data popup into the open Demo_Fps scene.
[InitializeOnLoad]
static class TourSceneRefresh
{
    const int Version = 4;
    const string UndoName = "Update Demo_Fps tour hierarchy";

    static int tries;
    static bool force;

    [MenuItem("Tools/SimulXR/Update Tour Hierarchy")]
    public static void MenuUpdate()
    {
        force = true;
        bool ok = Apply();
        force = false;
        EditorUtility.DisplayDialog("SimulXR",
            ok ? "Tour objects in the Hierarchy were updated. Edit GuideArrow, and move Waypoint children on each stop." : "Open Demo_Fps first.",
            "OK");
    }

    static TourSceneRefresh()
    {
        tries = 0;
        EditorApplication.update += Tick;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.name != "Demo_Fps") return;
        tries = 0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        tries++;
        if (Apply() || tries > 40)
            EditorApplication.update -= Tick;
    }

    static bool Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.name))
            return false;
        if (scene.name != "Demo_Fps")
            return true;

        var welcome = Object.FindObjectOfType<WelcomePanel>();
        if (welcome == null) return false;

        var stamp = welcome.GetComponent<TourSceneStamp>();
        if (!force && stamp != null && stamp.version >= Version)
            return true;

        if (stamp == null || stamp.version < 1)
            BuildWelcome(welcome);

        foreach (var point in Object.FindObjectsOfType<TourPoint>())
        {
            EnsureParts(point);
            SeedCallouts(point);
            Undo.RecordObject(point, UndoName);
            point.WirePathFromChildren();
            EditorUtility.SetDirty(point);
        }

        var manager = Object.FindObjectOfType<TourManager>();
        if (manager != null)
        {
            var hand = manager.GetComponent<HandCursor>();
            if (hand == null)
                hand = Undo.AddComponent<HandCursor>(manager.gameObject);
            hand.cursorImage = AssetDatabase.LoadAssetAtPath<Texture2D>(HandCursor.CursorPath);
            EditorUtility.SetDirty(hand);
        }

        var popupCard = Object.FindObjectOfType<DataPopup>();
        if (popupCard != null)
        {
            var card = popupCard.GetComponentInChildren<Canvas>(true);
            if (card != null)
                card.gameObject.SetActive(false);
        }

        if (stamp == null)
            stamp = Undo.AddComponent<TourSceneStamp>(welcome.gameObject);
        stamp.version = Version;
        EditorUtility.SetDirty(welcome);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("SimulXR updated Demo_Fps tour objects in the Hierarchy.");
        return true;
    }

    static void UpdateArrow()
    {
        var arrow = Object.FindObjectOfType<GuideArrow>();
        if (arrow == null) return;

        Undo.RecordObject(arrow, UndoName);
        arrow.width = 0.13f;
        arrow.groundOffset = 0.1f;
        arrow.flowSpeed = 1.6f;
        arrow.curveRadius = 0.8f;
        arrow.color = new Color(0.1f, 0.88f, 0.98f, 0.95f);
        arrow.ApplyStyle();
        EditorUtility.SetDirty(arrow);

        if (arrow.path != null)
        {
            Undo.RecordObject(arrow.path.gameObject, UndoName);
            arrow.path.gameObject.SetActive(true);
            arrow.path.gameObject.name = "Path";
            arrow.path.enabled = false;
        }
        if (arrow.arrowHead != null)
        {
            Undo.RecordObject(arrow.arrowHead.gameObject, UndoName);
            arrow.arrowHead.gameObject.name = "ArrowHead";
            arrow.arrowHead.gameObject.SetActive(true);
        }
    }

    static void BuildWelcome(WelcomePanel welcome)
    {
        var font = welcome.titleText != null ? welcome.titleText.font : null;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RTLTMPro/Fonts/segoeui SDF Arabic.asset");
        if (font == null) return;

        var canvas = welcome.panelRoot != null
            ? welcome.panelRoot.GetComponent<Canvas>()
            : welcome.GetComponentInChildren<Canvas>(true);
        if (canvas == null) return;

        Undo.SetCurrentGroupName(UndoName);
        Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, UndoName);
        Undo.RecordObject(welcome, UndoName);

        var built = TourPanelChrome.BuildWelcome(canvas.transform, font, NewChild);
        welcome.titleText = built.title;
        welcome.messageText = built.message;
        welcome.buttonText = built.buttonLabel;
        welcome.startButton = built.button;
        welcome.cursor = built.cursor;
        welcome.panelRoot = canvas.gameObject;
        if (built.button != null)
            UnityEventTools.AddPersistentListener(built.button.onClick, welcome.StartTour);
        welcome.ApplyText();

        var camera = Camera.main;
        if (camera != null)
            welcome.transform.rotation = TourPanelChrome.Facing(welcome.transform.position, camera.transform.position);

        var info = Object.FindObjectOfType<InfoPanel>();
        if (info != null)
        {
            Undo.RecordObject(info.gameObject, UndoName);
            info.gameObject.SetActive(false);
        }

        var manager = Object.FindObjectOfType<TourManager>();
        var popup = Object.FindObjectOfType<DataPopup>();
        if (popup == null && manager != null)
            popup = CreatePopup(manager.transform, camera, font);

        if (manager != null && popup != null)
        {
            Undo.RecordObject(manager, UndoName);
            manager.popup = popup;
        }

        UpdateArrow();

        var look = Object.FindObjectOfType<ArrivalLook>();
        if (look != null)
        {
            Undo.RecordObject(look, UndoName);
            look.enabled = false;
            EditorUtility.SetDirty(look);
        }

    }

    static void EnsureParts(TourPoint point)
    {
        for (int i = 0; i < point.transform.childCount; i++)
        {
            if (point.transform.GetChild(i).name.StartsWith("Part"))
                return;
        }

        Vector3[] local =
        {
            new Vector3(-1.1f, 0.7f, 0.3f),
            new Vector3(1.15f, 1.0f, -0.2f),
            new Vector3(0.15f, 1.35f, 0.9f)
        };
        for (int i = 0; i < local.Length; i++)
        {
            var part = NewChild("Part " + (i + 1), point.transform);
            part.transform.localPosition = local[i];
        }
    }

    static void SeedCallouts(TourPoint point)
    {
        if (point.callouts != null && point.callouts.Length > 0) return;

        var parts = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < point.transform.childCount; i++)
        {
            var child = point.transform.GetChild(i);
            if (child.name.StartsWith("Part"))
                parts.Add(child);
        }
        if (parts.Count == 0)
            parts.Add(point.transform);

        Vector3[] spreads =
        {
            new Vector3(0.15f, 1.55f, 0.35f),
            new Vector3(-1.35f, 0.55f, 0.15f),
            new Vector3(1.35f, 0.4f, 0.1f),
            new Vector3(0.35f, 0.95f, -0.7f)
        };

        var list = new System.Collections.Generic.List<TourCallout>();
        list.Add(new TourCallout
        {
            target = parts[0],
            title = point.title,
            text = point.description,
            labelOffset = spreads[0]
        });

        if (point.rows != null)
        {
            for (int i = 0; i < point.rows.Length; i++)
            {
                list.Add(new TourCallout
                {
                    target = parts[Mathf.Min(i + 1, parts.Count - 1)],
                    title = point.rows[i].key,
                    text = point.rows[i].value,
                    labelOffset = spreads[(i + 1) % spreads.Length]
                });
            }
        }

        Undo.RecordObject(point, UndoName);
        point.callouts = list.ToArray();
        EditorUtility.SetDirty(point);
    }

    static DataPopup CreatePopup(Transform tour, Camera camera, TMP_FontAsset font)
    {
        var root = NewChild("DataPopup", tour);
        var popup = root.AddComponent<DataPopup>();
        var canvasObject = NewChild("Canvas", root.transform);
        var rect = canvasObject.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(460f, 280f);
        rect.localScale = Vector3.one * 0.0022f;

        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        scaler.referencePixelsPerUnit = 100f;

        var built = TourPanelChrome.BuildPopup(canvas.transform, font, NewChild);
        popup.titleText = built.title;
        popup.descriptionText = built.description;
        popup.rowRoot = built.rowRoot;
        popup.rowTemplate = built.rowTemplate;
        popup.canvasGroup = built.group;

        var point = Object.FindObjectOfType<TourPoint>();
        if (point != null)
        {
            root.transform.position = point.PanelPosition;
            if (camera != null)
                root.transform.rotation = TourPanelChrome.Facing(root.transform.position, camera.transform.position);
            built.title.text = point.title;
            built.description.text = point.description;
        }
        return popup;
    }

    static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go;
    }
}
