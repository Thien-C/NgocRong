using UnityEngine;

public class EnergyBolt2D : MonoBehaviour
{
    private Vector2 velocity;
    private int damage;
    private float lifeRemaining = 2.6f;
    private bool consumed;
    private Sprite impactSprite;
    private SpriteRenderer boltRenderer;

    public static void Spawn(Vector3 position, Vector2 direction, float speed, int hitDamage, Color tint,
        Sprite projectileSprite = null, Sprite impactSprite = null)
    {
        GameObject obj = new GameObject("EnemyEnergyBolt");
        obj.transform.position = position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        obj.transform.localScale = projectileSprite != null ? Vector3.one : new Vector3(1.1f, 0.5f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = projectileSprite != null ? projectileSprite : UIHelper2D.GetWhiteSprite();
        sr.color = projectileSprite != null ? Color.white : tint;
        sr.sortingOrder = 13;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.24f;

        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;

        EnergyBolt2D bolt = obj.AddComponent<EnergyBolt2D>();
        bolt.velocity = direction.normalized * speed;
        bolt.damage = hitDamage;
        bolt.impactSprite = impactSprite;
        bolt.boltRenderer = sr;
    }

    private void Update()
    {
        if (consumed)
            return;

        transform.position += (Vector3)(velocity * Time.deltaTime);
        lifeRemaining -= Time.deltaTime;
        if (lifeRemaining <= 0f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed || other == null)
            return;

        PlayerHealth2D player = other.GetComponentInParent<PlayerHealth2D>();
        if (player != null)
        {
            if (!player.IsDead)
                player.TakeDamage(damage);
            SpawnImpact();
            consumed = true;
            Destroy(gameObject);
            return;
        }

        // Ignore triggers, enemies, and one-way platforms so bolts only stop on solid walls/ground
        if (other.isTrigger || other.GetComponent<PlatformEffector2D>() != null)
            return;
        if (other.GetComponentInParent<IDamageable2D>() != null)
            return;

        SpawnImpact();
        consumed = true;
        Destroy(gameObject);
    }

    private void SpawnImpact()
    {
        if (impactSprite == null)
            return;
        GameObject effect = new GameObject("EliteSoldierShotImpact");
        effect.transform.position = transform.position;
        effect.transform.rotation = transform.rotation;
        SpriteRenderer sr = effect.AddComponent<SpriteRenderer>();
        sr.sprite = impactSprite;
        sr.sortingOrder = boltRenderer != null ? boltRenderer.sortingOrder + 1 : 14;
        Destroy(effect, 0.14f);
    }
}
