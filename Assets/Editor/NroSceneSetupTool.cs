using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NroSceneSetupTool
{
    static NroSceneSetupTool()
    {
        EditorApplication.delayCall += AutoSetupIfNeeded;
    }

    private static void AutoSetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.name != "SampleScene")
            return;

        if (GameObject.Find("idle_0_0") != null && Object.FindAnyObjectByType<PlayerController2D>() == null)
        {
            SetupSceneObjects();
            return;
        }

        if (GameObject.Find("Map0_Full") != null)
        {
            bool changed = false;
            if (Object.FindAnyObjectByType<BossGinyu2D>() == null)
            {
                SetupBoss();
                changed = true;
            }
            if (SetupExtraMobs())
                changed = true;

            if (changed)
            {
                if (activeScene.IsValid())
                    EditorSceneManager.MarkSceneDirty(activeScene);
            }
        }
    }

    [MenuItem("NRO/Setup Scene Objects in Hierarchy")]
    public static void SetupSceneObjects()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Hãy bấm Stop trước khi chạy Setup Scene Objects.");
            return;
        }

        SetupMap();
        GameObject playerObj = SetupPlayer();
        SetupCamera(playerObj);
        SetupHud(playerObj);
        SetupMobs();
        SetupBoss();

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid())
            EditorSceneManager.MarkSceneDirty(activeScene);

        Debug.Log("Đã đưa toàn bộ Player, Mobs, Boss Ginyu, CameraFollow và Map Colliders ra Hierarchy để bạn chỉnh trực tiếp!");
    }

    private static void SetupMap()
    {
        GameObject mapObj = GameObject.Find("Map0_Full");
        if (mapObj == null)
            return;

        SpriteRenderer mapSr = mapObj.GetComponent<SpriteRenderer>();
        if (mapSr != null)
            mapSr.sortingOrder = -10;

        MapColliderFromCsv mapCollider = mapObj.GetComponent<MapColliderFromCsv>();
        if (mapCollider == null)
            mapCollider = mapObj.AddComponent<MapColliderFromCsv>();

        mapCollider.enabled = true;
        if (mapObj.transform.Find("GeneratedColliders") == null)
            mapCollider.BuildColliders();
    }

    private static GameObject SetupPlayer()
    {
        PlayerController2D existing = Object.FindAnyObjectByType<PlayerController2D>();
        if (existing != null)
        {
            SpriteRenderer existingSr = existing.GetComponent<SpriteRenderer>();
            Sprite refreshed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/NROPlayer/idle_0.png");
            if (existingSr != null && refreshed != null)
                existingSr.sprite = refreshed;
            return existing.gameObject;
        }

        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null)
            playerObj = GameObject.Find("idle_0_0");

        if (playerObj == null)
            playerObj = new GameObject("Player");
        else
            playerObj.name = "Player";

        playerObj.transform.position = new Vector3(-9f, -5.6f, 0f);
        playerObj.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

        SpriteRenderer sr = playerObj.GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = playerObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        Sprite idlePreview = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/NROPlayer/idle_0.png");
        if (idlePreview == null)
            idlePreview = SpriteLoader2D.LoadSprite("NROPlayer/idle_0", 68f, new Vector2(0.5f, 6f / 64f), false);
        if (idlePreview != null)
            sr.sprite = idlePreview;

        CapsuleCollider2D capsule = playerObj.GetComponent<CapsuleCollider2D>();
        if (capsule == null)
        {
            capsule = playerObj.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.30f, 0.50f);
            capsule.offset = new Vector2(0f, 0.25f);
        }

        Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = playerObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        playerObj.AddComponent<PlayerController2D>();
        return playerObj;
    }

    private static void SetupCamera(GameObject playerObj)
    {
        Camera cam = Camera.main;
        if (cam == null)
            cam = Object.FindAnyObjectByType<Camera>();
        if (cam == null)
            return;

        if (cam.clearFlags == CameraClearFlags.Nothing)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.72f, 0.96f, 1f);
        }

        CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cam.gameObject.AddComponent<CameraFollow2D>();

        SerializedObject so = new SerializedObject(follow);
        if (playerObj != null)
            so.FindProperty("target").objectReferenceValue = playerObj.transform;

        GameObject mapObj = GameObject.Find("Map0_Full");
        if (mapObj != null && mapObj.TryGetComponent(out SpriteRenderer mapSr))
            so.FindProperty("mapBoundsSource").objectReferenceValue = mapSr;
        so.ApplyModifiedProperties();
    }

    private static void SetupHud(GameObject playerObj)
    {
        GameObject hudObj = GameObject.Find("PlayerStatusHUD");
        if (hudObj == null)
            hudObj = new GameObject("PlayerStatusHUD");
        else if (hudObj.CompareTag("MainCamera"))
            hudObj.tag = "Untagged";

        PlayerStatusHUD2D hud = hudObj.GetComponent<PlayerStatusHUD2D>();
        if (hud == null)
            hud = hudObj.AddComponent<PlayerStatusHUD2D>();

        if (playerObj != null)
        {
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("playerName").stringValue = "Songoku";
            so.FindProperty("playerHealth").objectReferenceValue = playerObj.GetComponent<PlayerHealth2D>();
            so.FindProperty("playerStats").objectReferenceValue = playerObj.GetComponent<PlayerStats2D>();
            so.ApplyModifiedProperties();
        }
    }

    private static void SetupMobs()
    {
        if (Object.FindAnyObjectByType<MobController2D>() != null)
        {
            SetupExtraMobs();
            return;
        }

        GameObject mobsRoot = GameObject.Find("Mobs");
        if (mobsRoot == null)
            mobsRoot = new GameObject("Mobs");

        CreateMob(mobsRoot.transform, "Mob_MocNhan", MobController2D.MobType.MocNhan, new Vector3(-13.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_CloudMan_1", MobController2D.MobType.CloudMan, new Vector3(-4.5f, -3.6f, 0f));
        CreateMob(mobsRoot.transform, "Mob_KhungLong_1", MobController2D.MobType.KhungLong, new Vector3(-1.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_KhungLong_2", MobController2D.MobType.KhungLong, new Vector3(3.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_ZakoAlien_1", MobController2D.MobType.ZakoAlien, new Vector3(6.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_CloudMan_2", MobController2D.MobType.CloudMan, new Vector3(8.5f, -3.6f, 0f));
        CreateMob(mobsRoot.transform, "Mob_LonLoi_1", MobController2D.MobType.LonLoi, new Vector3(9.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_LonLoi_2", MobController2D.MobType.LonLoi, new Vector3(14.5f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_CloudMan_3", MobController2D.MobType.CloudMan, new Vector3(16.0f, -3.6f, 0f));
        CreateMob(mobsRoot.transform, "Mob_ZakoAlien_2", MobController2D.MobType.ZakoAlien, new Vector3(16.8f, -6.2f, 0f));
        CreateMob(mobsRoot.transform, "Mob_QuyDat_1", MobController2D.MobType.QuyDat, new Vector3(19.5f, -6.2f, 0f));
    }

    private static bool SetupExtraMobs()
    {
        GameObject mobsRoot = GameObject.Find("Mobs");
        if (mobsRoot == null)
            mobsRoot = new GameObject("Mobs");

        bool created = false;
        created |= EnsureMobExists(mobsRoot.transform, "Mob_ZakoAlien_1", MobController2D.MobType.ZakoAlien, new Vector3(6.5f, -6.2f, 0f));
        created |= EnsureMobExists(mobsRoot.transform, "Mob_ZakoAlien_2", MobController2D.MobType.ZakoAlien, new Vector3(16.8f, -6.2f, 0f));
        created |= EnsureMobExists(mobsRoot.transform, "Mob_CloudMan_1", MobController2D.MobType.CloudMan, new Vector3(-4.5f, -3.6f, 0f));
        created |= EnsureMobExists(mobsRoot.transform, "Mob_CloudMan_2", MobController2D.MobType.CloudMan, new Vector3(8.5f, -3.6f, 0f));
        created |= EnsureMobExists(mobsRoot.transform, "Mob_CloudMan_3", MobController2D.MobType.CloudMan, new Vector3(16.0f, -3.6f, 0f));
        return created;
    }

    private static bool EnsureMobExists(Transform parent, string objName, MobController2D.MobType type, Vector3 position)
    {
        if (GameObject.Find(objName) != null)
            return false;
        CreateMob(parent, objName, type, position);
        return true;
    }

    private static void CreateMob(Transform parent, string objName, MobController2D.MobType type, Vector3 position)
    {
        GameObject mobObj = new GameObject(objName);
        mobObj.transform.SetParent(parent, false);
        mobObj.transform.position = position;
        mobObj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

        mobObj.AddComponent<SpriteRenderer>();
        BoxCollider2D box = mobObj.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.9f, 1.05f);
        box.offset = new Vector2(0f, 0.52f);
        box.isTrigger = true;

        MobController2D mob = mobObj.AddComponent<MobController2D>();
        mob.Configure(type);
        EditorUtility.SetDirty(mob);
        EditorUtility.SetDirty(mobObj);
    }

    private static void SetupBoss()
    {
        if (Object.FindAnyObjectByType<BossGinyu2D>() != null)
            return;

        GameObject mobsRoot = GameObject.Find("Mobs");
        if (mobsRoot == null)
            mobsRoot = new GameObject("Mobs");

        float spawnX = 23.5f;
        float spawnY = -6.2f;
        GameObject mapObj = GameObject.Find("Map0_Full");
        if (mapObj != null && mapObj.TryGetComponent(out SpriteRenderer mapSr))
            spawnX = mapSr.bounds.max.x - 2.3f;

        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(spawnX, spawnY + 4f), Vector2.down, 16f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            spawnY = hit.point.y + 0.02f;
            break;
        }

        GameObject bossObj = new GameObject("Boss_Ginyu");
        bossObj.transform.SetParent(mobsRoot.transform, true);
        bossObj.transform.position = new Vector3(spawnX, spawnY, 0f);
        bossObj.transform.localScale = new Vector3(2.2f, 2.2f, 1f);

        SpriteRenderer sr = bossObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.flipX = true;
        Sprite preview = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Bosses/Ginyu/idle_0.png");
        if (preview == null)
            preview = SpriteLoader2D.LoadSprite("Bosses/Ginyu/idle_0", 64f, new Vector2(0.5f, 8f / 64f), false);
        if (preview != null)
            sr.sprite = preview;

        BoxCollider2D box = bossObj.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.46f, 0.68f);
        box.offset = new Vector2(0f, 0.34f);
        box.isTrigger = true;

        BossGinyu2D boss = bossObj.AddComponent<BossGinyu2D>();
        boss.RefreshPreviewSprite();
        EditorUtility.SetDirty(boss);
        EditorUtility.SetDirty(bossObj);
    }
}
