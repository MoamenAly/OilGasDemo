using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tour Director inspector. "Edit Path" shows the guide arrow for a part in the Scene view,
/// with handles to move and rotate its path points and a width slider.
/// </summary>
[CustomEditor(typeof(TourDirector))]
public class TourDirectorEditor : Editor
{
    private static readonly string[] References =
    {
        "welcome", "gate", "locomotion", "player", "guidance", "subtitleLabel", "subtitleGroup", "narrationSource"
    };

    private static readonly string[] Language = { "startLanguage", "rememberLastChoice" };
    private static readonly string[] Arabic = { "arabicFont", "keepEnglishDigits" };
    private static readonly string[] Targets = { "showTargetsInOrder", "targetPopDuration" };
    private static readonly string[] Timing = { "charactersPerSecond", "minimumSubtitleTime", "subtitleFade" };

    // Kept between selections so the edited part comes back when the director is selected again.
    private static int editPart = -1;
    private static int selectedPoint = -1;

    private TourDirector Director => (TourDirector)target;

    private void OnEnable()
    {
        if (editPart >= 0)
            RefreshPreview();
    }

    private void OnDisable()
    {
        Tools.hidden = false;
        if (editPart >= 0 && Director != null && Director.Guidance != null && !Application.isPlaying)
            Director.Guidance.Hide();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawGroup("References", References);
        DrawGroup("Language", Language);
        DrawGroup("Arabic Text", Arabic);
        DrawGroup("Teleports", Targets);
        DrawGroup("Subtitle Timing", Timing);
        DrawParts(serializedObject.FindProperty("parts"));
        if (serializedObject.ApplyModifiedProperties() && editPart >= 0)
            RefreshPreview();
    }

