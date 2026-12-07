using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class NroLevel2SetupTool
{
    private const string Level2ScenePath = "Assets/Scenes/Level_02.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string Map2SpritePath = "Assets/Map/Map2_Full.png";
    private const string Map2CsvPath = "Assets/Resources/MapData/Map2_Tiles.csv";
    private const string Map2ProfilePath = "Assets/Resources/MapData/MapProfile_2.asset";

    [MenuItem("NRO/Build or Rebuild Level 02 Scene")]
    public static void BuildLevel02Scene()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Hãy Stop Play Mode trước khi tạo Level_02.");
            return;
        }

        // Ensure crisp pixel-art imports for Map2_Full and new Resources sprites
        AssetDatabase.ImportAsset(Map2SpritePath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(Map2CsvPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        MapProfile profile = EnsureMapProfile2();

        // Save current scene if dirty before switching
        Scene prevScene = SceneManager.GetActiveScene();
        if (prevScene.IsValid() && prevScene.isDirty)
            EditorSceneManager.SaveScene(prevScene);

        Scene level2 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Global Light 2D (URP 2D)
        GameObject lightObj = new GameObject("Global Light 2D");
        Light2D globalLight = lightObj.AddComponent<Light2D>();
        globalLight.lightType = Light2D.LightType.Global;
        globalLight.intensity = 1f;
        globalLight.color = Color.white;

        // 2. Map2_Full + MapColliderFromCsv
        GameObject mapObj = new GameObject("Map2_Full");
        mapObj.transform.position = Vector3.zero;
        SpriteRenderer mapSr = mapObj.AddComponent<SpriteRenderer>();
        mapSr.sortingOrder = -10;
        Sprite mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Map2SpritePath);
        if (mapSprite != null)
            mapSr.sprite = mapSprite;

        MapColliderFromCsv mapCollider = mapObj.AddComponent<MapColliderFromCsv>();
        SerializedObject mapSo = new SerializedObject(mapCollider);
        mapSo.FindProperty("mapProfile").objectReferenceValue = profile;
        mapSo.FindProperty("mapId").stringValue = "2";
        mapSo.FindProperty("tilesCsv").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(Map2CsvPath);
        mapSo.FindProperty("stripBorderWalls").boolValue = false;
        mapSo.FindProperty("createBoundaryWalls").boolValue = true;
        SerializedProperty nonSolidProp = mapSo.FindProperty("nonSolidTileIds");
        nonSolidProp.arraySize = 1;
        nonSolidProp.GetArrayElementAtIndex(0).intValue = 0;
        mapSo.ApplyModifiedProperties();
        mapCollider.BuildColliders();

        // 3. One-Way Floating Gravity Platforms (aligned to Map2_Full.png!)
        GameObject platformsRoot = new GameObject("FloatingPlatforms");
        CreateOneWayPlatform(platformsRoot.transform, "Plat_1", new Vector2(-15.5f, -3.15f), new Vector2(3.0f, 0.5f));
        CreateOneWayPlatform(platformsRoot.transform, "Plat_2", new Vector2(-11.25f, -2.05f), new Vector2(3.5f, 0.5f));
        CreateOneWayPlatform(platformsRoot.transform, "Plat_3", new Vector2(-6.75f, -3.15f), new Vector2(3.5f, 0.5f));
        CreateOneWayPlatform(platformsRoot.transform, "Plat_4", new Vector2(-2.6f, -3.55f), new Vector2(2.8f, 0.5f));

        // 4. Spike Pit Hazard under the rope bridge
        GameObject spikeObj = new GameObject("SpikePitHazard");
        spikeObj.transform.position = new Vector3(-9.0f, -7.75f, 0f);
        BoxCollider2D spikeCol = spikeObj.AddComponent<BoxCollider2D>();
        spikeCol.size = new Vector2(11.6f, 0.7f);
        spikeCol.isTrigger = true;
        SpikePitHazard2D spikeHazard = spikeObj.AddComponent<SpikePitHazard2D>();
        spikeHazard.Configure(new Vector3(-16.0f, -4.5f, 0f));

        // 5. Falling Rock Spawner (canyon + approach, with clear 1.25s warning telegraph)
        GameObject rockSpawnerObj = new GameObject("FallingRockSpawner");
        rockSpawnerObj.AddComponent<FallingRockSpawner2D>();

        // 6. Checkpoint on middle pedestal (X=+3.0, Y=-3.0)
        GameObject checkpointObj = new GameObject("Checkpoint_Flag");
        checkpointObj.transform.position = new Vector3(3.0f, -3.0f, 0f);
        SpriteRenderer cpSr = checkpointObj.AddComponent<SpriteRenderer>();
        cpSr.sortingOrder = 4;
        Sprite cpPreview = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Props/flag_inactive.png");
        if (cpPreview != null)
            cpSr.sprite = cpPreview;
        checkpointObj.AddComponent<Checkpoint2D>();

        // 7. Player at start cliff (X=-23.5, Y=-3.9)
        GameObject playerObj = CreatePlayer(new Vector3(-23.5f, -3.9f, 0f));

        // 8. Main Camera with CameraFollow2D clamped to Map2_Full
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(-17.3f, -3.35f, -10f);
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.95f, 0.76f, 0.58f, 1f);
        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();

        CameraFollow2D follow = camObj.AddComponent<CameraFollow2D>();
        SerializedObject camSo = new SerializedObject(follow);
        camSo.FindProperty("target").objectReferenceValue = playerObj.transform;
        camSo.FindProperty("mapBoundsSource").objectReferenceValue = mapSr;
        camSo.ApplyModifiedProperties();

        // 9. HUD
        GameObject hudObj = new GameObject("PlayerStatusHUD");
        PlayerStatusHUD2D hud = hudObj.AddComponent<PlayerStatusHUD2D>();
        SerializedObject hudSo = new SerializedObject(hud);
        hudSo.FindProperty("playerName").stringValue = "Songoku";
        hudSo.FindProperty("playerHealth").objectReferenceValue = playerObj.GetComponent<PlayerHealth2D>();
        hudSo.FindProperty("playerStats").objectReferenceValue = playerObj.GetComponent<PlayerStats2D>();
        hudSo.ApplyModifiedProperties();

        // 10. Level 2 Distinct Enemies (Melee Chargers + Ranged Blasters)
        GameObject mobsRoot = new GameObject("Mobs");
        CreateSoldier(mobsRoot.transform, "Soldier_Melee_Start", GravitySoldier2D.SoldierRole.MeleeCharger,
            new Vector3(-19.0f, -3.95f, 0f), -24.5f, -17.3f);
        CreateSoldier(mobsRoot.transform, "Soldier_Ranged_Plat2", GravitySoldier2D.SoldierRole.RangedBlaster,
            new Vector3(-11.2f, -1.78f, 0f), -12.7f, -9.8f);
        CreateSoldier(mobsRoot.transform, "Soldier_Ranged_Plat3", GravitySoldier2D.SoldierRole.RangedBlaster,
            new Vector3(-6.7f, -2.88f, 0f), -8.2f, -5.3f);
        CreateSoldier(mobsRoot.transform, "Soldier_Melee_BridgeExit", GravitySoldier2D.SoldierRole.MeleeCharger,
            new Vector3(0.5f, -3.95f, 0f), -0.8f, 1.8f);
        CreateSoldier(mobsRoot.transform, "Soldier_Melee_Plateau", GravitySoldier2D.SoldierRole.MeleeCharger,
            new Vector3(5.6f, -3.95f, 0f), 4.2f, 10.2f);
        CreateSoldier(mobsRoot.transform, "Soldier_Ranged_FortressGuard", GravitySoldier2D.SoldierRole.RangedBlaster,
            new Vector3(8.9f, -3.95f, 0f), 7.0f, 10.2f);

        // 11. Boss Dodoria inside Fortress Arena
        GameObject dodoriaObj = new GameObject("Boss_Dodoria");
        dodoriaObj.transform.SetParent(mobsRoot.transform, true);
        dodoriaObj.transform.position = new Vector3(21.2f, -3.98f, 0f);
        dodoriaObj.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        SpriteRenderer dSr = dodoriaObj.AddComponent<SpriteRenderer>();
        dSr.sortingOrder = 5;
        dSr.flipX = true;
        Sprite dPreview = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Bosses/Dodoria/Generated/idle_0.png");
        if (dPreview != null)
            dSr.sprite = dPreview;
        Animator dAnimator = dodoriaObj.AddComponent<Animator>();
        dAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/Dodoria/Dodoria.controller");
        DodoriaBoss2D dodoria = dodoriaObj.AddComponent<DodoriaBoss2D>();
        dodoria.ConfigureArena(11.8f, 23.4f, -4.0f);
        dodoria.RefreshPreviewSprite();

        // 12. Portal to Level 3 (locked until Dodoria defeated)
        GameObject portalObj = new GameObject("Portal_To_Level03");
        portalObj.transform.position = new Vector3(22.8f, -3.98f, 0f);
        LevelPortal2D portal = portalObj.AddComponent<LevelPortal2D>();
        portal.Configure(LevelPortal2D.PortalMode.ShowNextLevelPlaceholder, "", "Cổng sang Màn 3", true);

        // 13. Level 2 Manager
        GameObject mgrObj = new GameObject("Level2Manager");
        Level2Manager2D mgr = mgrObj.AddComponent<Level2Manager2D>();
        SerializedObject mgrSo = new SerializedObject(mgr);
        mgrSo.FindProperty("dodoriaBoss").objectReferenceValue = dodoria;
        mgrSo.FindProperty("nextLevelPortal").objectReferenceValue = portal;
        mgrSo.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(level2, Level2ScenePath);
        EnsureBuildSettingsScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Đã tạo hoàn chỉnh scene Màn 2 tại Assets/Scenes/Level_02.unity và cập nhật Build Settings!");
    }

    private static MapProfile EnsureMapProfile2()
    {
        MapProfile profile = AssetDatabase.LoadAssetAtPath<MapProfile>(Map2ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<MapProfile>();
            AssetDatabase.CreateAsset(profile, Map2ProfilePath);
        }

        profile.mapId = "2";
        profile.mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Map2SpritePath);
        profile.tilesCsv = AssetDatabase.LoadAssetAtPath<TextAsset>(Map2CsvPath);
        profile.stripBorderWalls = false;
        profile.nonSolidTileIds = new[] { 0 };
        profile.groundOffsetY = 0f;
        EditorUtility.SetDirty(profile);
        return profile;
    }

    private static void CreateOneWayPlatform(Transform parent, string name, Vector2 center, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = new Vector3(center.x, center.y, 0f);
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = size;
        box.usedByEffector = true;
        PlatformEffector2D effector = obj.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;
        effector.useColliderMask = true;
    }

    private static GameObject CreatePlayer(Vector3 spawnPos)
    {
        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = spawnPos;
        playerObj.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

        SpriteRenderer sr = playerObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        Sprite idlePreview = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/NROPlayer/idle_0.png");
        if (idlePreview != null)
            sr.sprite = idlePreview;

        CapsuleCollider2D capsule = playerObj.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.30f, 0.50f);
        capsule.offset = new Vector2(0f, 0.25f);

        Rigidbody2D rb = playerObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.6f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        playerObj.AddComponent<PlayerController2D>();
        return playerObj;
    }

    private static void CreateSoldier(Transform parent, string name, GravitySoldier2D.SoldierRole role,
        Vector3 position, float minX, float maxX)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        string folder = role == GravitySoldier2D.SoldierRole.MeleeCharger ? "RedTrooper" : "EliteSoldier";
        Sprite preview = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/Mobs/{folder}/Frames/idle_0.png");
        if (preview != null)
            sr.sprite = preview;

        GravitySoldier2D soldier = obj.AddComponent<GravitySoldier2D>();
        soldier.Configure(role, minX, maxX);
    }

    private static void EnsureBuildSettingsScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        if (System.IO.File.Exists(SampleScenePath))
            scenes.Add(new EditorBuildSettingsScene(SampleScenePath, true));
        if (System.IO.File.Exists(Level2ScenePath))
            scenes.Add(new EditorBuildSettingsScene(Level2ScenePath, true));

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != SampleScenePath && existing.path != Level2ScenePath)
                scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
