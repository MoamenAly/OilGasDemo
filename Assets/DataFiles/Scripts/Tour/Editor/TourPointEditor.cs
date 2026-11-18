using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TourPoint))]
public class TourPointEditor : Editor
{
    void OnSceneGUI()
    {
        var point = (TourPoint)target;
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
}