    private void DrawGroup(string title, string[] names)
    {
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        foreach (string propertyName in names)
            EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName));
        EditorGUILayout.Space(6f);
    }

    private void DrawParts(SerializedProperty parts)
    {
        EditorGUILayout.LabelField("Parts", EditorStyles.boldLabel);
        if (editPart >= parts.arraySize)
            StopEditing();

        for (int i = 0; i < parts.arraySize; i++)
        {
            SerializedProperty part = parts.GetArrayElementAtIndex(i);
            bool editing = editPart == i;
            GUI.backgroundColor = editing ? new Color(0.6f, 0.9f, 1f) : Color.white;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = Color.white;

            string title = (i + 1) + ". " + part.FindPropertyRelative("partName").stringValue;
            part.isExpanded = EditorGUILayout.Foldout(part.isExpanded || editing, title, true, EditorStyles.foldoutHeader);
            bool remove = false;
            if (part.isExpanded)
            {
                DrawPart(part);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(editing ? "Stop Editing Path" : "Edit Path"))
                {
                    if (editing)
                        StopEditing();
                    else
                        StartEditing(i);
                }

                remove = GUILayout.Button("Remove Part", GUILayout.Width(100f));
                EditorGUILayout.EndHorizontal();
                if (editing)
                    DrawPathTools(part);
            }

            EditorGUILayout.EndVertical();
            if (remove)
            {
                if (editing)
                    StopEditing();
                parts.DeleteArrayElementAtIndex(i);
                break;
            }
        }

        if (GUILayout.Button("Add Part"))
            parts.arraySize++;
    }

    private void DrawPart(SerializedProperty part)
    {
        EditorGUILayout.PropertyField(part.FindPropertyRelative("partName"), new GUIContent("Name"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("target"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("reachDistance"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("pathStyle"), new GUIContent("Path Type", "Curve = smooth bends through the points. Linear = straight lines between them."));
        DrawWidth(part.FindPropertyRelative("pathWidth"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("pathPoints"), true);
        EditorGUILayout.Space(4f);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("subtitles"), new GUIContent("Subtitles (played first)"), true);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("tooltips"), new GUIContent("Tooltips (one by one)"), true);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("tooltipGap"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("gatePanel"), new GUIContent("Gate Panel (replaces tooltips)", "Kiosk hologram shown after the subtitles instead of the tooltips. Its button opens the gate."));
    }

    private void DrawWidth(SerializedProperty width)
    {
        float fallback = Director.Guidance != null ? Director.Guidance.DefaultWidth : 1f;
        EditorGUILayout.BeginHorizontal();
        bool custom = width.floatValue > 0f;
        bool wantCustom = EditorGUILayout.Toggle(new GUIContent("Path Width", "Set a width for this part's arrow. Off = the guide arrow's default width."), custom);
        if (wantCustom != custom)
            width.floatValue = wantCustom ? fallback : 0f;
        using (new EditorGUI.DisabledScope(!wantCustom))
        {
            float shown = wantCustom ? width.floatValue : fallback;
            float changed = EditorGUILayout.Slider(shown, 0.2f, 4f);
            if (wantCustom)
                width.floatValue = changed;
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawPathTools(SerializedProperty part)
    {
        SerializedProperty points = part.FindPropertyRelative("pathPoints");
        bool linear = part.FindPropertyRelative("pathStyle").enumValueIndex == (int)TourPathStyle.Linear;
        EditorGUILayout.HelpBox(
            linear
                ? "Click a point in the Scene view to select it, then press W to move it. Linear paths draw straight lines between points, so rotation has no effect."
                : "Click a point in the Scene view to select it. Press W to move it, E to rotate it. Rotating a point steers the arrow through it in the direction of its blue arrow.",
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        for (int p = 0; p < points.arraySize; p++)
        {
            GUI.backgroundColor = p == selectedPoint ? new Color(0.4f, 0.85f, 1f) : Color.white;
            if (GUILayout.Button((p + 1).ToString(), GUILayout.Width(28f)))
                SelectPoint(p);
        }

        GUI.backgroundColor = Color.white;
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(selectedPoint >= 0 ? "Add Point After " + (selectedPoint + 1) : "Add Point"))
            AddPoint(part);
        using (new EditorGUI.DisabledScope(!HasSelection(points)))
        {
            if (GUILayout.Button("Delete Point"))
                DeletePoint(points);
        }

        if (GUILayout.Button("Frame Path"))
            FramePath();
        EditorGUILayout.EndHorizontal();

        if (!HasSelection(points))
            return;

        Transform point = (Transform)points.GetArrayElementAtIndex(selectedPoint).objectReferenceValue;
        if (point == null)
            return;

        EditorGUI.BeginChangeCheck();
        Vector3 position = EditorGUILayout.Vector3Field("Point " + (selectedPoint + 1) + " Position", point.position);
        float yaw = EditorGUILayout.Slider("Point " + (selectedPoint + 1) + " Direction", Mathf.Repeat(point.eulerAngles.y + 180f, 360f) - 180f, -180f, 180f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(point, "Edit Path Point");
            point.position = position;
            if (!Mathf.Approximately(yaw, Mathf.Repeat(point.eulerAngles.y + 180f, 360f) - 180f))
            {
                point.rotation = Quaternion.Euler(0f, yaw, 0f);
                EnableSteer(point);
            }

            RefreshPreview();
        }

        if (linear)
            return;

        TourPathPoint settings = point.GetComponent<TourPathPoint>();
        EditorGUI.BeginChangeCheck();
        bool steer = EditorGUILayout.Toggle(new GUIContent("Steer With Rotation", "Off = the arrow makes its own smooth curve through this point."), settings != null && settings.steer);
        float strength = settings != null ? settings.curveStrength : 1f;
        using (new EditorGUI.DisabledScope(!steer))
            strength = EditorGUILayout.Slider("Curve Strength", strength, 0.2f, 2f);
        if (EditorGUI.EndChangeCheck())
        {
            if (settings == null)
                settings = Undo.AddComponent<TourPathPoint>(point.gameObject);
            Undo.RecordObject(settings, "Edit Path Point");
            settings.steer = steer;
            settings.curveStrength = strength;
            RefreshPreview();
        }
    }

    private void OnSceneGUI()
    {
        if (editPart < 0 || editPart >= Director.Parts.Count || Application.isPlaying)
            return;

        TourPart part = Director.Parts[editPart];
        Tools.hidden = true;

        Transform start = PathStart(editPart);
        if (start != null)
            Label(start.position, "Start");
        if (part.target != null)
            Label(part.target.position, "Target");

        bool changed = false;
        for (int i = 0; i < part.pathPoints.Count; i++)
        {
            Transform point = part.pathPoints[i];
            if (point == null)
                continue;

            float size = HandleUtility.GetHandleSize(point.position) * 0.12f;
            Handles.color = i == selectedPoint ? new Color(0.3f, 0.9f, 1f) : Color.white;
            if (Handles.Button(point.position, Quaternion.identity, size, size * 1.3f, Handles.SphereHandleCap))
            {
                SelectPoint(i);
                Repaint();
            }

            Label(point.position, (i + 1).ToString());
            TourPathPoint settings = point.GetComponent<TourPathPoint>();
            if (settings != null && settings.SteerDirection != Vector3.zero)
            {
                Handles.color = new Color(0.2f, 0.9f, 1f);
                Handles.ArrowHandleCap(0, point.position + Vector3.up * 0.15f, Quaternion.LookRotation(settings.SteerDirection), HandleUtility.GetHandleSize(point.position) * 0.6f * settings.curveStrength, EventType.Repaint);
            }

            if (i != selectedPoint)
                continue;

            if (Tools.current == Tool.Rotate && part.pathStyle == TourPathStyle.Curve)
            {
                EditorGUI.BeginChangeCheck();
                Quaternion rotation = Handles.RotationHandle(point.rotation, point.position);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(point, "Rotate Path Point");
                    // Only the heading matters; the arrow always lies on the ground.
                    point.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
                    EnableSteer(point);
                    changed = true;
                }
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                Vector3 position = Handles.PositionHandle(point.position, Tools.pivotRotation == PivotRotation.Local ? point.rotation : Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(point, "Move Path Point");
                    point.position = position;
                    changed = true;
                }
            }
        }

        if (changed)
        {
            RefreshPreview();
            Repaint();
        }
    }

    private static void Label(Vector3 position, string text)
    {
        Handles.Label(position + Vector3.up * 0.6f, text, EditorStyles.whiteBoldLabel);
    }

    private void StartEditing(int index)
    {
        editPart = index;
        selectedPoint = Director.Parts[index].pathPoints.Count > 0 ? 0 : -1;
        RefreshPreview();
        FramePath();
    }

    private void StopEditing()
    {
        editPart = -1;
        selectedPoint = -1;
        Tools.hidden = false;
        if (Director.Guidance != null && !Application.isPlaying)
            Director.Guidance.Hide();
        SceneView.RepaintAll();
    }

    private void SelectPoint(int index)
    {
        selectedPoint = index;
        SceneView.RepaintAll();
    }

    private static bool HasSelection(SerializedProperty points)
    {
        return selectedPoint >= 0 && selectedPoint < points.arraySize;
    }

    private Transform PathStart(int index)
    {
        if (index > 0 && Director.Parts[index - 1] != null && Director.Parts[index - 1].target != null)
            return Director.Parts[index - 1].target;
        return Director.Player;
    }

    private void RefreshPreview()
    {
        if (editPart < 0 || Application.isPlaying || Director.Guidance == null || editPart >= Director.Parts.Count)
            return;

        TourPart part = Director.Parts[editPart];
        Transform start = PathStart(editPart);
        if (start == null || part.target == null)
            return;

        Physics.SyncTransforms();
        Director.Guidance.Show(start, part.target, part.pathPoints, part.pathWidth, part.pathStyle);
        SceneView.RepaintAll();
    }

    private void FramePath()
    {
        if (editPart < 0 || SceneView.lastActiveSceneView == null)
            return;

        TourPart part = Director.Parts[editPart];
        List<Vector3> points = new List<Vector3>();
        Transform start = PathStart(editPart);
        if (start != null)
            points.Add(start.position);
        foreach (Transform point in part.pathPoints)
        {
            if (point != null)
                points.Add(point.position);
        }

        if (part.target != null)
            points.Add(part.target.position);
        if (points.Count == 0)
            return;

        Bounds bounds = new Bounds(points[0], Vector3.one * 4f);
        foreach (Vector3 point in points)
            bounds.Encapsulate(point);
        SceneView.lastActiveSceneView.Frame(bounds, false);
    }

    private void AddPoint(SerializedProperty part)
    {
        TourPart data = Director.Parts[editPart];
        SerializedProperty points = part.FindPropertyRelative("pathPoints");
        int insertAt = HasSelection(points) ? selectedPoint + 1 : points.arraySize;

        Transform before = insertAt > 0 ? data.pathPoints[insertAt - 1] : PathStart(editPart);
        Transform after = insertAt < data.pathPoints.Count ? data.pathPoints[insertAt] : data.target;
        Vector3 position = before != null && after != null
            ? Vector3.Lerp(before.position, after.position, 0.5f)
            : Director.transform.position;

        Transform container = PathContainer(data);
        GameObject point = new GameObject("Path Point " + (points.arraySize + 1));
        Undo.RegisterCreatedObjectUndo(point, "Add Path Point");
        Undo.SetTransformParent(point.transform, container, "Add Path Point");
        point.transform.position = position;
        if (before != null && after != null)
        {
            Vector3 heading = after.position - before.position;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.001f)
                point.transform.rotation = Quaternion.LookRotation(heading);
        }

        point.transform.SetSiblingIndex(Mathf.Min(insertAt, container.childCount - 1));
        points.InsertArrayElementAtIndex(insertAt);
        points.GetArrayElementAtIndex(insertAt).objectReferenceValue = point.transform;
        serializedObject.ApplyModifiedProperties();
        selectedPoint = insertAt;
        RefreshPreview();
    }

    private void DeletePoint(SerializedProperty points)
    {
        Transform point = (Transform)points.GetArrayElementAtIndex(selectedPoint).objectReferenceValue;
        points.GetArrayElementAtIndex(selectedPoint).objectReferenceValue = null;
        points.DeleteArrayElementAtIndex(selectedPoint);
        serializedObject.ApplyModifiedProperties();
        if (point != null)
            Undo.DestroyObjectImmediate(point.gameObject);
        selectedPoint = Mathf.Min(selectedPoint, points.arraySize - 1);
        RefreshPreview();
    }

    private Transform PathContainer(TourPart data)
    {
        foreach (Transform point in data.pathPoints)
        {
            if (point != null && point.parent != null)
                return point.parent;
        }

        GameObject container = new GameObject("Tour Part " + (editPart + 1) + " Path");
        Undo.RegisterCreatedObjectUndo(container, "Add Path Point");
        Undo.SetTransformParent(container.transform, Director.transform, "Add Path Point");
        container.transform.localPosition = Vector3.zero;
        return container.transform;
    }

    private static void EnableSteer(Transform point)
    {
        TourPathPoint settings = point.GetComponent<TourPathPoint>();
        if (settings == null)
        {
            settings = Undo.AddComponent<TourPathPoint>(point.gameObject);
            return;
        }

        if (!settings.steer)
        {
            Undo.RecordObject(settings, "Steer Path Point");
            settings.steer = true;
        }
    }
}
