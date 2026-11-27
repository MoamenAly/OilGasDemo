using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GuideArrow))]
public class GuideArrowEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "This object draws the floor path in Play mode. Width, colour and Ground Offset are edited here. Bends come from Waypoint children on each Tour Point.",
            MessageType.Info);
        if (!GUILayout.Button("Apply style")) return;
        var arrow = (GuideArrow)target;
        Undo.RecordObject(arrow, "Apply guide style");
        arrow.ApplyStyle();
        EditorUtility.SetDirty(arrow);
    }
}
