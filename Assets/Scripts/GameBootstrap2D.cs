using UnityEngine;
using UnityEngine.SceneManagement;

public class GameBootstrap2D : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeGame()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameProgress2D.InitializeForScene(activeScene.name);

        EnsureMapColliders();

        bool isLevel1 = IsLevel1Scene(activeScene);
        EnsurePlayer(isLevel1);
        EnsureHud();

        if (isLevel1)
        {
            EnsureMobs();
            EnsureBoss();
        }
    }

    private static bool IsLevel1Scene(Scene scene)
    {
        if (Object.FindAnyObjectByType<Level2Manager2D>() != null)
            return false;

        MapColliderFromCsv mapCollider = MapSceneHelper2D.FindActiveMapCollider();
        if (mapCollider != null)
            return mapCollider.gameObject.name == "Map0_Full";

        return scene.name == "SampleScene" || GameObject.Find("Map0_Full") != null;
    }

    private static void EnsureMapColliders()
    {
        MapColliderFromCsv mapCollider = MapSceneHelper2D.FindActiveMapCollider();
        GameObject mapObj = mapCollider != null ? mapCollider.gameObject : GameObject.Find("Map0_Full");
        if (mapObj == null)
            return;

        SpriteRenderer mapSr = mapObj.GetComponent<SpriteRenderer>();
        if (mapSr != null)
            mapSr.sortingOrder = -10;

        if (mapCollider == null)
            mapCollider = mapObj.AddComponent<MapColliderFromCsv>();

        mapCollider.enabled = true;
        if (mapObj.transform.Find("GeneratedColliders") == null)
            mapCollider.BuildColliders();
    }

    private static void EnsurePlayer(bool isLevel1)
    {
        PlayerController2D existing = FindAnyObjectByType<PlayerController2D>();
        if (existing != null)
            return;

        if (!isLevel1)
            return;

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

        CameraFollow2D follow = FindAnyObjectByType<CameraFollow2D>();
        if (follow != null)
            follow.ResolveTarget();
    }

    private static void EnsureHud()
    {
        GameObject hudObj = GameObject.Find("PlayerStatusHUD");
        if (hudObj != null && hudObj.CompareTag("MainCamera"))
            hudObj.tag = "Untagged";

        if (FindAnyObjectByType<PlayerStatusHUD2D>() == null)
        {
            if (hudObj == null)
                hudObj = new GameObject("PlayerStatusHUD");
            hudObj.AddComponent<PlayerStatusHUD2D>();
        }
    }

    private static void EnsureMobs()
    {
        GameObject mobsRoot = GameObject.Find("Mobs");
        Transform parent = mobsRoot != null ? mobsRoot.transform : null;

        // Ensure iconic NRO ground + aerial mobs exist even if older scene only saved initial mobs
        EnsureMob(parent, "Mob_MocNhan", MobController2D.MobType.MocNhan, new Vector3(-13.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_CloudMan_1", MobController2D.MobType.CloudMan, new Vector3(-4.5f, -3.5f, 0f));
        EnsureMob(parent, "Mob_KhungLong_1", MobController2D.MobType.KhungLong, new Vector3(-1.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_KhungLong_2", MobController2D.MobType.KhungLong, new Vector3(3.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_ZakoAlien_1", MobController2D.MobType.ZakoAlien, new Vector3(6.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_CloudMan_2", MobController2D.MobType.CloudMan, new Vector3(8.5f, -3.5f, 0f));
        EnsureMob(parent, "Mob_LonLoi_1", MobController2D.MobType.LonLoi, new Vector3(9.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_LonLoi_2", MobController2D.MobType.LonLoi, new Vector3(14.5f, -5.2f, 0f));
        EnsureMob(parent, "Mob_CloudMan_3", MobController2D.MobType.CloudMan, new Vector3(16.0f, -3.5f, 0f));
        EnsureMob(parent, "Mob_ZakoAlien_2", MobController2D.MobType.ZakoAlien, new Vector3(16.8f, -5.2f, 0f));
        EnsureMob(parent, "Mob_QuyDat_1", MobController2D.MobType.QuyDat, new Vector3(19.5f, -5.2f, 0f));
    }

    private static void EnsureMob(Transform parent, string objName, MobController2D.MobType type, Vector3 position)
    {
        if (GameObject.Find(objName) != null)
            return;

        GameObject mobObj = new GameObject(objName);
        if (parent != null)
            mobObj.transform.SetParent(parent, false);
        mobObj.transform.position = position;
        mobObj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
        MobController2D controller = mobObj.AddComponent<MobController2D>();
        controller.Configure(type);
    }

    private static void EnsureBoss()
    {
        if (FindAnyObjectByType<BossGinyu2D>() != null)
            return;

        float spawnX = 23.5f;
        float spawnY = -4.2f;
        GameObject mapObj = GameObject.Find("Map0_Full");
        if (mapObj != null)
        {
            SpriteRenderer mapSr = mapObj.GetComponent<SpriteRenderer>();
            if (mapSr != null)
            {
                spawnX = mapSr.bounds.max.x - 2.3f;
                spawnY = mapSr.bounds.center.y;
            }
        }

        GameObject bossObj = new GameObject("Boss_Ginyu");
        bossObj.transform.position = new Vector3(spawnX, spawnY, 0f);
        bossObj.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
        bossObj.AddComponent<BossGinyu2D>();
    }
}
