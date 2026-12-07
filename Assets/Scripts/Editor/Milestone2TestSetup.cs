using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind.Editor
{
    /// <summary>
    /// One-click Editor utility to create the no-collision Ghost GameObject (with Trigger collider,
    /// Kinematic Rigidbody2D, and "Ghost" tag) and wire GhostTrail onto the Player.
    /// </summary>
    public static class Milestone2TestSetup
    {
        private const string GhostTagName = "Ghost";

        [MenuItem("Tools/What I Left Behind/Setup Milestone 2 Ghost")]
        public static void SetupGhostInScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Exit Play Mode First",
                    "Please stop Play Mode before running Setup Milestone 2 Ghost.",
                    "OK");
                return;
            }

            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                Milestone1TestSetup.SetupTestScene();
                player = GameObject.Find("Player");
                if (player == null)
                {
                    Debug.LogError("Could not find or create Player GameObject.");
                    return;
                }
            }

            if (!EnsureTagExists(GhostTagName))
            {
                Debug.LogError($"Could not create or find tag '{GhostTagName}'. Please add it manually in Tags and Layers.");
                return;
            }

            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Milestone1TestSetup.SquareSpritePath);
            if (squareSprite == null)
            {
                Debug.LogError($"Could not load built-in Square sprite at '{Milestone1TestSetup.SquareSpritePath}'.");
                return;
            }

            GameObject ghost = Milestone1TestSetup.CreateOrGetSquare(
                "Ghost",
                player.transform.position,
                Vector3.one,
                new Color(0.55f, 0.45f, 1f, 0.45f),
                0,
                squareSprite);

            ghost.tag = GhostTagName;

            SpriteRenderer ghostRenderer = ghost.GetComponent<SpriteRenderer>();
            if (ghostRenderer != null)
            {
                ghostRenderer.sortingOrder = -1;
            }

            Milestone1TestSetup.EnsureBoxCollider2D(ghost, squareSprite);
            BoxCollider2D bodyTrigger = ghost.GetComponent<BoxCollider2D>();
            if (bodyTrigger != null)
            {
                bodyTrigger.isTrigger = true;
            }

            Rigidbody2D ghostRb = ghost.GetComponent<Rigidbody2D>();
            if (ghostRb == null)
            {
                ghostRb = Undo.AddComponent<Rigidbody2D>(ghost);
            }

            ghostRb.bodyType = RigidbodyType2D.Kinematic;

            RemoveLegacyHeadPlatform(ghost.transform);
            WireGhostTrail(player, ghost, ghostRenderer, ghostRb);

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
            }

            Selection.activeGameObject = ghost;
            EditorGUIUtility.PingObject(ghost);

            Debug.Log("Milestone 2 Ghost setup complete! Press Play (▶), move around, and wait 4 seconds for the Ghost to appear.");
        }

        private static void RemoveLegacyHeadPlatform(Transform ghostTransform)
        {
            Transform headTransform = ghostTransform.Find("GhostHeadPlatform");
            if (headTransform != null)
            {
                Undo.DestroyObjectImmediate(headTransform.gameObject);
            }
        }

        private static void WireGhostTrail(
            GameObject player,
            GameObject ghost,
            SpriteRenderer ghostRenderer,
            Rigidbody2D ghostRb)
        {
            GhostTrail ghostTrail = player.GetComponent<GhostTrail>();
            if (ghostTrail == null)
            {
                ghostTrail = Undo.AddComponent<GhostTrail>(player);
            }

            SerializedObject trailSO = new SerializedObject(ghostTrail);
            trailSO.FindProperty("playerTransform").objectReferenceValue = player.transform;
            trailSO.FindProperty("playerSpriteRenderer").objectReferenceValue = player.GetComponent<SpriteRenderer>();
            trailSO.FindProperty("ghostObject").objectReferenceValue = ghost;
            trailSO.FindProperty("ghostSpriteRenderer").objectReferenceValue = ghostRenderer;
            trailSO.FindProperty("ghostRigidbody").objectReferenceValue = ghostRb;
            trailSO.FindProperty("delaySeconds").floatValue = 4.0f;
            trailSO.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static bool EnsureTagExists(string tagName)
        {
            foreach (string existingTag in UnityEditorInternal.InternalEditorUtility.tags)
            {
                if (existingTag == tagName)
                {
                    return true;
                }
            }

            Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagers == null || tagManagers.Length == 0)
            {
                return false;
            }

            SerializedObject tagManager = new SerializedObject(tagManagers[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            if (tagsProp == null || !tagsProp.isArray)
            {
                return false;
            }

            int index = tagsProp.arraySize;
            tagsProp.InsertArrayElementAtIndex(index);
            tagsProp.GetArrayElementAtIndex(index).stringValue = tagName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
