using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TourDirector))]
public class TourDirectorEditor : Editor
{
    private static readonly string[] References =
    {
        "welcome", "gate", "locomotion", "player", "guidance", "subtitleLabel", "subtitleGroup", "narrationSource"
    };

    private static readonly string[] Timing = { "charactersPerSecond", "minimumSubtitleTime", "subtitleFade" };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawGroup("References", References);
        DrawGroup("Subtitle Timing", Timing);
        DrawParts(serializedObject.FindProperty("parts"));
        serializedObject.ApplyModifiedProperties();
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
        for (int i = 0; i < parts.arraySize; i++)
        {
            SerializedProperty part = parts.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            string title = (i + 1) + ". " + part.FindPropertyRelative("partName").stringValue;
            part.isExpanded = EditorGUILayout.Foldout(part.isExpanded, title, true, EditorStyles.foldoutHeader);
            bool remove = false;
            if (part.isExpanded)
            {
                DrawPart(part);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Preview Path"))
                    Preview(i);
                if (GUILayout.Button("Clear Preview"))
                    ClearPreview();
                remove = GUILayout.Button("Remove Part");
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
            if (remove)
            {
                parts.DeleteArrayElementAtIndex(i);
                break;
            }
        }

        if (GUILayout.Button("Add Part"))
            parts.arraySize++;
    }

    private static void DrawPart(SerializedProperty part)
    {
        EditorGUILayout.PropertyField(part.FindPropertyRelative("partName"), new GUIContent("Name"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("target"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("reachDistance"));
        EditorGUILayout.PropertyField(part.FindPropertyRelative("pathPoints"), true);
        EditorGUILayout.Space(4f);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("subtitles"), new GUIContent("Subtitles (played first)"), true);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("tooltips"), new GUIContent("Tooltips (one by one)"), true);
        EditorGUILayout.PropertyField(part.FindPropertyRelative("tooltipGap"));
    }

    private void Preview(int index)
    {
        serializedObject.ApplyModifiedProperties();
        TourDirector director = (TourDirector)target;
        TourPart part = director.Parts[index];
        if (Application.isPlaying || director.Guidance == null || director.Player == null || part.target == null)
            return;

        director.Guidance.Show(director.Player, part.target, part.pathPoints);
        SceneView.RepaintAll();
    }

    private void ClearPreview()
    {
        TourDirector director = (TourDirector)target;
        if (!Application.isPlaying && director.Guidance != null)
            director.Guidance.Hide();
        SceneView.RepaintAll();
    }
}
