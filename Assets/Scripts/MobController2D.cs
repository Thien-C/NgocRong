using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MobController2D : MonoBehaviour, IDamageable2D, IStunnable2D
{
    public enum MobType
    {
        MocNhan = 0,
        KhungLong = 1,
        LonLoi = 2,
        QuyDat = 3,
        ZakoAlien = 4,
        CloudMan = 5
    }

    private enum AIState
    {
        Patrol,
        Chase,
        Attack,
        Hurt,
        Stunned,
        Dead
    }

    [SerializeField] private MobType mobType = MobType.KhungLong;
    [SerializeField] private bool autoConfigureByType = true;
    [SerializeField] private string mobName = "Khủng Long";
    [SerializeField] private int maxHealth = 160;
    [SerializeField] private int attackDamage = 8;
    [SerializeField] private bool isPassive;
    [SerializeField] private bool isAerial;
    [SerializeField] private float hoverHeight = 3.2f;
    [SerializeField] private float moveSpeed = 2.1f;
    [SerializeField] private float patrolRadius = 2.6f;
    [SerializeField] private float aggroRange = 5.2f;
    [SerializeField] private float leashRange = 8.5f;
    [SerializeField] private float attackRange = 1.05f;
    [SerializeField] private float attackCooldown = 1.35f;
    [SerializeField] private float respawnDelay = 5.5f;
    [SerializeField] private int minGoldDrop = 35;
    [SerializeField] private int maxGoldDrop = 65;
    [SerializeField, Range(0f, 1f)] private float senzuDropChance = 0.25f;

    private const float MobPpu = 96f;
    private static readonly Vector2 MobPivot = new Vector2(0.5f, 0.15625f);

    private SpriteRenderer spriteRenderer;
    private Collider2D mobCollider;
    private Sprite[] frames;
    private Vector3 spawnPosition;
    private Vector3 baseScale;
    private int currentHealth;
    private AIState state = AIState.Patrol;
    private float patrolTargetX;
    private float patrolWaitUntil;
    private float nextAttackTime;
    private float hurtUntil;
    private float stunnedUntil;
    private float animTimer;
    private float facingDirection = 1f;
    private Coroutine actionRoutine;

    private SpriteRenderer stunRenderer;
    private Sprite[] stunFrames;
    private Sprite[] lightningBoltFrames;
    private float baseSkyY;

    private Transform playerTransform;
    private PlayerHealth2D playerHealth;

    private GameObject healthBarCanvas;
    private Text healthText;
    private Image healthFill;
    private bool initialized;

    public bool IsDead => state == AIState.Dead;
    public Transform TargetTransform => transform;

    public void Configure(MobType type)
    {
        mobType = type;
        autoConfigureByType = true;
        ApplyTypeDefaults();
        RefreshPreviewSprite();
        if (initialized)
        {
            frames = SpriteLoader2D.LoadSequence($"Mobs/mob_{(int)mobType}/frame", 12, MobPpu, MobPivot, true);
            if (frames.Length > 0 && spriteRenderer != null)
                spriteRenderer.sprite = frames[0];
            currentHealth = Mathf.Max(1, maxHealth);
            if (healthBarCanvas != null)
                Destroy(healthBarCanvas);
            UIHelper2D.CreateWorldHealthBar(transform, mobName, new Vector3(0f, 1.95f, 0f), 1.1f,
                out healthBarCanvas, out healthText, out healthFill);
            RefreshHealthUI();
        }
    }

    private void OnValidate()
    {
        if (autoConfigureByType)
            ApplyTypeDefaults();
        RefreshPreviewSprite();
    }

    public void RefreshPreviewSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            return;
        sr.sortingOrder = 4;
        Sprite preview = SpriteLoader2D.LoadSprite($"Mobs/mob_{(int)mobType}/frame_0", MobPpu, MobPivot, false);
        if (preview != null)
            sr.sprite = preview;
    }

    private void Awake()
    {
        baseScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 4;

        mobCollider = GetComponent<Collider2D>();
        if (mobCollider == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 1.05f);
            box.offset = new Vector2(0f, 0.52f);
            mobCollider = box;
        }
        mobCollider.isTrigger = true;
    }

    private void Start()
    {
        EnsureInitialized();
        SnapToGround();
        spawnPosition = transform.position;
        patrolTargetX = spawnPosition.x + Random.Range(-patrolRadius, patrolRadius);
        FindPlayer();
    }

    private void EnsureInitialized()
    {
        if (initialized)
            return;
        initialized = true;

        if (autoConfigureByType)
            ApplyTypeDefaults();

        frames = SpriteLoader2D.LoadSequence($"Mobs/mob_{(int)mobType}/frame", 12, MobPpu, MobPivot, true);
        if (frames.Length > 0 && spriteRenderer != null)
            spriteRenderer.sprite = frames[0];
        if (isAerial)
            lightningBoltFrames = SpriteLoader2D.LoadSequence("Mobs/mob_5/bolt", 3, 64f, new Vector2(0.5f, 0.5f), false);

        currentHealth = Mathf.Max(1, maxHealth);
        UIHelper2D.CreateWorldHealthBar(transform, mobName, new Vector3(0f, 1.95f, 0f), 1.1f,
            out healthBarCanvas, out healthText, out healthFill);
        RefreshHealthUI();

        stunFrames = SpriteLoader2D.LoadSequence("Skills/stun", 2, 90f, new Vector2(0.5f, 0.5f), false);
        GameObject stunObj = new GameObject("StunStars");
        stunObj.transform.SetParent(transform, false);
        stunObj.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        stunRenderer = stunObj.AddComponent<SpriteRenderer>();
        stunRenderer.sortingOrder = 18;
        stunObj.SetActive(false);
    }

    private void ApplyTypeDefaults()
    {
        switch (mobType)
        {
            case MobType.MocNhan:
                mobName = "Mộc Nhân";
                maxHealth = 100;
                attackDamage = 0;
                isPassive = true;
                moveSpeed = 0f;
                patrolRadius = 0f;
                respawnDelay = 4f;
                minGoldDrop = 15;
                maxGoldDrop = 30;
                senzuDropChance = 0.15f;
                break;
            case MobType.KhungLong:
                mobName = "Khủng Long";
                maxHealth = 160;
                attackDamage = 8;
                isPassive = false;
                moveSpeed = 2.0f;
                patrolRadius = 2.6f;
                respawnDelay = 5.5f;
                minGoldDrop = 35;
                maxGoldDrop = 65;
                senzuDropChance = 0.25f;
                break;
            case MobType.LonLoi:
                mobName = "Lợn Lòi";
                maxHealth = 220;
                attackDamage = 12;
                isPassive = false;
                moveSpeed = 2.5f;
                patrolRadius = 3.0f;
                respawnDelay = 6.5f;
                minGoldDrop = 55;
                maxGoldDrop = 95;
                senzuDropChance = 0.30f;
                break;
            case MobType.QuyDat:
                mobName = "Quỷ Đất";
                maxHealth = 300;
                attackDamage = 16;
                isPassive = false;
                moveSpeed = 2.75f;
                patrolRadius = 3.4f;
                respawnDelay = 7.5f;
                minGoldDrop = 85;
                maxGoldDrop = 140;
                senzuDropChance = 0.40f;
                break;
            case MobType.ZakoAlien:
                mobName = "Quái Zako";
                maxHealth = 260;
                attackDamage = 14;
                isPassive = false;
                isAerial = false;
                moveSpeed = 2.95f;
                patrolRadius = 3.2f;
                respawnDelay = 6.5f;
                minGoldDrop = 70;
                maxGoldDrop = 115;
                senzuDropChance = 0.35f;
                break;
            case MobType.CloudMan:
                mobName = "Quái Mây Sét";
                maxHealth = 240;
                attackDamage = 15;
                isPassive = false;
                isAerial = true;
                hoverHeight = 2.6f;
                moveSpeed = 2.65f;
                patrolRadius = 4.0f;
                aggroRange = 8.0f;
                leashRange = 10.0f;
                attackRange = 4.8f;
                attackCooldown = 2.1f;
                respawnDelay = 6.5f;
                minGoldDrop = 80;
                maxGoldDrop = 130;
                senzuDropChance = 0.35f;
                break;
        }
    }

    private void SnapToGround()
    {
        baseSkyY = transform.position.y;
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position + Vector3.up * 6f, Vector2.down, 20f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            if (isAerial)
            {
                baseSkyY = hit.point.y + hoverHeight;
                transform.position = new Vector3(transform.position.x, baseSkyY, transform.position.z);
            }
            else
            {
                transform.position = new Vector3(transform.position.x, hit.point.y + 0.02f, transform.position.z);
            }
            break;
        }
    }

    private void FindPlayer()
    {
        PlayerHealth2D ph = FindAnyObjectByType<PlayerHealth2D>();
        if (ph != null)
        {
            playerHealth = ph;
            playerTransform = ph.transform;
        }
    }

    private void Update()
    {
        if (state == AIState.Dead)
            return;

        if (playerTransform == null)
            FindPlayer();

        if (state == AIState.Stunned)
        {
            if (Time.time >= stunnedUntil)
            {
                if (stunRenderer != null)
                    stunRenderer.gameObject.SetActive(false);
                state = AIState.Patrol;
            }
            else
            {
                if (stunRenderer != null && stunFrames != null && stunFrames.Length > 0)
                {
                    int sIdx = Mathf.FloorToInt(Time.time * 10f) % stunFrames.Length;
                    stunRenderer.sprite = stunFrames[sIdx];
                }
                SetFrame(10);
                return;
            }
        }

        if (state == AIState.Hurt)
        {
            if (Time.time >= hurtUntil)
                state = Time.time < stunnedUntil ? AIState.Stunned : AIState.Patrol;
            TickAnimation(10, 11, 10f);
            return;
        }

        if (isAerial)
            UpdateAerialHover();

        if (state == AIState.Attack)
            return;

        if (isPassive || moveSpeed <= 0.01f)
        {
            TickAnimation(0, 1, 3.5f);
            return;
        }

        UpdateMovementAndTargeting();
    }

    private void UpdateAerialHover()
    {
        float targetY = baseSkyY;
        if (state == AIState.Chase && playerTransform != null)
            targetY = Mathf.Clamp(playerTransform.position.y + 1.85f, baseSkyY - 0.6f, baseSkyY + 2.4f);

        targetY += Mathf.Sin(Time.time * 2.8f + spawnPosition.x) * 0.22f;
        Vector3 pos = transform.position;
        pos.y = Mathf.MoveTowards(pos.y, targetY, 2.2f * Time.deltaTime);
        transform.position = pos;
    }

    private void UpdateMovementAndTargeting()
    {
        bool hasValidTarget = playerTransform != null && playerHealth != null && !playerHealth.IsDead;
        float distToPlayer = hasValidTarget ? Vector2.Distance(transform.position, playerTransform.position) : float.MaxValue;
        float distFromSpawn = Mathf.Abs(transform.position.x - spawnPosition.x);

        if (hasValidTarget && distToPlayer <= aggroRange && distFromSpawn <= leashRange)
            state = AIState.Chase;
        else if (state == AIState.Chase)
            state = AIState.Patrol;

        if (state == AIState.Chase && hasValidTarget)
        {
            float dx = playerTransform.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float absDy = Mathf.Abs(playerTransform.position.y - transform.position.y);

            if (absDx > 0.05f)
                SetFacing(Mathf.Sign(dx));

            bool inAttackRange = isAerial ? (distToPlayer <= attackRange) : (absDx <= attackRange && absDy <= 1.25f);
            if (inAttackRange)
            {
                if (Time.time >= nextAttackTime)
                {
                    if (actionRoutine != null)
                        StopCoroutine(actionRoutine);
                    actionRoutine = StartCoroutine(AttackRoutine());
                }
                else
                {
                    TickAnimation(0, 1, 4f);
                }
            }
            else if (absDx > attackRange * 0.75f || (isAerial && distToPlayer > attackRange))
            {
                MoveHorizontally(Mathf.Sign(dx), moveSpeed * 1.15f);
                TickAnimation(2, 7, isAerial ? 7f : 10f);
            }
            else
            {
                TickAnimation(0, 1, 4f);
            }
        }
        else
        {
            if (Time.time < patrolWaitUntil)
            {
                TickAnimation(0, 1, 3.5f);
                return;
            }

            float dx = patrolTargetX - transform.position.x;
            if (Mathf.Abs(dx) <= 0.15f)
            {
                patrolTargetX = spawnPosition.x + Random.Range(-patrolRadius, patrolRadius);
                patrolWaitUntil = Time.time + Random.Range(0.7f, 1.6f);
                TickAnimation(0, 1, 3.5f);
            }
            else
            {
                float dir = Mathf.Sign(dx);
                SetFacing(dir);
                MoveHorizontally(dir, moveSpeed * 0.75f);
                TickAnimation(2, 7, isAerial ? 6f : 8f);
            }
        }
    }

    private void MoveHorizontally(float dir, float speed)
    {
        Vector3 next = transform.position + Vector3.right * (dir * speed * Time.deltaTime);
        next.x = Mathf.Clamp(next.x, spawnPosition.x - leashRange, spawnPosition.x + leashRange);
        transform.position = next;
    }

    private void SetFacing(float dir)
    {
        facingDirection = dir;
        if (spriteRenderer != null)
            spriteRenderer.flipX = facingDirection < 0f;
    }

    private IEnumerator AttackRoutine()
    {
        state = AIState.Attack;
        nextAttackTime = Time.time + attackCooldown;

        SetFrame(8);
        yield return new WaitForSeconds(isAerial ? 0.26f : 0.14f);

        SetFrame(9);
        if (isAerial)
        {
            if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
            {
                Vector3 targetPos = playerTransform.position + Vector3.up * 0.45f;
                StartCoroutine(LightningBoltRoutine(transform.position + Vector3.up * 0.25f, targetPos));
            }
        }
        else if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
        {
            float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            if (dx <= attackRange + 0.35f && dy <= 1.4f)
                playerHealth.TakeDamage(attackDamage);
        }

        yield return new WaitForSeconds(0.20f);
        if (state == AIState.Attack)
            state = AIState.Chase;
        actionRoutine = null;
    }

    private IEnumerator LightningBoltRoutine(Vector3 startPos, Vector3 targetPos)
    {
        GameObject boltObj = new GameObject("CloudLightningBolt");
        boltObj.transform.position = startPos;
        boltObj.transform.localScale = Vector3.one * 1.4f;
        SpriteRenderer sr = boltObj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 14;
        if (lightningBoltFrames != null && lightningBoltFrames.Length > 0)
            sr.sprite = lightningBoltFrames[0];

        const float travelTime = 0.22f;
        float elapsed = 0f;
        while (elapsed < travelTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / travelTime);
            boltObj.transform.position = Vector3.Lerp(startPos, targetPos, t);
            if (lightningBoltFrames != null && lightningBoltFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(elapsed * 20f) % lightningBoltFrames.Length;
                sr.sprite = lightningBoltFrames[idx];
            }
            yield return null;
        }

        if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
        {
            float hitDist = Vector2.Distance(playerTransform.position + Vector3.up * 0.45f, targetPos);
            if (hitDist <= 0.9f)
                playerHealth.TakeDamage(attackDamage);
        }

        yield return new WaitForSeconds(0.06f);
        Destroy(boltObj);
    }

    public void Stun(float duration)
    {
        if (state == AIState.Dead || duration <= 0f)
            return;

        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        state = AIState.Stunned;
        if (stunRenderer != null)
        {
            stunRenderer.gameObject.SetActive(true);
            if (stunFrames != null && stunFrames.Length > 0)
                stunRenderer.sprite = stunFrames[0];
        }
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.45f, "CHOÁNG!",
            new Color(1f, 0.96f, 0.35f, 1f), 22);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (state == AIState.Dead || amount <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        RefreshHealthUI();

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.15f, $"-{amount}",
            new Color(1f, 0.92f, 0.25f, 1f), 24);

        if (Mathf.Abs(hitDirection.x) > 0.01f && !isPassive)
            transform.position += new Vector3(Mathf.Sign(hitDirection.x) * 0.14f, 0f, 0f);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }
        state = AIState.Hurt;
        hurtUntil = Time.time + 0.22f;
        StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.35f, 0.32f, 1f);
        transform.localScale = Vector3.Scale(baseScale, new Vector3(1.12f, 0.9f, 1f));
        yield return new WaitForSeconds(0.1f);
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
        transform.localScale = baseScale;
    }

    private void Die()
    {
        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }

        state = AIState.Dead;
        stunnedUntil = 0f;
        if (stunRenderer != null)
            stunRenderer.gameObject.SetActive(false);
        if (mobCollider != null)
            mobCollider.enabled = false;
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(false);

        int gold = Random.Range(minGoldDrop, maxGoldDrop + 1);
        LootDrop2D.Spawn(transform.position, LootDrop2D.LootType.Gold, gold);
        if (Random.value <= senzuDropChance)
            LootDrop2D.Spawn(transform.position + Vector3.right * 0.25f, LootDrop2D.LootType.SenzuBean, 1);

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        transform.position = spawnPosition;
        transform.localScale = baseScale;
        currentHealth = maxHealth;
        RefreshHealthUI();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            spriteRenderer.enabled = true;
        }
        if (mobCollider != null)
            mobCollider.enabled = true;
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(true);

        state = AIState.Patrol;
        patrolTargetX = spawnPosition.x + Random.Range(-patrolRadius, patrolRadius);
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.1f, $"{mobName} xuất hiện!",
            new Color(0.85f, 0.95f, 1f, 1f), 19);
    }

    private void TickAnimation(int startFrame, int endFrame, float fps)
    {
        if (frames == null || frames.Length == 0)
            return;

        animTimer += Time.deltaTime;
        int span = Mathf.Max(1, endFrame - startFrame + 1);
        int idx = startFrame + (Mathf.FloorToInt(animTimer * fps) % span);
        SetFrame(idx);
    }

    private void SetFrame(int index)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;
        spriteRenderer.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }

    private void RefreshHealthUI()
    {
        if (healthText != null)
            healthText.text = $"{currentHealth}/{maxHealth}";
        if (healthFill != null)
            healthFill.fillAmount = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    }
}
