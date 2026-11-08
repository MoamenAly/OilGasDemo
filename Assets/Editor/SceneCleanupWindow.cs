using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public class SceneCleanupWindow : EditorWindow
{
    private enum CleanupScope
    {
        EntireScene,
        SelectedObject
    }

    private CleanupScope cleanupScope = CleanupScope.EntireScene;

    private int lastRemovedColliders = 0;
    private int lastRemovedMissingScripts = 0;
    private int lastRemovedEmptyObjects = 0;
    private int lastScannedObjects = 0;

    [MenuItem("Tools/Scene Cleanup Tool")]
    public static void ShowWindow()
    {
        GetWindow<SceneCleanupWindow>("Scene Cleanup");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);

        EditorGUILayout.LabelField(
            "Scene Cleanup Tool",
            EditorStyles.boldLabel
        );

        GUILayout.Space(10);

        // ============================
        // CLEANUP SCOPE
        // ============================

        EditorGUILayout.LabelField(
            "Cleanup Scope",
            EditorStyles.boldLabel
        );

        cleanupScope = (CleanupScope)EditorGUILayout.EnumPopup(
            "Apply To",
            cleanupScope
        );

        GUILayout.Space(5);

        if (cleanupScope == CleanupScope.SelectedObject)
        {
            if (Selection.activeGameObject != null)
            {
                if (Selection.activeGameObject.scene.IsValid())
                {
                    EditorGUILayout.HelpBox(
                        "Selected Object: " +
                        Selection.activeGameObject.name +
                        "\n\nThis object and all its children will be scanned.",
                        MessageType.Info
                    );
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Please select the GameObject from the Hierarchy, not the Project window.",
                        MessageType.Warning
                    );
                }
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Please select a GameObject from the Hierarchy.",
                    MessageType.Warning
                );
            }
        }
        else
        {
            EditorGUILayout.HelpBox(
                "All GameObjects in all currently opened Scenes will be scanned.",
                MessageType.Info
            );
        }

        GUILayout.Space(15);

        // ============================
        // REMOVE 3D COLLIDERS
        // ============================

        GUI.backgroundColor = new Color(1f, 0.7f, 0.3f);

        if (GUILayout.Button(
                "Remove All 3D Colliders",
                GUILayout.Height(40)))
        {
            if (CanRun())
            {
                if (EditorUtility.DisplayDialog(
                        "Remove 3D Colliders",
                        GetScopeMessage(
                            "Remove all 3D Collider components?"
                        ),
                        "Yes, Remove",
                        "Cancel"))
                {
                    RemoveAllColliders();
                }
            }
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.LabelField(
            "Removed 3D Colliders:",
            lastRemovedColliders.ToString()
        );

        GUILayout.Space(15);

        // ============================
        // REMOVE MISSING SCRIPTS
        // ============================

        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);

        if (GUILayout.Button(
                "Remove Missing Scripts",
                GUILayout.Height(40)))
        {
            if (CanRun())
            {
                if (EditorUtility.DisplayDialog(
                        "Remove Missing Scripts",
                        GetScopeMessage(
                            "Remove all Missing Script components?"
                        ),
                        "Yes, Remove",
                        "Cancel"))
                {
                    RemoveAllMissingScripts();
                }
            }
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.LabelField(
            "Removed Missing Scripts:",
            lastRemovedMissingScripts.ToString()
        );

        GUILayout.Space(15);

        // ============================
        // REMOVE EMPTY GAMEOBJECTS
        // ============================

        GUI.backgroundColor = new Color(0.6f, 0.8f, 1f);

        if (GUILayout.Button(
                "Remove Empty GameObjects",
                GUILayout.Height(40)))
        {
            if (CanRun())
            {
                if (EditorUtility.DisplayDialog(
                        "Remove Empty GameObjects",
                        GetScopeMessage(
                            "Remove all empty GameObjects?"
                        ),
                        "Yes, Remove",
                        "Cancel"))
                {
                    RemoveEmptyGameObjects();
                }
            }
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.LabelField(
            "Removed Empty Objects:",
            lastRemovedEmptyObjects.ToString()
        );

        GUILayout.Space(20);

        EditorGUILayout.LabelField(
            "Last Scanned GameObjects:",
            lastScannedObjects.ToString()
        );
    }

    // =====================================================
    // CHECK IF TOOL CAN RUN
    // =====================================================

    private bool CanRun()
    {
        if (cleanupScope == CleanupScope.SelectedObject)
        {
            GameObject selected = Selection.activeGameObject;

            if (selected == null)
            {
                EditorUtility.DisplayDialog(
                    "No Object Selected",
                    "Please select a GameObject from the Hierarchy first.",
                    "OK"
                );

                return false;
            }

            if (!selected.scene.IsValid())
            {
                EditorUtility.DisplayDialog(
                    "Invalid Selection",
                    "Please select the GameObject from the Hierarchy, not the Project window.",
                    "OK"
                );

                return false;
            }
        }

        return true;
    }

    // =====================================================
    // SCOPE MESSAGE
    // =====================================================

    private string GetScopeMessage(string message)
    {
        if (cleanupScope == CleanupScope.SelectedObject)
        {
            return message +
                   "\n\nSelected Object:\n" +
                   Selection.activeGameObject.name +
                   "\n\nIts children will also be included.";
        }

        return message +
               "\n\nThis will affect all currently opened Scenes.";
    }

    // =====================================================
    // GET OBJECTS TO SCAN
    // =====================================================

    private List<GameObject> GetObjectsToScan()
    {
        List<GameObject> objects = new List<GameObject>();

        // ============================
        // SELECTED OBJECT
        // ============================

        if (cleanupScope == CleanupScope.SelectedObject)
        {
            GameObject selected = Selection.activeGameObject;

            if (selected == null)
                return objects;

            if (!selected.scene.IsValid())
                return objects;

            Transform[] transforms =
                selected.GetComponentsInChildren<Transform>(true);

            foreach (Transform t in transforms)
            {
                if (t != null)
                {
                    objects.Add(t.gameObject);
                }
            }

            return objects;
        }

        // ============================
        // ENTIRE SCENE
        // ============================

        for (int sceneIndex = 0;
             sceneIndex < SceneManager.sceneCount;
             sceneIndex++)
        {
            Scene scene =
                SceneManager.GetSceneAt(sceneIndex);

            if (!scene.isLoaded)
                continue;

            GameObject[] rootObjects =
                scene.GetRootGameObjects();

            foreach (GameObject root in rootObjects)
            {
                Transform[] transforms =
                    root.GetComponentsInChildren<Transform>(true);

                foreach (Transform t in transforms)
                {
                    if (t != null)
                    {
                        objects.Add(t.gameObject);
                    }
                }
            }
        }

        return objects;
    }

    // =====================================================
    // REMOVE ALL 3D COLLIDERS
    // =====================================================

    private void RemoveAllColliders()
    {
        lastRemovedColliders = 0;
        lastScannedObjects = 0;

        int objectsWithColliders = 0;

        List<GameObject> objects =
            GetObjectsToScan();

        if (objects.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Nothing To Scan",
                "No valid Scene GameObjects were found.",
                "OK"
            );

            return;
        }

        try
        {
            for (int i = 0; i < objects.Count; i++)
            {
                GameObject go = objects[i];

                if (go == null)
                    continue;

                if (!go.scene.IsValid())
                    continue;

                lastScannedObjects++;

                EditorUtility.DisplayProgressBar(
                    "Removing 3D Colliders",
                    "Checking: " + go.name,
                    objects.Count > 0
                        ? (float)i / objects.Count
                        : 0f
                );

                Collider[] colliders =
                    go.GetComponents<Collider>();

                if (colliders.Length == 0)
                    continue;

                objectsWithColliders++;

                foreach (Collider collider in colliders)
                {
                    if (collider == null)
                        continue;

                    Undo.DestroyObjectImmediate(collider);

                    lastRemovedColliders++;
                }

                EditorUtility.SetDirty(go);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        MarkScenesDirty();

        Debug.Log(
            "[Scene Cleanup] " +
            "Scanned: " + lastScannedObjects +
            " | Objects With Colliders: " + objectsWithColliders +
            " | Removed Colliders: " + lastRemovedColliders
        );

        EditorUtility.DisplayDialog(
            "Collider Cleanup Complete",
            "Scanned GameObjects: " +
            lastScannedObjects +
            "\n\nObjects With Colliders: " +
            objectsWithColliders +
            "\n\nRemoved 3D Colliders: " +
            lastRemovedColliders,
            "OK"
        );
    }

    // =====================================================
    // REMOVE MISSING SCRIPTS
    // =====================================================

    private void RemoveAllMissingScripts()
    {
        lastRemovedMissingScripts = 0;
        lastScannedObjects = 0;

        List<GameObject> objects =
            GetObjectsToScan();

        if (objects.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Nothing To Scan",
                "No valid Scene GameObjects were found.",
                "OK"
            );

            return;
        }

        try
        {
            for (int i = 0; i < objects.Count; i++)
            {
                GameObject go = objects[i];

                if (go == null)
                    continue;

                if (!go.scene.IsValid())
                    continue;

                lastScannedObjects++;

                EditorUtility.DisplayProgressBar(
                    "Removing Missing Scripts",
                    "Checking: " + go.name,
                    objects.Count > 0
                        ? (float)i / objects.Count
                        : 0f
                );

                int missingCount =
                    GameObjectUtility
                        .GetMonoBehavioursWithMissingScriptCount(go);

                if (missingCount <= 0)
                    continue;

                Undo.RegisterCompleteObjectUndo(
                    go,
                    "Remove Missing Scripts"
                );

                int removed =
                    GameObjectUtility
                        .RemoveMonoBehavioursWithMissingScript(go);

                lastRemovedMissingScripts += removed;

                EditorUtility.SetDirty(go);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        MarkScenesDirty();

        Debug.Log(
            "[Scene Cleanup] Removed Missing Scripts: " +
            lastRemovedMissingScripts
        );

        EditorUtility.DisplayDialog(
            "Missing Script Cleanup Complete",
            "Scanned GameObjects: " +
            lastScannedObjects +
            "\n\nRemoved Missing Scripts: " +
            lastRemovedMissingScripts,
            "OK"
        );
    }

    // =====================================================
    // REMOVE EMPTY GAMEOBJECTS
    // =====================================================

    private void RemoveEmptyGameObjects()
    {
        lastRemovedEmptyObjects = 0;
        lastScannedObjects = 0;

        List<GameObject> objects =
            GetObjectsToScan();

        if (objects.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Nothing To Scan",
                "No valid Scene GameObjects were found.",
                "OK"
            );

            return;
        }

        try
        {
            // نبدأ من آخر Child إلى Parent
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                GameObject go = objects[i];

                if (go == null)
                    continue;

                if (!go.scene.IsValid())
                    continue;

                lastScannedObjects++;

                EditorUtility.DisplayProgressBar(
                    "Removing Empty GameObjects",
                    "Checking: " + go.name,
                    objects.Count > 0
                        ? (float)(objects.Count - i) / objects.Count
                        : 0f
                );

                Component[] components =
                    go.GetComponents<Component>();

                bool hasOnlyTransform =
                    components.Length == 1 &&
                    components[0] is Transform;

                bool hasNoChildren =
                    go.transform.childCount == 0;

                if (hasOnlyTransform &&
                    hasNoChildren)
                {
                    Undo.DestroyObjectImmediate(go);

                    lastRemovedEmptyObjects++;
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        MarkScenesDirty();

        Debug.Log(
            "[Scene Cleanup] Removed Empty GameObjects: " +
            lastRemovedEmptyObjects
        );

        EditorUtility.DisplayDialog(
            "Empty Object Cleanup Complete",
            "Scanned GameObjects: " +
            lastScannedObjects +
            "\n\nRemoved Empty GameObjects: " +
            lastRemovedEmptyObjects,
            "OK"
        );
    }

    // =====================================================
    // MARK SCENES DIRTY
    // =====================================================

    private void MarkScenesDirty()
    {
        for (int i = 0;
             i < SceneManager.sceneCount;
             i++)
        {
            Scene scene =
                SceneManager.GetSceneAt(i);

            if (scene.isLoaded)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }
    }
}