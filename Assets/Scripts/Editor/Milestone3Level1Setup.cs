using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind.Editor
{
    /// <summary>
    /// One-click Editor utility to build and wire the full Level 1 greybox puzzle layout
    /// (LeftPlatform, PlateA, BridgeLever, MovingPlatform + waypoints, RightPlatform,
    /// PlateB, ExitDoor, Player, Ghost, and LevelReset) and save the active scene.
    /// </summary>
    public static class Milestone3Level1Setup
    {
        private const string PlayerTagName = "Player";
        private const string GhostTagName = "Ghost";

        [MenuItem("Tools/What I Left Behind/Setup Milestone 3 Level 1")]
        public static void SetupLevel1Scene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Exit Play Mode First",
                    "Please stop Play Mode before running Setup Milestone 3 Level 1.",
                    "OK");
                return;
            }

            int groundLayer = Milestone1TestSetup.EnsureLayerExists(Milestone1TestSetup.GroundLayerName);
            if (groundLayer < 0)
            {
                Debug.LogError($"Could not create or find layer '{Milestone1TestSetup.GroundLayerName}'.");
                return;
            }

            if (!Milestone2TestSetup.EnsureTagExists(GhostTagName))
            {
                Debug.LogError($"Could not create or find tag '{GhostTagName}'.");
                return;
            }

            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Milestone1TestSetup.SquareSpritePath);
            if (squareSprite == null)
            {
                Debug.LogError($"Could not load built-in Square sprite at '{Milestone1TestSetup.SquareSpritePath}'.");
                return;
            }

            CleanupOldTestObjects();

            // 1. Static Level Geometry
            GameObject leftPlatform = CreateSolidBox(
                "LeftPlatform",
                new Vector3(-5.5f, -2.5f, 0f),
                new Vector3(6.0f, 1.0f, 1.0f),
                new Color(0.20f, 0.23f, 0.30f, 1f),
                groundLayer,
                squareSprite);

            GameObject rightPlatform = CreateSolidBox(
                "RightPlatform",
                new Vector3(5.5f, -2.0f, 0f),
                new Vector3(6.0f, 1.0f, 1.0f),
                new Color(0.20f, 0.23f, 0.30f, 1f),
                groundLayer,
                squareSprite);

            // 2. Switches on Left & Right Platforms
            PressurePlate plateA = CreatePressurePlate(
                "PlateA",
                new Vector3(-5.0f, -1.9f, 0f),
                new Vector3(2.0f, 0.2f, 1f),
                squareSprite);

            Lever bridgeLever = CreateLever(
                "BridgeLever",
                new Vector3(-3.0f, -1.65f, 0f),
                new Vector3(0.45f, 0.7f, 1f),
                squareSprite);

            PressurePlate plateB = CreatePressurePlate(
                "PlateB",
                new Vector3(6.0f, -1.4f, 0f),
                new Vector3(2.2f, 0.2f, 1f),
                squareSprite);

            // 3. Moving Platform System (linked to BridgeLever)
            SetupMovingPlatformSystem(bridgeLever, groundLayer, squareSprite);

            // 4. Exit Door (linked to BOTH PlateA and PlateB)
            CreateExitDoor(
                "ExitDoor",
                new Vector3(6.7f, -0.75f, 0f),
                new Vector3(1.1f, 1.5f, 1f),
                new Activatable[] { plateA, plateB },
                squareSprite);

            // 5. Player & No-Collision 4s Ghost
            GameObject player = SetupPlayer(new Vector3(-7.2f, -1.0f, 0f), groundLayer, squareSprite);
            GameObject ghost = SetupGhost(player.transform.position, squareSprite);
            WireGhostTrail(player, ghost);

            // 6. Level Reset Controller
            SetupLevelReset(player.transform);

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                if (!string.IsNullOrEmpty(activeScene.path))
                {
                    EditorSceneManager.SaveScene(activeScene);
                }
            }

            Selection.activeGameObject = player;
            EditorGUIUtility.PingObject(player);

            Debug.Log(
                "Milestone 3 Level 1 greybox built and wired! " +
                $"({leftPlatform.name} & {rightPlatform.name} ready). Press Play (▶) to test.");
        }

        private static void CleanupOldTestObjects()
        {
            DestroyIfExists("Floor");
            DestroyIfExists("TestPlatform");
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject obj = GameObject.Find(objectName);
            if (obj != null)
            {
                Undo.DestroyObjectImmediate(obj);
            }
        }

        private static GameObject CreateSolidBox(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Color color,
            int layer,
            Sprite sprite)
        {
            GameObject go = Milestone1TestSetup.CreateOrGetSquare(objectName, position, scale, color, layer, sprite);
            Milestone1TestSetup.EnsureBoxCollider2D(go, sprite);
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = false;
            }

            return go;
        }

        private static PressurePlate CreatePressurePlate(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Sprite sprite)
        {
            GameObject go = Milestone1TestSetup.CreateOrGetSquare(
                objectName,
                position,
                scale,
                new Color(0.85f, 0.25f, 0.25f, 1f),
                0,
                sprite);

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = 1;
            }

            Milestone1TestSetup.EnsureBoxCollider2D(go, sprite);
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
            }

            PressurePlate plate = go.GetComponent<PressurePlate>();
            if (plate == null)
            {
                plate = Undo.AddComponent<PressurePlate>(go);
            }

            return plate;
        }

        private static Lever CreateLever(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Sprite sprite)
        {
            GameObject go = Milestone1TestSetup.CreateOrGetSquare(
                objectName,
                position,
                scale,
                new Color(0.85f, 0.25f, 0.25f, 1f),
                0,
                sprite);

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = 1;
            }

            Milestone1TestSetup.EnsureBoxCollider2D(go, sprite);
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
            }

            Lever lever = go.GetComponent<Lever>();
            if (lever == null)
            {
                lever = Undo.AddComponent<Lever>(go);
            }

            SerializedObject leverSO = new SerializedObject(lever);
            leverSO.FindProperty("toggleCooldown").floatValue = 0.5f;
            leverSO.FindProperty("oneShot").boolValue = false;
            leverSO.ApplyModifiedPropertiesWithoutUndo();

            return lever;
        }

        private static void SetupMovingPlatformSystem(Lever bridgeLever, int groundLayer, Sprite sprite)
        {
            GameObject group = GameObject.Find("MovingPlatformSystem");
            if (group == null)
            {
                group = new GameObject("MovingPlatformSystem");
                Undo.RegisterCreatedObjectUndo(group, "Create MovingPlatformSystem");
            }

            Transform pointA = EnsureWaypoint(group.transform, "WaypointA", new Vector3(-1.2f, -1.9f, 0f));
            Transform pointB = EnsureWaypoint(group.transform, "WaypointB", new Vector3(1.2f, -1.65f, 0f));

            GameObject platformObj = CreateSolidBox(
                "MovingPlatform",
                pointA.position,
                new Vector3(2.2f, 0.4f, 1f),
                new Color(0.42f, 0.52f, 0.68f, 1f),
                groundLayer,
                sprite);

            platformObj.transform.SetParent(group.transform, true);

            Rigidbody2D platformRb = platformObj.GetComponent<Rigidbody2D>();
            if (platformRb == null)
            {
                platformRb = Undo.AddComponent<Rigidbody2D>(platformObj);
            }

            platformRb.bodyType = RigidbodyType2D.Kinematic;

            MovingPlatform movingPlatform = platformObj.GetComponent<MovingPlatform>();
            if (movingPlatform == null)
            {
                movingPlatform = Undo.AddComponent<MovingPlatform>(platformObj);
            }

            SerializedObject platformSO = new SerializedObject(movingPlatform);
            SerializedProperty switchesProp = platformSO.FindProperty("requiredSwitches");
            switchesProp.arraySize = 1;
            switchesProp.GetArrayElementAtIndex(0).objectReferenceValue = bridgeLever;
            platformSO.FindProperty("requireAll").boolValue = true;
            platformSO.FindProperty("pointA").objectReferenceValue = pointA;
            platformSO.FindProperty("pointB").objectReferenceValue = pointB;
            platformSO.FindProperty("moveSpeed").floatValue = 2.5f;
            platformSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform EnsureWaypoint(Transform parent, string waypointName, Vector3 worldPos)
        {
            Transform existing = parent.Find(waypointName);
            GameObject wpObj;

            if (existing == null)
            {
                wpObj = new GameObject(waypointName);
                Undo.RegisterCreatedObjectUndo(wpObj, $"Create {waypointName}");
                wpObj.transform.SetParent(parent, false);
            }
            else
            {
                wpObj = existing.gameObject;
                Undo.RecordObject(wpObj.transform, $"Update {waypointName}");
            }

            wpObj.transform.position = worldPos;
            return wpObj.transform;
        }

        private static void CreateExitDoor(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Activatable[] requiredSwitches,
            Sprite sprite)
        {
            GameObject doorObj = Milestone1TestSetup.CreateOrGetSquare(
                objectName,
                position,
                scale,
                new Color(0.45f, 0.25f, 0.22f, 1f),
                0,
                sprite);

            SpriteRenderer sr = doorObj.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = -1;
            }

            Milestone1TestSetup.EnsureBoxCollider2D(doorObj, sprite);
            BoxCollider2D box = doorObj.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
            }

            ExitDoor exitDoor = doorObj.GetComponent<ExitDoor>();
            if (exitDoor == null)
            {
                exitDoor = Undo.AddComponent<ExitDoor>(doorObj);
            }

            SerializedObject doorSO = new SerializedObject(exitDoor);
            SerializedProperty switchesProp = doorSO.FindProperty("requiredSwitches");
            switchesProp.arraySize = requiredSwitches.Length;
            for (int i = 0; i < requiredSwitches.Length; i++)
            {
                switchesProp.GetArrayElementAtIndex(i).objectReferenceValue = requiredSwitches[i];
            }

            doorSO.FindProperty("requireAll").boolValue = true;
            doorSO.FindProperty("doorRenderer").objectReferenceValue = sr;
            doorSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SetupPlayer(Vector3 spawnPosition, int groundLayer, Sprite sprite)
        {
            GameObject player = CreateSolidBox(
                "Player",
                spawnPosition,
                Vector3.one,
                new Color(0.25f, 0.85f, 1f, 1f),
                0,
                sprite);

            player.tag = PlayerTagName;

            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = 2;
            }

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

            Transform groundCheck = player.transform.Find("GroundCheck");
            if (groundCheck == null)
            {
                GameObject groundCheckObj = new GameObject("GroundCheck");
                Undo.RegisterCreatedObjectUndo(groundCheckObj, "Create GroundCheck");
                groundCheckObj.transform.SetParent(player.transform, false);
                groundCheck = groundCheckObj.transform;
            }

            groundCheck.localPosition = new Vector3(0f, -0.5f, 0f);

            SerializedObject controllerSO = new SerializedObject(controller);
            controllerSO.FindProperty("groundCheck").objectReferenceValue = groundCheck;
            controllerSO.FindProperty("groundLayer").intValue = 1 << groundLayer;
            controllerSO.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static GameObject SetupGhost(Vector3 startPosition, Sprite sprite)
        {
            GameObject ghost = Milestone1TestSetup.CreateOrGetSquare(
                "Ghost",
                startPosition,
                Vector3.one,
                new Color(0.55f, 0.45f, 1f, 0.45f),
                0,
                sprite);

            ghost.tag = GhostTagName;

            SpriteRenderer sr = ghost.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = 0;
            }

            Milestone1TestSetup.EnsureBoxCollider2D(ghost, sprite);
            BoxCollider2D box = ghost.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
            }

            Rigidbody2D rb = ghost.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = Undo.AddComponent<Rigidbody2D>(ghost);
            }

            rb.bodyType = RigidbodyType2D.Kinematic;

            Transform oldHead = ghost.transform.Find("GhostHeadPlatform");
            if (oldHead != null)
            {
                Undo.DestroyObjectImmediate(oldHead.gameObject);
            }

            return ghost;
        }

        private static void WireGhostTrail(GameObject player, GameObject ghost)
        {
            GhostTrail trail = player.GetComponent<GhostTrail>();
            if (trail == null)
            {
                trail = Undo.AddComponent<GhostTrail>(player);
            }

            SerializedObject trailSO = new SerializedObject(trail);
            trailSO.FindProperty("playerTransform").objectReferenceValue = player.transform;
            trailSO.FindProperty("playerSpriteRenderer").objectReferenceValue = player.GetComponent<SpriteRenderer>();
            trailSO.FindProperty("ghostObject").objectReferenceValue = ghost;
            trailSO.FindProperty("ghostSpriteRenderer").objectReferenceValue = ghost.GetComponent<SpriteRenderer>();
            trailSO.FindProperty("ghostRigidbody").objectReferenceValue = ghost.GetComponent<Rigidbody2D>();
            trailSO.FindProperty("delaySeconds").floatValue = 4.0f;
            trailSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupLevelReset(Transform playerTransform)
        {
            GameObject manager = GameObject.Find("LevelManager");
            if (manager == null)
            {
                manager = new GameObject("LevelManager");
                Undo.RegisterCreatedObjectUndo(manager, "Create LevelManager");
            }

            LevelReset levelReset = manager.GetComponent<LevelReset>();
            if (levelReset == null)
            {
                levelReset = Undo.AddComponent<LevelReset>(manager);
            }

            SerializedObject resetSO = new SerializedObject(levelReset);
            resetSO.FindProperty("playerTransform").objectReferenceValue = playerTransform;
            resetSO.FindProperty("fallDeathY").floatValue = -8f;
            resetSO.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
