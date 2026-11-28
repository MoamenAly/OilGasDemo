using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TourDirector))]
public class TourDirectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("welcome"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("gate"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("locomotion"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("player"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("guidance"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("subtitleLabel"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("narrationSource"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewPartIndex"), new GUIContent("Preview Part"));

        EditorGUILayout.Space(6f);
        TourInspectorUtility.DrawTooltipList(serializedObject.FindProperty("parts"), true);
        serializedObject.ApplyModifiedProperties();
    }
}

[CustomEditor(typeof(TourStop))]
public class TourStopEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("partName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("reachDistance"));
        EditorGUILayout.Space(4f);
        TourInspectorUtility.DrawTooltipEntries(serializedObject.FindProperty("tooltips"));
        serializedObject.ApplyModifiedProperties();
    }
}

public static class TourInspectorUtility
{
    public static void DrawTooltipList(SerializedProperty parts, bool includeTarget)
    {
        EditorGUILayout.LabelField("Parts", EditorStyles.boldLabel);
        int count = Mathf.Max(0, EditorGUILayout.IntField("Part Count", parts.arraySize));
        if (count != parts.arraySize)
            parts.arraySize = count;

        for (int i = 0; i < parts.arraySize; i++)
        {
            SerializedProperty part = parts.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Part " + (i + 1), EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(part.FindPropertyRelative("partName"), new GUIContent("Name"));
            if (includeTarget)
                EditorGUILayout.PropertyField(part.FindPropertyRelative("target"), new GUIContent("Target"));
            EditorGUILayout.PropertyField(part.FindPropertyRelative("reachDistance"), new GUIContent("Reach Distance"));
            DrawTooltipEntries(part.FindPropertyRelative("tooltips"));
            EditorGUILayout.EndVertical();
        }
    }

    public static void DrawTooltipEntries(SerializedProperty tooltips)
    {
        EditorGUILayout.LabelField("Tooltips", EditorStyles.boldLabel);
        int count = Mathf.Max(0, EditorGUILayout.IntField("Tooltip Count", tooltips.arraySize));
        if (count != tooltips.arraySize)
            tooltips.arraySize = count;

        for (int i = 0; i < tooltips.arraySize; i++)
        {
            SerializedProperty tooltip = tooltips.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Tooltip " + (i + 1), EditorStyles.miniBoldLabel);
            EditorGUILayout.PropertyField(tooltip.FindPropertyRelative("text"), new GUIContent("Text"));
            EditorGUILayout.PropertyField(tooltip.FindPropertyRelative("narration"), new GUIContent("Narration"));
            EditorGUILayout.PropertyField(tooltip.FindPropertyRelative("delay"), new GUIContent("Delay (seconds)"));
            EditorGUILayout.EndVertical();
        }
    }
}
