using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind.Editor
{
    /// <summary>
    /// One-click Editor utility to populate the active scene with a Player, GroundCheck,
    /// and test Floor/Platform for verifying Milestone 1 in Play Mode.
    /// </summary>
    public static class Milestone1TestSetup
    {
        internal const string SquareSpritePath =
            "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

        internal const string GroundLayerName = "Ground";

        [MenuItem("Tools/What I Left Behind/Setup Milestone 1 Test")]
        public static void SetupTestScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Exit Play Mode First",
                    "Please stop Play Mode before running Setup Milestone 1 Test.",
                    "OK");
                return;
            }

            int groundLayer = EnsureLayerExists(GroundLayerName);
            if (groundLayer < 0)
            {
                Debug.LogError($"Could not create or find layer '{GroundLayerName}'. Please add it manually in Project Settings > Tags and Layers.");
                return;
            }

            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            if (squareSprite == null)
            {
                Debug.LogError($"Could not load built-in Square sprite at '{SquareSpritePath}'.");
                return;
            }

            GameObject floor = CreateOrGetSquare(
                "Floor",
                new Vector3(0f, -3f, 0f),
                new Vector3(16f, 1f, 1f),
                new Color(0.22f, 0.25f, 0.32f, 1f),
                groundLayer,
                squareSprite);

            EnsureBoxCollider2D(floor, squareSprite);

            GameObject platform = CreateOrGetSquare(
                "TestPlatform",
                new Vector3(4f, -1f, 0f),
                new Vector3(4f, 0.5f, 1f),
                new Color(0.28f, 0.32f, 0.40f, 1f),
                groundLayer,
                squareSprite);

            EnsureBoxCollider2D(platform, squareSprite);

            GameObject player = CreateOrGetSquare(
                "Player",
                new Vector3(-2f, 0f, 0f),
                Vector3.one,
                new Color(0.25f, 0.85f, 1f, 1f),
                0,
                squareSprite);

            player.tag = "Player";
            EnsureBoxCollider2D(player, squareSprite);

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = Undo.AddComponent<Rigidbody2D>(player);
            }

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            PlayerController2D controller = player.GetComponent<PlayerController2D>();
            if (controller == null)
            {
                controller = Undo.AddComponent<PlayerController2D>(player);
            }

            Transform groundCheckTransform = player.transform.Find("GroundCheck");
            if (groundCheckTransform == null)
            {
                GameObject groundCheckObj = new GameObject("GroundCheck");
                Undo.RegisterCreatedObjectUndo(groundCheckObj, "Create GroundCheck");
                groundCheckObj.transform.SetParent(player.transform, false);
                groundCheckTransform = groundCheckObj.transform;
            }

            groundCheckTransform.localPosition = new Vector3(0f, -0.5f, 0f);

            SerializedObject controllerSO = new SerializedObject(controller);
            controllerSO.FindProperty("groundCheck").objectReferenceValue = groundCheckTransform;
            controllerSO.FindProperty("groundLayer").intValue = 1 << groundLayer;
            controllerSO.ApplyModifiedPropertiesWithoutUndo();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
            }

            Selection.activeGameObject = player;
            EditorGUIUtility.PingObject(player);

            Debug.Log("Milestone 1 test scene setup complete! Press Play (▶) to test A/D or Arrow keys to move and Space/W/Up to jump.");
        }

        internal static GameObject CreateOrGetSquare(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Color color,
            int layer,
            Sprite sprite)
        {
            GameObject existing = GameObject.Find(objectName);
            GameObject go = existing != null ? existing : new GameObject(objectName);

            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(go, $"Create {objectName}");
            }
            else
            {
                Undo.RecordObject(go.transform, $"Update {objectName}");
            }

            go.transform.position = position;
            go.transform.localScale = scale;
            go.layer = layer;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = Undo.AddComponent<SpriteRenderer>(go);
            }

            sr.sprite = sprite;
            sr.color = color;
            return go;
        }

        internal static void EnsureBoxCollider2D(GameObject go, Sprite sprite)
        {
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null)
            {
                box = Undo.AddComponent<BoxCollider2D>(go);
            }

            box.size = sprite.rect.size / sprite.pixelsPerUnit;
        }

        internal static int EnsureLayerExists(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
            {
                return existing;
            }

            Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagers == null || tagManagers.Length == 0)
            {
                return -1;
            }

            SerializedObject tagManager = new SerializedObject(tagManagers[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray)
            {
                return -1;
            }

            for (int i = 8; i < layersProp.arraySize; i++)
            {
                SerializedProperty layerEntry = layersProp.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layerEntry.stringValue))
                {
                    layerEntry.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }

            return -1;
        }
    }
}
