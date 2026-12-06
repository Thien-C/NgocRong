using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossGinyu2D : MonoBehaviour, IDamageable2D, IStunnable2D
{
    private enum BossState
    {
        Idle,
        Chase,
        Attack,
        Dash,
        Hurt,
        Stunned,
        Dead
    }

    [SerializeField] private string bossName = "BOSS GINYU";
    [SerializeField] private int maxHealth = 1500;
    [SerializeField] private int attackDamage = 24;
    [SerializeField] private float moveSpeed = 2.85f;
    [SerializeField] private float aggroRange = 9.0f;
    [SerializeField] private float leashRange = 14.0f;
    [SerializeField] private float attackRange = 1.45f;
    [SerializeField] private float attackCooldown = 1.05f;
    [SerializeField] private float dashSpeed = 11.5f;
    [SerializeField] private float dashDuration = 0.24f;
    [SerializeField] private float dashCooldownMin = 3.0f;
    [SerializeField] private float dashCooldownMax = 5.0f;
    [SerializeField] private float respawnDelay = 12f;

    private const float BossPpu = 64f;
    private static readonly Vector2 BossPivot = new Vector2(0.5f, 8f / 64f);
    private static readonly Color BossTitleColor = new Color(1f, 0.16f, 0.16f, 1f);

    private SpriteRenderer spriteRenderer;
    private Collider2D bossCollider;
    private SpriteRenderer mapBoundsRenderer;

    private Sprite[] idleFrames;
    private Sprite[] moveFrames;
    private Sprite[] dashFrames;
    private Sprite[] punchFrames;
    private Sprite[] kickFrames;
    private Sprite[] upperFrames;
    private Sprite[] hurtFrames;
    private Sprite[] dizzyFrames;
    private Sprite[] swingFxFrames;

    private SpriteRenderer stunRenderer;
    private Sprite[] stunIconFrames;

    private Vector3 spawnPosition;
    private Vector3 baseScale;
    private float minWorldX;
    private float maxWorldX;

    private int currentHealth;
    private BossState state = BossState.Idle;
    private float facingDirection = -1f;
    private float nextAttackTime;
    private float nextDashTime;
    private float hurtUntil;
    private float stunnedUntil;
    private float animTimer;
    private bool isDashEvading;
    private Coroutine actionRoutine;

    private readonly GameObject[] ghostPool = new GameObject[4];
    private readonly SpriteRenderer[] ghostRenderers = new SpriteRenderer[4];
    private readonly float[] ghostTimers = new float[4];
    private const float GhostLifetime = 0.18f;

    private Transform playerTransform;
    private PlayerHealth2D playerHealth;

    private GameObject healthBarCanvas;
    private Text healthText;
    private Image healthFill;

    public bool IsDead => state == BossState.Dead;
    public Transform TargetTransform => transform;

    private void OnValidate()
    {
        if (!Application.isPlaying)
            RefreshPreviewSprite();
    }

    public void RefreshPreviewSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            return;
        sr.sortingOrder = 5;
        sr.flipX = true;
        Sprite preview = SpriteLoader2D.LoadSprite("Bosses/Ginyu/idle_0", BossPpu, BossPivot, false);
        if (preview != null)
            sr.sprite = preview;
    }

    private void Awake()
    {
        baseScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 5;

        bossCollider = GetComponent<Collider2D>();
        if (bossCollider == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.46f, 0.68f);
            box.offset = new Vector2(0f, 0.34f);
            bossCollider = box;
        }
        bossCollider.isTrigger = true;

        LoadSprites();
        CreateGhostPool();
    }

    private void LoadSprites()
    {
        const string dir = "Bosses/Ginyu";
        idleFrames = SpriteLoader2D.LoadSequence($"{dir}/idle", 2, BossPpu, BossPivot, false);
        Sprite movePose = SpriteLoader2D.LoadSprite($"{dir}/move_1", BossPpu, BossPivot, false);
        moveFrames = movePose != null ? new[] { movePose } : SpriteLoader2D.LoadSequence($"{dir}/move", 2, BossPpu, BossPivot, false);
        dashFrames = SpriteLoader2D.LoadSequence($"{dir}/dash", 2, BossPpu, BossPivot, false);
        punchFrames = SpriteLoader2D.LoadSequence($"{dir}/punch", 3, BossPpu, BossPivot, false);
        kickFrames = SpriteLoader2D.LoadSequence($"{dir}/kick", 3, BossPpu, BossPivot, false);
        upperFrames = SpriteLoader2D.LoadSequence($"{dir}/upper", 3, BossPpu, BossPivot, false);
        hurtFrames = SpriteLoader2D.LoadSequence($"{dir}/hurt", 2, BossPpu, BossPivot, false);
        dizzyFrames = SpriteLoader2D.LoadSequence($"{dir}/stun", 2, BossPpu, BossPivot, false);
        swingFxFrames = SpriteLoader2D.LoadSequence("CombatFX/wind", 3, 64f, new Vector2(0.5f, 0.5f), false);

        if (idleFrames.Length > 0 && spriteRenderer != null)
            spriteRenderer.sprite = idleFrames[0];
    }

    private void CreateGhostPool()
    {
        for (int i = 0; i < ghostPool.Length; i++)
        {
            GameObject g = new GameObject($"BossDashGhost_{i}");
            if (transform.parent != null)
                g.transform.SetParent(transform.parent, false);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4;
            g.SetActive(false);
            ghostPool[i] = g;
            ghostRenderers[i] = sr;
            ghostTimers[i] = 0f;
        }
    }

    private void Start()
    {
        mapBoundsRenderer = MapSceneHelper2D.FindActiveMapBoundsRenderer();

        SnapToGround();
        spawnPosition = transform.position;
        minWorldX = spawnPosition.x - leashRange;
        maxWorldX = spawnPosition.x + leashRange;
        if (mapBoundsRenderer != null)
        {
            minWorldX = Mathf.Max(minWorldX, mapBoundsRenderer.bounds.min.x + 1.1f);
            maxWorldX = Mathf.Min(maxWorldX, mapBoundsRenderer.bounds.max.x - 1.1f);
        }

        SetFacing(-1f);
        currentHealth = maxHealth;
        nextDashTime = Time.time + 1.5f;

        UIHelper2D.CreateWorldHealthBar(transform, bossName, new Vector3(0f, 0.92f, 0f), 0.72f,
            out healthBarCanvas, out healthText, out healthFill, BossTitleColor);
        RefreshHealthUI();

        stunIconFrames = SpriteLoader2D.LoadSequence("Skills/stun", 2, 90f, new Vector2(0.5f, 0.5f), false);
        GameObject stunObj = new GameObject("BossStunStars");
        stunObj.transform.SetParent(transform, false);
        stunObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        stunObj.transform.localScale = Vector3.one * 0.55f;
        stunRenderer = stunObj.AddComponent<SpriteRenderer>();
        stunRenderer.sortingOrder = 18;
        stunObj.SetActive(false);

        FindPlayer();
    }

    private void SnapToGround()
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position + Vector3.up * 5f, Vector2.down, 24f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            transform.position = new Vector3(transform.position.x, hit.point.y + 0.02f, transform.position.z);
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
        UpdateGhosts();

        if (state == BossState.Dead)
            return;

        if (playerTransform == null)
            FindPlayer();

        if (state == BossState.Stunned)
        {
            if (Time.time >= stunnedUntil)
            {
                if (stunRenderer != null)
                    stunRenderer.gameObject.SetActive(false);
                state = BossState.Idle;
            }
            else
            {
                if (stunRenderer != null && stunIconFrames != null && stunIconFrames.Length > 0)
                    stunRenderer.sprite = stunIconFrames[Mathf.FloorToInt(Time.time * 10f) % stunIconFrames.Length];
                TickFrames(dizzyFrames, 6f);
                return;
            }
        }

        if (state == BossState.Hurt)
        {
            if (Time.time >= hurtUntil)
                state = Time.time < stunnedUntil ? BossState.Stunned : BossState.Chase;
            TickFrames(hurtFrames, 9f);
            return;
        }

        if (state == BossState.Attack || state == BossState.Dash)
            return;

        UpdateCombatAI();
    }

    private void UpdateCombatAI()
    {
        bool hasTarget = playerTransform != null && playerHealth != null && !playerHealth.IsDead;
        float dist = hasTarget ? Vector2.Distance(transform.position, playerTransform.position) : float.MaxValue;
        bool targetInTerritory = hasTarget && playerTransform.position.x >= minWorldX - 2.5f && dist <= aggroRange;

        if (!targetInTerritory)
        {
            float homeDx = spawnPosition.x - transform.position.x;
            if (Mathf.Abs(homeDx) > 0.2f)
            {
                float dir = Mathf.Sign(homeDx);
                SetFacing(dir);
                MoveX(dir * moveSpeed * 0.85f);
                TickFrames(moveFrames, 7f);
            }
            else
            {
                SetFacing(-1f);
                TickFrames(idleFrames, 2.5f);
            }
            return;
        }

        state = BossState.Chase;
        float dx = playerTransform.position.x - transform.position.x;
        float absDx = Mathf.Abs(dx);
        float absDy = Mathf.Abs(playerTransform.position.y - transform.position.y);

        if (absDx > 0.05f)
            SetFacing(Mathf.Sign(dx));

        // Dash-attack at mid range when cooldown (3-5s) is ready
        if (absDx > attackRange * 1.45f && absDx <= 7.5f && Time.time >= nextDashTime)
        {
            BeginAction(DashAttackRoutine(Mathf.Sign(dx)));
            return;
        }

        if (absDx <= attackRange && absDy <= 1.45f)
        {
            if (Time.time >= nextAttackTime)
                BeginAction(AttackComboRoutine(playerTransform.position.y - transform.position.y > 0.45f));
            else
                TickFrames(idleFrames, 3.5f);
        }
        else if (absDx > attackRange * 0.75f)
        {
            MoveX(Mathf.Sign(dx) * moveSpeed);
            TickFrames(moveFrames, 9f);
        }
        else
        {
            TickFrames(idleFrames, 3.5f);
        }
    }

    private void BeginAction(IEnumerator routine)
    {
        if (actionRoutine != null)
            StopCoroutine(actionRoutine);
        actionRoutine = StartCoroutine(routine);
    }

    private IEnumerator DashAttackRoutine(float dir)
    {
        state = BossState.Dash;
        isDashEvading = false;
        ScheduleNextDashCooldown();

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.45f, "LƯỚT CÔNG!",
            new Color(1f, 0.35f, 0.45f, 1f), 20, 0.6f);

        yield return RunDashMotion(dir, dashDuration, true);

        if (state == BossState.Dash && playerTransform != null && playerHealth != null && !playerHealth.IsDead)
        {
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
                SetFacing(Mathf.Sign(dx));

            if (Mathf.Abs(dx) <= attackRange + 0.55f)
            {
                actionRoutine = StartCoroutine(AttackComboRoutine(playerTransform.position.y - transform.position.y > 0.45f));
                yield break;
            }
        }

        if (state == BossState.Dash)
            state = BossState.Chase;
        actionRoutine = null;
    }

    private IEnumerator DashEvadeRoutine(float awayDir)
    {
        state = BossState.Dash;
        isDashEvading = true;
        ScheduleNextDashCooldown();

        // If backed right against the map edge, dash forward past the player instead
        float testX = transform.position.x + awayDir * 2.2f;
        if (testX < minWorldX || testX > maxWorldX)
            awayDir = -awayDir;

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.45f, "LƯỚT NÉ!",
            new Color(0.55f, 0.92f, 1f, 1f), 21, 0.6f);

        yield return RunDashMotion(awayDir, dashDuration * 0.9f, false);

        isDashEvading = false;
        if (playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
                SetFacing(Mathf.Sign(dx));
        }

        if (state == BossState.Dash)
            state = BossState.Chase;
        actionRoutine = null;
    }

    private IEnumerator RunDashMotion(float dir, float duration, bool stopAtMeleeRange)
    {
        SetFacing(dir);
        float elapsed = 0f;
        float ghostTimer = 0f;

        while (elapsed < duration && state == BossState.Dash)
        {
            elapsed += Time.deltaTime;
            ghostTimer -= Time.deltaTime;
            if (ghostTimer <= 0f)
            {
                SpawnGhost();
                ghostTimer = 0.045f;
            }

            SetSpriteArrayFrame(dashFrames, elapsed < duration * 0.55f ? 0 : 1);
            MoveX(dir * dashSpeed);

            if (stopAtMeleeRange && playerTransform != null &&
                Mathf.Abs(playerTransform.position.x - transform.position.x) <= attackRange * 0.9f)
                break;

            yield return null;
        }
    }

    private IEnumerator AttackComboRoutine(bool preferUppercut)
    {
        state = BossState.Attack;
        nextAttackTime = Time.time + attackCooldown;

        Sprite[] comboFrames = ChooseComboFrames(preferUppercut);
        if (comboFrames != null && comboFrames.Length > 0)
        {
            for (int i = 0; i < comboFrames.Length; i++)
            {
                if (state != BossState.Attack)
                    yield break;

                if (spriteRenderer != null)
                    spriteRenderer.sprite = comboFrames[i];

                if (i == 1)
                {
                    if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
                    {
                        float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
                        float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
                        if (dx <= attackRange + 0.4f && dy <= 1.6f)
                            playerHealth.TakeDamage(attackDamage);
                    }
                    StartCoroutine(PlayAttackSlashFX());
                }

                yield return new WaitForSeconds(0.11f);
            }
        }
        else
        {
            yield return new WaitForSeconds(0.25f);
        }

        if (state == BossState.Attack)
            state = BossState.Chase;
        actionRoutine = null;
    }

    private Sprite[] ChooseComboFrames(bool preferUppercut)
    {
        if (preferUppercut && upperFrames != null && upperFrames.Length > 0 && Random.value < 0.7f)
            return upperFrames;

        int roll = Random.Range(0, 3);
        if (roll == 0 && punchFrames != null && punchFrames.Length > 0)
            return punchFrames;
        if (roll == 1 && kickFrames != null && kickFrames.Length > 0)
            return kickFrames;
        if (upperFrames != null && upperFrames.Length > 0)
            return upperFrames;
        return punchFrames;
    }

    private IEnumerator PlayAttackSlashFX()
    {
        if (swingFxFrames == null || swingFxFrames.Length == 0)
            yield break;

        GameObject fx = new GameObject("BossAttackFX");
        fx.transform.position = transform.position + new Vector3(facingDirection * 0.75f, 0.75f, 0f);
        fx.transform.localScale = Vector3.one * 1.45f;
        SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 12;
        sr.flipX = facingDirection < 0f;
        sr.color = new Color(0.95f, 0.42f, 1f, 0.9f);

        for (int i = 0; i < swingFxFrames.Length; i++)
        {
            if (fx == null)
                yield break;
            sr.sprite = swingFxFrames[i];
            yield return new WaitForSeconds(0.045f);
        }
        Destroy(fx);
    }

    public void Stun(float duration)
    {
        if (state == BossState.Dead || duration <= 0f)
            return;

        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }
        isDashEvading = false;

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        state = BossState.Stunned;
        if (stunRenderer != null)
        {
            stunRenderer.gameObject.SetActive(true);
            if (stunIconFrames != null && stunIconFrames.Length > 0)
                stunRenderer.sprite = stunIconFrames[0];
        }
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.7f, "CHOÁNG!",
            new Color(1f, 0.96f, 0.35f, 1f), 22);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (state == BossState.Dead || amount <= 0)
            return;

        if (isDashEvading)
            return;

        // Evade dash when cooldown (3-5s) is ready and Boss is not stunned
        if (state != BossState.Stunned && Time.time >= nextDashTime && Random.value < 0.7f)
        {
            float awayDir = Mathf.Abs(hitDirection.x) > 0.01f
                ? Mathf.Sign(hitDirection.x)
                : (playerTransform != null ? Mathf.Sign(transform.position.x - playerTransform.position.x) : -facingDirection);
            if (Mathf.Approximately(awayDir, 0f))
                awayDir = 1f;
            BeginAction(DashEvadeRoutine(awayDir));
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - amount);
        RefreshHealthUI();

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.45f, $"-{amount}",
            new Color(1f, 0.92f, 0.25f, 1f), 24);

        if (Mathf.Abs(hitDirection.x) > 0.01f)
            MoveX(Mathf.Sign(hitDirection.x) * 0.08f, true);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (state != BossState.Stunned && state != BossState.Attack)
        {
            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
                actionRoutine = null;
            }
            state = BossState.Hurt;
            hurtUntil = Time.time + 0.16f;
        }
        StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.38f, 0.38f, 1f);
        yield return new WaitForSeconds(0.09f);
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
    }

    private void Die()
    {
        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }
        isDashEvading = false;

        state = BossState.Dead;
        stunnedUntil = 0f;
        if (stunRenderer != null)
            stunRenderer.gameObject.SetActive(false);
        if (bossCollider != null)
            bossCollider.enabled = false;
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(false);

        int gold = Random.Range(250, 401);
        LootDrop2D.Spawn(transform.position, LootDrop2D.LootType.Gold, gold);
        LootDrop2D.Spawn(transform.position + Vector3.right * 0.3f, LootDrop2D.LootType.SenzuBean, 1);
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.6f, $"HẠ {bossName}!",
            BossTitleColor, 26, 1.3f);

        PlayerStats2D stats = FindAnyObjectByType<PlayerStats2D>();
        if (stats != null)
            stats.AddPower(150);

        if (!GameProgress2D.IsKameUnlocked)
        {
            GameProgress2D.UnlockKameFromLevel1();
            FloatingText2D.Spawn(transform.position + Vector3.up * 2.2f,
                "MỞ KHÓA KAMEHAMEHA [K]!", new Color(0.35f, 0.92f, 1f, 1f), 26, 2.2f);
            PlayerStatusHUD2D.ShowBanner("HOÀN THÀNH MÀN 1! Đã mở khóa Kamehameha [K] — Vào cổng để sang Màn 2!", 4.5f);
        }

        LevelPortal2D.EnsureLevel1ExitPortal(spawnPosition + new Vector3(1.4f, 0f, 0f));

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        transform.position = spawnPosition;
        transform.localScale = baseScale;
        SetFacing(-1f);
        currentHealth = maxHealth;
        nextDashTime = Time.time + 1.5f;
        RefreshHealthUI();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            spriteRenderer.enabled = true;
        }
        if (bossCollider != null)
            bossCollider.enabled = true;
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(true);

        state = BossState.Idle;
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.4f, $"{bossName} đã trở lại!",
            BossTitleColor, 21, 1.1f);
    }

    private void ScheduleNextDashCooldown()
    {
        nextDashTime = Time.time + Random.Range(dashCooldownMin, dashCooldownMax);
    }

    private void MoveX(float deltaOrSpeed, bool isDirectDelta = false)
    {
        float dx = isDirectDelta ? deltaOrSpeed : deltaOrSpeed * Time.deltaTime;
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + dx, minWorldX, maxWorldX);
        transform.position = pos;
    }

    private void SetFacing(float dir)
    {
        facingDirection = dir;
        if (spriteRenderer != null)
            spriteRenderer.flipX = facingDirection < 0f;
    }

    private void TickFrames(Sprite[] seq, float fps)
    {
        if (seq == null || seq.Length == 0 || spriteRenderer == null)
            return;
        animTimer += Time.deltaTime;
        spriteRenderer.sprite = seq[Mathf.FloorToInt(animTimer * fps) % seq.Length];
    }

    private void SetSpriteArrayFrame(Sprite[] seq, int index)
    {
        if (seq == null || seq.Length == 0 || spriteRenderer == null)
            return;
        spriteRenderer.sprite = seq[Mathf.Clamp(index, 0, seq.Length - 1)];
    }

    private void SpawnGhost()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
            return;

        for (int i = 0; i < ghostPool.Length; i++)
        {
            if (ghostPool[i] == null || ghostPool[i].activeSelf)
                continue;
            ghostPool[i].transform.position = transform.position;
            ghostPool[i].transform.localScale = baseScale;
            ghostRenderers[i].sprite = spriteRenderer.sprite;
            ghostRenderers[i].flipX = spriteRenderer.flipX;
            ghostRenderers[i].color = new Color(0.88f, 0.45f, 1f, 0.55f);
            ghostTimers[i] = GhostLifetime;
            ghostPool[i].SetActive(true);
            return;
        }
    }

    private void UpdateGhosts()
    {
        for (int i = 0; i < ghostPool.Length; i++)
        {
            if (ghostPool[i] == null || !ghostPool[i].activeSelf)
                continue;
            ghostTimers[i] -= Time.deltaTime;
            if (ghostTimers[i] <= 0f)
            {
                ghostPool[i].SetActive(false);
            }
            else
            {
                float a = (ghostTimers[i] / GhostLifetime) * 0.55f;
                ghostRenderers[i].color = new Color(0.88f, 0.45f, 1f, a);
            }
        }
    }

    private void RefreshHealthUI()
    {
        if (healthText != null)
            healthText.text = $"{currentHealth}/{maxHealth}";
        if (healthFill != null)
            healthFill.fillAmount = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    }
}
