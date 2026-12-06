using UnityEngine;

public class LootDrop2D : MonoBehaviour
{
    public enum LootType
    {
        Gold,
        SenzuBean
    }

    private LootType lootType;
    private int amount;
    private float groundY;
    private Vector2 velocity;
    private bool landed;
    private float spawnTime;
    private Transform playerTransform;
    private PlayerStats2D playerStats;

    public static void Spawn(Vector3 position, LootType type, int amount)
    {
        GameObject obj = new GameObject(type == LootType.Gold ? "Drop_Gold" : "Drop_Senzu");
        obj.transform.position = position + Vector3.up * 0.35f;
        LootDrop2D drop = obj.AddComponent<LootDrop2D>();
        drop.Initialize(type, amount, position.y);
    }

    private void Initialize(LootType type, int value, float floorY)
    {
        lootType = type;
        amount = Mathf.Max(1, value);
        groundY = floorY + 0.12f;
        spawnTime = Time.time;
        velocity = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(3.2f, 4.6f));

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        string path = type == LootType.Gold ? "Items/gold" : "Items/senzu";
        float ppu = type == LootType.Gold ? 160f : 180f;
        sr.sprite = SpriteLoader2D.LoadSprite(path, ppu, new Vector2(0.5f, 0.2f), false);
        sr.sortingOrder = 6;

        CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;
    }

    private void Update()
    {
        if (Time.time - spawnTime > 25f)
        {
            Destroy(gameObject);
            return;
        }

        if (!landed)
        {
            velocity.y -= 13f * Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            if (transform.position.y <= groundY)
            {
                Vector3 p = transform.position;
                p.y = groundY;
                transform.position = p;
                landed = true;
            }
        }
        else
        {
            float bob = Mathf.Sin((Time.time - spawnTime) * 4f) * 0.002f;
            transform.position += new Vector3(0f, bob, 0f);
        }

        if (Time.time - spawnTime < 0.35f)
            return;

        if (playerStats == null)
        {
            playerStats = FindAnyObjectByType<PlayerStats2D>();
            if (playerStats != null)
                playerTransform = playerStats.transform;
        }

        if (playerTransform != null && !playerStats.IsDead)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist < 2.2f)
            {
                transform.position = Vector3.MoveTowards(transform.position,
                    playerTransform.position + Vector3.up * 0.25f, 7f * Time.deltaTime);
                if (dist < 0.55f)
                    Collect();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time - spawnTime < 0.35f)
            return;

        PlayerStats2D stats = other.GetComponentInParent<PlayerStats2D>();
        if (stats != null && !stats.IsDead)
        {
            playerStats = stats;
            Collect();
        }
    }

    private void Collect()
    {
        if (playerStats == null)
            return;

        if (lootType == LootType.Gold)
        {
            playerStats.AddGold(amount);
            FloatingText2D.Spawn(transform.position + Vector3.up * 0.5f, $"+{amount} Vàng",
                new Color(1f, 0.86f, 0.2f, 1f), 21);
        }
        else
        {
            playerStats.AddSenzuBean(amount);
            FloatingText2D.Spawn(transform.position + Vector3.up * 0.5f, $"+{amount} Đậu thần",
                new Color(0.35f, 1f, 0.45f, 1f), 22);
        }

        Destroy(gameObject);
    }
}
