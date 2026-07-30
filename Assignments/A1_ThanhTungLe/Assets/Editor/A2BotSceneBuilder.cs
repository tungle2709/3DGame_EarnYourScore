using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the Assignment 2 "Bot scene" from scratch so the whole setup is
// reproducible. Run it from the Tools menu.
public static class A2BotSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Bot scene.unity";
    private const string ArmaturePath = "Assets/StarterAssets/ThirdPersonController/Character/Models/Armature.fbx";
    private const string ControllerPath = "Assets/StarterAssets/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";
    private const string MinimapTexPath = "Assets/Camera/A2MinimapTex.renderTexture";
    private const string MaterialFolder = "Assets/Camera/A2Materials";

    private const float GroundHalfSize = 50f;
    private const string MinimapLayerName = "Minimap";

    // Icons on this layer are drawn only by the minimap camera, so they can be
    // made much larger than the bots without cluttering the gameplay cameras
    private static int s_MinimapLayer;

    [MenuItem("Tools/Assignment 2/Build Bot Scene")]
    public static void BuildScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        s_MinimapLayer = EnsureLayer(MinimapLayerName);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        SetupLighting();

        GameObject environment = new GameObject("Environment");
        BuildGround(environment.transform);
        BuildObstacles(environment.transform);

        Transform[] waypoints = BuildWaypoints();

        PatrolBot patrolBot = BuildPatrolBot(waypoints);
        WanderBot wanderBot = BuildWanderBot();
        wanderBot.seekTargetMarker = BuildSeekTargetMarker();

        NavMeshSurface surface = environment.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.layerMask = ~0;

        RenderTexture minimapTexture = CreateMinimapTexture();
        BuildMinimapCamera(minimapTexture);

        CinemachineCamera[] shots = BuildCinemachineCameras(patrolBot.transform, wanderBot.transform);
        BuildUi(minimapTexture, patrolBot, wanderBot);
        BuildSwitcher(shots);

        // The scene needs a path on disk before the baked NavMesh can be saved next to it
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);

        BakeNavMesh(surface);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        AddSceneToBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("A2BotSceneBuilder: built " + ScenePath);
    }

    private static void SetupLighting()
    {
        Light light = Object.FindAnyObjectByType<Light>();

        if (light != null)
        {
            light.transform.SetPositionAndRotation(new Vector3(0f, 20f, 0f), Quaternion.Euler(50f, -30f, 0f));
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
        }
    }

    private static void BuildGround(Transform parent)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(parent, false);
        ground.transform.localScale = new Vector3(GroundHalfSize / 5f, 1f, GroundHalfSize / 5f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("A2_Ground", new Color(0.32f, 0.44f, 0.30f));
        GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.ContributeGI);
    }

    private static void BuildObstacles(Transform parent)
    {
        GameObject root = new GameObject("Obstacles");
        root.transform.SetParent(parent, false);

        Material material = GetMaterial("A2_Obstacle", new Color(0.45f, 0.36f, 0.30f));

        // Blocks the bots have to path around, kept clear of both spawn points
        Vector3[] positions =
        {
            new Vector3(11f, 1.5f, 7f),
            new Vector3(-13f, 1.5f, -5f),
            new Vector3(5f, 1.5f, -14f),
            new Vector3(-7f, 1.5f, 13f),
            new Vector3(24f, 2f, -18f),
            new Vector3(-25f, 2f, 16f)
        };

        Vector3[] scales =
        {
            new Vector3(4f, 3f, 4f),
            new Vector3(6f, 3f, 3f),
            new Vector3(3f, 3f, 6f),
            new Vector3(4f, 3f, 4f),
            new Vector3(8f, 4f, 3f),
            new Vector3(3f, 4f, 8f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Obstacle_" + (i + 1);
            block.transform.SetParent(root.transform, false);
            block.transform.localPosition = positions[i];
            block.transform.localScale = scales[i];
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.ContributeGI);
        }
    }

    private static Transform[] BuildWaypoints()
    {
        GameObject root = new GameObject("Waypoints");

        // A rectangle around the outside of the arena
        Vector3[] positions =
        {
            new Vector3(-35f, 0f, -25f),
            new Vector3(-35f, 0f, 25f),
            new Vector3(35f, 0f, 25f),
            new Vector3(35f, 0f, -25f)
        };

        Transform[] waypoints = new Transform[positions.Length];
        Material material = GetMaterial("A2_Waypoint", new Color(0.15f, 0.75f, 0.95f));

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Waypoint_" + (i + 1);
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = positions[i] + new Vector3(0f, 0.05f, 0f);
            marker.transform.localScale = new Vector3(1.2f, 0.05f, 1.2f);
            marker.GetComponent<MeshRenderer>().sharedMaterial = material;

            // Markers are visual only, they must not block the agents or the bake
            Object.DestroyImmediate(marker.GetComponent<Collider>());

            waypoints[i] = marker.transform;
        }

        return waypoints;
    }

    private static PatrolBot BuildPatrolBot(Transform[] waypoints)
    {
        GameObject bot = CreateBotBody("Bot1_PatrolBot", new Vector3(-35f, 0f, -25f), new Color(0.20f, 0.55f, 0.95f));

        NavMeshAgent agent = bot.GetComponent<NavMeshAgent>();
        agent.speed = 3.5f;
        agent.angularSpeed = 720f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0.2f;

        PatrolBot patrol = bot.AddComponent<PatrolBot>();
        patrol.agent = agent;
        patrol.waypoints = waypoints;
        patrol.arriveDistance = 1f;
        patrol.waitSeconds = 5f;

        AddAnimatorDriver(bot, agent);

        return patrol;
    }

    private static WanderBot BuildWanderBot()
    {
        GameObject bot = CreateBotBody("Bot2_WanderBot", Vector3.zero, new Color(0.95f, 0.45f, 0.15f));

        NavMeshAgent agent = bot.GetComponent<NavMeshAgent>();
        agent.speed = 3f;
        agent.angularSpeed = 720f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0.2f;

        WanderBot wander = bot.AddComponent<WanderBot>();
        wander.agent = agent;
        wander.wanderStepRadius = 8f;
        wander.directionChangeInterval = 2f;
        wander.maxDistanceFromOrigin = 20f;
        wander.arriveDistance = 1.5f;

        AddAnimatorDriver(bot, agent);

        return wander;
    }

    private static GameObject CreateBotBody(string name, Vector3 position, Color tint)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ArmaturePath);

        GameObject bot;

        if (source != null)
        {
            bot = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(bot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }
        else
        {
            Debug.LogWarning("A2BotSceneBuilder: could not load " + ArmaturePath + ", falling back to a capsule");
            bot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(bot.GetComponent<Collider>());
        }

        bot.name = name;
        bot.transform.position = position;

        ApplyCharacterMaterials(bot);

        Animator animator = bot.GetComponent<Animator>();

        if (animator == null)
        {
            animator = bot.AddComponent<Animator>();
        }

        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        if (controller != null)
        {
            animator.runtimeAnimatorController = controller;
        }

        // The NavMeshAgent drives the movement, the animator only plays the walk cycle
        animator.applyRootMotion = false;

        NavMeshAgent agent = bot.AddComponent<NavMeshAgent>();
        agent.radius = 0.35f;
        agent.height = 1.8f;
        agent.baseOffset = 0f;
        agent.updateRotation = true;
        agent.updateUpAxis = true;

        // A coloured marker above the head so the two bots are easy to tell apart
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Marker";
        marker.transform.SetParent(bot.transform, false);
        marker.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        marker.transform.localScale = Vector3.one * 0.45f;
        marker.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("A2_Marker_" + name, tint);
        Object.DestroyImmediate(marker.GetComponent<Collider>());

        // Oversized disc so the bot is easy to pick out on the minimap
        CreateMinimapIcon(bot.transform, "A2_Icon_" + name, tint, 6f, 6f);

        return bot;
    }

    // Flat disc drawn only by the minimap camera
    private static GameObject CreateMinimapIcon(Transform parent, string materialName, Color color, float diameter, float height)
    {
        GameObject icon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        icon.name = "MinimapIcon";
        icon.transform.SetParent(parent, false);
        icon.transform.localPosition = new Vector3(0f, height, 0f);
        icon.transform.localScale = new Vector3(diameter, 0.02f, diameter);
        icon.layer = s_MinimapLayer;
        icon.GetComponent<MeshRenderer>().sharedMaterial = GetUnlitMaterial(materialName, color);
        Object.DestroyImmediate(icon.GetComponent<Collider>());

        return icon;
    }

    // Shows the random point the seek state picked, both in the world and on the minimap
    private static GameObject BuildSeekTargetMarker()
    {
        Color color = new Color(0.95f, 0.15f, 0.45f);

        GameObject root = new GameObject("SeekTargetMarker");

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        pole.transform.localScale = new Vector3(0.25f, 2.5f, 0.25f);
        pole.GetComponent<MeshRenderer>().sharedMaterial = GetUnlitMaterial("A2_SeekTarget", color);
        Object.DestroyImmediate(pole.GetComponent<Collider>());

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Ring";
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        ring.transform.localScale = new Vector3(2.5f, 0.03f, 2.5f);
        ring.GetComponent<MeshRenderer>().sharedMaterial = GetUnlitMaterial("A2_SeekTarget", color);
        Object.DestroyImmediate(ring.GetComponent<Collider>());

        CreateMinimapIcon(root.transform, "A2_Icon_SeekTarget", color, 5f, 6f);

        root.SetActive(false);

        return root;
    }

    // The raw Armature model comes in with the URP default material, so pull the
    // proper Starter Assets character materials across
    private static void ApplyCharacterMaterials(GameObject bot)
    {
        SkinnedMeshRenderer renderer = bot.GetComponentInChildren<SkinnedMeshRenderer>();

        if (renderer == null)
        {
            return;
        }

        string[] paths =
        {
            "Assets/StarterAssets/ThirdPersonController/Character/Materials/M_Armature_Body.mat",
            "Assets/StarterAssets/ThirdPersonController/Character/Materials/M_Armature_Arms.mat",
            "Assets/StarterAssets/ThirdPersonController/Character/Materials/M_Armature_Legs.mat"
        };

        Material[] current = renderer.sharedMaterials;
        Material[] updated = new Material[current.Length];
        bool changed = false;

        for (int i = 0; i < updated.Length; i++)
        {
            Material replacement = i < paths.Length
                ? AssetDatabase.LoadAssetAtPath<Material>(paths[i])
                : null;

            if (replacement != null)
            {
                updated[i] = replacement;
                changed = true;
            }
            else
            {
                updated[i] = current[i];
            }
        }

        if (changed)
        {
            renderer.sharedMaterials = updated;
        }
    }

    private static void AddAnimatorDriver(GameObject bot, NavMeshAgent agent)
    {
        BotAnimatorDriver driver = bot.AddComponent<BotAnimatorDriver>();
        driver.agent = agent;
        driver.animator = bot.GetComponent<Animator>();
    }

    private static CinemachineCamera[] BuildCinemachineCameras(Transform patrolBot, Transform wanderBot)
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        if (mainCamera.GetComponent<CinemachineBrain>() == null)
        {
            mainCamera.gameObject.AddComponent<CinemachineBrain>();
        }

        mainCamera.transform.SetPositionAndRotation(new Vector3(0f, 60f, 0f), Quaternion.Euler(90f, 0f, 0f));

        // The oversized minimap icons should never appear in the gameplay view
        mainCamera.cullingMask &= ~(1 << s_MinimapLayer);

        GameObject root = new GameObject("Cinemachine Cameras");

        CinemachineCamera patrolShot = CreateFollowCamera("CM_Bot1_Patrol", root.transform, patrolBot);
        CinemachineCamera wanderShot = CreateFollowCamera("CM_Bot2_Wander", root.transform, wanderBot);
        CinemachineCamera overheadShot = CreateOverheadCamera("CM_Overhead", root.transform);

        return new[] { patrolShot, wanderShot, overheadShot };
    }

    private static CinemachineCamera CreateFollowCamera(string name, Transform parent, Transform target)
    {
        GameObject shotObject = new GameObject(name);
        shotObject.transform.SetParent(parent, false);

        CinemachineCamera shot = shotObject.AddComponent<CinemachineCamera>();
        shot.Follow = target;
        shot.LookAt = target;
        shot.Lens.FieldOfView = 55f;

        CinemachineFollow follow = shotObject.AddComponent<CinemachineFollow>();
        follow.FollowOffset = new Vector3(0f, 3.5f, -6.5f);

        CinemachineRotationComposer composer = shotObject.AddComponent<CinemachineRotationComposer>();

        // Aim at the chest rather than the feet
        composer.TargetOffset = new Vector3(0f, 1.4f, 0f);

        return shot;
    }

    private static CinemachineCamera CreateOverheadCamera(string name, Transform parent)
    {
        GameObject shotObject = new GameObject(name);
        shotObject.transform.SetParent(parent, false);
        shotObject.transform.SetPositionAndRotation(new Vector3(0f, 70f, -18f), Quaternion.Euler(70f, 0f, 0f));

        CinemachineCamera shot = shotObject.AddComponent<CinemachineCamera>();
        shot.Lens.FieldOfView = 60f;

        return shot;
    }

    private static RenderTexture CreateMinimapTexture()
    {
        RenderTexture existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapTexPath);

        if (existing != null)
        {
            return existing;
        }

        RenderTexture texture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
        {
            name = "A2MinimapTex"
        };

        Directory.CreateDirectory(Path.GetDirectoryName(MinimapTexPath));
        AssetDatabase.CreateAsset(texture, MinimapTexPath);
        AssetDatabase.SaveAssets();

        return texture;
    }

    private static void BuildMinimapCamera(RenderTexture texture)
    {
        GameObject cameraObject = new GameObject("MinimapCamera");
        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 80f, 0f), Quaternion.Euler(90f, 0f, 0f));

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;

        // Tight enough to still frame every waypoint at x = +/-35
        camera.orthographicSize = 38f;
        camera.cullingMask = ~0;
        camera.targetTexture = texture;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.10f, 0.12f);
        camera.depth = -5;
    }

    private static void BuildUi(RenderTexture minimapTexture, PatrolBot patrolBot, WanderBot wanderBot)
    {
        GameObject canvasObject = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Minimap in the top right corner
        GameObject minimapObject = new GameObject("Minimap", typeof(RawImage));
        minimapObject.transform.SetParent(canvasObject.transform, false);

        RawImage minimap = minimapObject.GetComponent<RawImage>();
        minimap.texture = minimapTexture;

        RectTransform minimapRect = minimapObject.GetComponent<RectTransform>();
        minimapRect.anchorMin = new Vector2(1f, 1f);
        minimapRect.anchorMax = new Vector2(1f, 1f);
        minimapRect.pivot = new Vector2(1f, 1f);
        minimapRect.anchoredPosition = new Vector2(-20f, -20f);
        minimapRect.sizeDelta = new Vector2(380f, 380f);

        // State readout in the top left corner
        GameObject labelObject = new GameObject("State Label", typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(canvasObject.transform, false);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.fontSize = 26f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.text = "SPACE - switch camera";

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(24f, -20f);
        labelRect.sizeDelta = new Vector2(620f, 320f);

        BotStateHud hud = canvasObject.AddComponent<BotStateHud>();
        hud.patrolBot = patrolBot;
        hud.wanderBot = wanderBot;
        hud.label = label;
    }

    private static void BuildSwitcher(CinemachineCamera[] shots)
    {
        GameObject switcherObject = new GameObject("Camera Switcher");
        CinemachineCameraSwitcher switcher = switcherObject.AddComponent<CinemachineCameraSwitcher>();
        switcher.cameras = shots;
    }

    private static void BakeNavMesh(NavMeshSurface surface)
    {
        surface.BuildNavMesh();

        if (surface.navMeshData == null)
        {
            Debug.LogError("A2BotSceneBuilder: NavMesh bake produced no data");
            return;
        }

        string folder = Path.GetDirectoryName(ScenePath) + "/" + Path.GetFileNameWithoutExtension(ScenePath);
        Directory.CreateDirectory(folder);

        string dataPath = folder + "/NavMesh-Environment.asset";

        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(dataPath) != null)
        {
            AssetDatabase.DeleteAsset(dataPath);
        }

        AssetDatabase.CreateAsset(surface.navMeshData, dataPath);
        EditorUtility.SetDirty(surface);
        AssetDatabase.SaveAssets();
    }

    private static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        foreach (EditorBuildSettingsScene entry in scenes)
        {
            if (entry.path == ScenePath)
            {
                entry.enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Adds a user layer if the project does not already have one by this name
    private static int EnsureLayer(string name)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");

        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("A2BotSceneBuilder: could not open TagManager, minimap icons will use the default layer");
            return 0;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 0; i < layers.arraySize; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == name)
            {
                return i;
            }
        }

        // Indices below 8 are reserved by Unity
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);

            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = name;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return i;
            }
        }

        Debug.LogWarning("A2BotSceneBuilder: no free user layer for " + name);
        return 0;
    }

    private static Material GetMaterial(string name, Color color)
    {
        return GetMaterial(name, color, "Universal Render Pipeline/Lit", "Standard");
    }

    // Unlit keeps the map icons a flat readable colour whatever the lighting does
    private static Material GetUnlitMaterial(string name, Color color)
    {
        return GetMaterial(name, color, "Universal Render Pipeline/Unlit", "Unlit/Color");
    }

    private static Material GetMaterial(string name, Color color, string shaderName, string fallbackShaderName)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing != null)
        {
            ApplyColor(existing, color);
            return existing;
        }

        Shader shader = Shader.Find(shaderName);

        if (shader == null)
        {
            shader = Shader.Find(fallbackShaderName);
        }

        Material material = new Material(shader);
        ApplyColor(material, color);

        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.CreateAsset(material, path);

        return material;
    }

    // URP shaders use _BaseColor, the built in ones use _Color
    private static void ApplyColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
    }
}
