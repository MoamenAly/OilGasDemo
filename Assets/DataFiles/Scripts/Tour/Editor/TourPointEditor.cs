using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TourPoint))]
public class TourPointEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var point = (TourPoint)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Floor arrow: add Waypoint children under this stop, then drag them in the scene. Order is top to bottom in the Hierarchy. Guide Start is optional — leave it off to begin at the player.",
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Waypoint"))
            AddChild(point, "Waypoint", point.transform.position + point.transform.right * 2f);
        if (GUILayout.Button("Add Guide Start"))
            AddChild(point, "Guide Start", point.transform.position - point.transform.forward * 2f);
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Use children as path"))
        {
            Undo.RecordObject(point, "Wire guide path");
            point.WirePathFromChildren();
            EditorUtility.SetDirty(point);
        }
    }

    void OnSceneGUI()
    {
        var point = (TourPoint)target;
        DrawHandle(point, point.guideStart, "Guide Start");
        if (point.waypoints != null)
        {
            for (int i = 0; i < point.waypoints.Length; i++)
                DrawHandle(point, point.waypoints[i], "Waypoint " + (i + 1));
        }

        if (point.callouts == null) return;
        for (int i = 0; i < point.callouts.Length; i++)
        {
            var callout = point.callouts[i];
            if (callout == null || callout.target == null) continue;

            Vector3 label = callout.target.position + callout.labelOffset;
            Handles.color = new Color(0.9f, 0.95f, 0.97f, 1f);
            Handles.DrawLine(callout.target.position, label);
            Handles.Label(label + Vector3.up * 0.12f, string.IsNullOrEmpty(callout.title) ? "Popup " + (i + 1) : callout.title);

            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(label, Quaternion.identity);
            if (!EditorGUI.EndChangeCheck()) continue;

            Undo.RecordObject(point, "Move popup");
            callout.labelOffset = moved - callout.target.position;
            EditorUtility.SetDirty(point);
        }
    }

    static void DrawHandle(TourPoint point, Transform marker, string label)
    {
        if (marker == null) return;
        Handles.color = new Color(0.1f, 0.88f, 0.98f, 1f);
        Handles.SphereHandleCap(0, marker.position, Quaternion.identity, 0.28f, EventType.Repaint);
        Handles.Label(marker.position + Vector3.up * 0.35f, label);
        EditorGUI.BeginChangeCheck();
        Vector3 moved = Handles.PositionHandle(marker.position, Quaternion.identity);
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(marker, "Move " + label);
        marker.position = moved;
        EditorUtility.SetDirty(marker);
        EditorUtility.SetDirty(point);
    }

    static void AddChild(TourPoint point, string name, Vector3 world)
    {
        string objectName = name;
        if (name == "Waypoint")
        {
            int count = 0;
            for (int i = 0; i < point.transform.childCount; i++)
            {
                if (point.transform.GetChild(i).name.StartsWith("Waypoint"))
                    count++;
            }
            objectName = count == 0 ? "Waypoint" : "Waypoint (" + count + ")";
        }
        else
        {
            for (int i = 0; i < point.transform.childCount; i++)
            {
                if (point.transform.GetChild(i).name == "Guide Start")
                    return;
            }
        }

        var go = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(go, "Add " + name);
        go.transform.SetParent(point.transform, true);
        go.transform.position = world;
        Undo.RecordObject(point, "Add " + name);
        point.WirePathFromChildren();
        EditorUtility.SetDirty(point);
        Selection.activeGameObject = go;
    }
}
