using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GravitySoldier2D : MonoBehaviour, IDamageable2D, IStunnable2D
{
    public enum SoldierRole
    {
        MeleeCharger = 0,
        RangedBlaster = 1
    }

    private enum State
    {
        Patrol,
        Chase,
        Windup,
        Attack,
        Hurt,
        Stunned,
        Dead
    }

    [SerializeField] private SoldierRole role = SoldierRole.MeleeCharger;
    [SerializeField] private string displayName = "Lính Trọng Lực";
    [SerializeField] private int maxHealth = 180;
    [SerializeField] private int attackDamage = 14;
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private float patrolRadius = 2.0f;
    [SerializeField] private float aggroRange = 7.5f;
    [SerializeField] private float attackRange = 1.25f;
    [SerializeField] private float attackCooldown = 1.6f;
    [SerializeField] private bool stayOnPlatform = true;
    [SerializeField] private float minWalkX = -25f;
    [SerializeField] private float maxWalkX = 25f;

    private const float Ppu = 102f;
    private const float ProjectilePpu = 200f;
    private static readonly Vector2 Pivot = new Vector2(0.5f, 0f);

    private SpriteRenderer spriteRenderer;
    private Collider2D bodyCollider;
    private Sprite[] idleFrames;
    private Sprite[] moveFrames;
    private Sprite[] attackFrames;
    private Sprite[] hurtFrames;
    private Sprite[] dyingFrames;
    private Sprite hurtSprite;
    private Sprite[] shootEffectFrames;
    private Sprite muzzleFlashSprite;
    private Sprite explosionSprite;
    private Sprite meleeEffectSprite;
    private Sprite deathEffectSprite;
    private Animator animator;
    private RuntimeAnimatorController animationController;
    private int activeAnimationHash;
    private Sprite[] stunFrames;
    private SpriteRenderer stunRenderer;
    private LineRenderer aimLine;

    private GameObject healthBarCanvas;
    private Text healthText;
    private Image healthFill;

    private Vector3 spawnPosition;
    private Vector3 baseScale;
    private int currentHealth;
    private State state = State.Patrol;
    private float facing = 1f;
    private float patrolTargetX;
    private float patrolWaitUntil;
    private float nextAttackTime;
    private float hurtUntil;
    private float stunnedUntil;
    private float animTimer;
    private Coroutine actionRoutine;

    private Transform playerTransform;
    private PlayerHealth2D playerHealth;
    private bool initialized;

    public bool IsDead => state == State.Dead;
    public Transform TargetTransform => transform;

    public void Configure(SoldierRole soldierRole, float minX, float maxX)
    {
        role = soldierRole;
        minWalkX = minX;
        maxWalkX = maxX;
        ApplyRoleDefaults();
        RefreshPreview();
    }

    private void ApplyRoleDefaults()
    {
        if (role == SoldierRole.MeleeCharger)
        {
            displayName = "Lính Cận Chiến";
            maxHealth = 175;
            attackDamage = 13;
            moveSpeed = 3.0f;
            patrolRadius = 2.2f;
            aggroRange = 7.5f;
            attackRange = 1.3f;
            attackCooldown = 1.45f;
        }
        else
        {
            displayName = "Lính Bắn Tia";
            maxHealth = 140;
            attackDamage = 11;
            moveSpeed = 1.8f;
            patrolRadius = 1.1f;
            aggroRange = 11.5f;
            attackRange = 10.5f;
            attackCooldown = 2.35f;
        }
    }

    public void RefreshPreview()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            return;
        sr.sortingOrder = 5;
        string folder = role == SoldierRole.MeleeCharger ? "Mobs/RedTrooper/Frames" : "Mobs/EliteSoldier/Frames";
        Sprite preview = SpriteLoader2D.LoadSprite($"{folder}/idle_0", Ppu, Pivot, false);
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

        bodyCollider = GetComponent<Collider2D>();
        if (bodyCollider == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.85f, 1.25f);
            box.offset = new Vector2(0f, 0.62f);
            bodyCollider = box;
        }
        bodyCollider.isTrigger = true;
    }

    private void Start()
    {
        EnsureInitialized();
        SnapToGround();
        spawnPosition = transform.position;
        patrolTargetX = ClampWalkX(spawnPosition.x + Random.Range(-patrolRadius, patrolRadius));
        FindPlayer();
    }

    private void EnsureInitialized()
    {
        if (initialized)
            return;
        initialized = true;

        if (maxHealth <= 0)
            ApplyRoleDefaults();

        string characterFolder = role == SoldierRole.MeleeCharger ? "Mobs/RedTrooper" : "Mobs/EliteSoldier";
        string frameFolder = $"{characterFolder}/Frames";
        string controllerName = role == SoldierRole.MeleeCharger ? "RedTrooper" : "EliteSoldier";
        idleFrames = SpriteLoader2D.LoadSequence($"{frameFolder}/idle", 4, Ppu, Pivot, false);
        moveFrames = SpriteLoader2D.LoadSequence($"{frameFolder}/run", 4, Ppu, Pivot, false);
        attackFrames = SpriteLoader2D.LoadSequence($"{frameFolder}/{(role == SoldierRole.MeleeCharger ? "attack" : "shoot")}", 3, Ppu, Pivot, false);
        hurtFrames = SpriteLoader2D.LoadSequence($"{frameFolder}/hurt", role == SoldierRole.MeleeCharger ? 5 : 3, Ppu, Pivot, false);
        dyingFrames = SpriteLoader2D.LoadSequence($"{frameFolder}/dying", role == SoldierRole.MeleeCharger ? 2 : 4, Ppu, Pivot, false);
        hurtSprite = hurtFrames.Length > 0 ? hurtFrames[0] : null;

        shootEffectFrames = role == SoldierRole.RangedBlaster
            ? SpriteLoader2D.LoadSequence($"{characterFolder}/Effects/shooteffect", 3, ProjectilePpu, new Vector2(0.5f, 0.5f), false)
            : new Sprite[0];
        muzzleFlashSprite = role == SoldierRole.RangedBlaster
            ? SpriteLoader2D.LoadSprite($"{characterFolder}/Effects/muzzleflash_0", ProjectilePpu, new Vector2(0.5f, 0.5f), false)
            : null;
        explosionSprite = role == SoldierRole.RangedBlaster
            ? SpriteLoader2D.LoadSprite($"{characterFolder}/Effects/explosion_0", 180f, new Vector2(0.5f, 0f), false)
            : null;
        meleeEffectSprite = role == SoldierRole.MeleeCharger
            ? SpriteLoader2D.LoadSprite($"{characterFolder}/Effects/meleeeffect_0", 180f, new Vector2(0.5f, 0.5f), false)
            : null;
        deathEffectSprite = role == SoldierRole.MeleeCharger
            ? SpriteLoader2D.LoadSprite($"{characterFolder}/Effects/deatheffect_0", 170f, new Vector2(0.5f, 0f), false)
            : null;

        animator = GetComponent<Animator>();
        if (animator == null)
            animator = gameObject.AddComponent<Animator>();
        animationController = Resources.Load<RuntimeAnimatorController>($"Mobs/{controllerName}/Animations/{controllerName}");
        if (animationController != null)
        {
            animator.runtimeAnimatorController = animationController;
            animator.applyRootMotion = false;
            PlayAnimation("Idle", true);
        }

        if (animationController == null && idleFrames.Length > 0)
            spriteRenderer.sprite = idleFrames[0];

        currentHealth = maxHealth;
        UIHelper2D.CreateWorldHealthBar(transform, displayName, new Vector3(0f, 1.8f, 0f), 1.0f,
            out healthBarCanvas, out healthText, out healthFill);
        RefreshHealthUI();

        stunFrames = SpriteLoader2D.LoadSequence("Skills/stun", 2, 90f, new Vector2(0.5f, 0.5f), false);
        GameObject stunObj = new GameObject("StunStars");
        stunObj.transform.SetParent(transform, false);
        stunObj.transform.localPosition = new Vector3(0f, 1.48f, 0f);
        stunRenderer = stunObj.AddComponent<SpriteRenderer>();
        stunRenderer.sortingOrder = 18;
        stunObj.SetActive(false);

        if (role == SoldierRole.RangedBlaster)
        {
            GameObject lineObj = new GameObject("AimSight");
            lineObj.transform.SetParent(transform, false);
            aimLine = lineObj.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.045f;
            aimLine.endWidth = 0.02f;
            aimLine.sortingOrder = 9;
            Shader unlit = Shader.Find("Sprites/Default");
            if (unlit != null)
                aimLine.material = new Material(unlit);
            aimLine.startColor = new Color(1f, 0.25f, 0.25f, 0.85f);
            aimLine.endColor = new Color(1f, 0.65f, 0.2f, 0.25f);
            aimLine.enabled = false;
        }
    }

    private void SnapToGround()
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position + Vector3.up * 2.5f, Vector2.down, 8f);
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
        if (state == State.Dead)
            return;

        if (playerTransform == null)
            FindPlayer();

        if (state == State.Stunned)
        {
            if (Time.time >= stunnedUntil)
            {
                if (stunRenderer != null)
                    stunRenderer.gameObject.SetActive(false);
                state = State.Patrol;
            }
            else
            {
                if (stunRenderer != null && stunFrames != null && stunFrames.Length > 0)
                    stunRenderer.sprite = stunFrames[Mathf.FloorToInt(Time.time * 10f) % stunFrames.Length];
                if (animationController != null)
                    PlayAnimation("Hurt");
                else if (hurtSprite != null)
                    spriteRenderer.sprite = hurtSprite;
                return;
            }
        }

        if (state == State.Hurt)
        {
            if (Time.time >= hurtUntil)
                state = Time.time < stunnedUntil ? State.Stunned : State.Patrol;
            if (animationController != null)
                PlayAnimation("Hurt");
            else if (hurtFrames != null && hurtFrames.Length > 0)
            {
                float elapsed = Mathf.Max(0f, 0.18f - (hurtUntil - Time.time));
                int frame = Mathf.Min(hurtFrames.Length - 1, Mathf.FloorToInt(elapsed * 10f));
                spriteRenderer.sprite = hurtFrames[frame];
            }
            else if (hurtSprite != null)
                spriteRenderer.sprite = hurtSprite;
            return;
        }

        if (state == State.Windup || state == State.Attack)
            return;

        UpdateAI();
    }

    private void UpdateAI()
    {
        bool hasTarget = playerTransform != null && playerHealth != null && !playerHealth.IsDead;
        float dist = hasTarget ? Vector2.Distance(transform.position, playerTransform.position) : float.MaxValue;

        if (hasTarget && dist <= aggroRange)
            state = State.Chase;
        else if (state == State.Chase)
            state = State.Patrol;

        if (state == State.Chase && hasTarget)
        {
            float dx = playerTransform.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float absDy = Mathf.Abs(playerTransform.position.y - transform.position.y);

            if (absDx > 0.05f)
                SetFacing(Mathf.Sign(dx));

            if (role == SoldierRole.RangedBlaster)
            {
                if (dist <= attackRange && Time.time >= nextAttackTime)
                {
                    StartAction(RangedShootRoutine());
                    return;
                }

                // Ranged soldier keeps distance on its platform instead of running off ledges
                if (absDx < 2.2f && CanStepDirection(-facing))
                {
                    StepHorizontal(-facing, moveSpeed * 0.8f);
                    PlayFrames(moveFrames, 7f);
                }
                else
                {
                    PlayFrames(idleFrames, 3.5f);
                }
            }
            else
            {
                if (absDx <= attackRange && absDy <= 1.35f)
                {
                    if (Time.time >= nextAttackTime)
                        StartAction(MeleeLungeRoutine());
                    else
                        PlayFrames(idleFrames, 4f);
                }
                else if (CanStepDirection(Mathf.Sign(dx)))
                {
                    StepHorizontal(Mathf.Sign(dx), moveSpeed);
                    PlayFrames(moveFrames, 10f);
                }
                else
                {
                    PlayFrames(idleFrames, 3.5f);
                }
            }
            return;
        }

        // Patrol
        if (Time.time < patrolWaitUntil || patrolRadius <= 0.05f)
        {
            PlayFrames(idleFrames, 3f);
            return;
        }

        float pDx = patrolTargetX - transform.position.x;
        if (Mathf.Abs(pDx) <= 0.12f || !CanStepDirection(Mathf.Sign(pDx)))
        {
            patrolTargetX = ClampWalkX(spawnPosition.x + Random.Range(-patrolRadius, patrolRadius));
            patrolWaitUntil = Time.time + Random.Range(0.7f, 1.5f);
            PlayFrames(idleFrames, 3f);
        }
        else
        {
            float dir = Mathf.Sign(pDx);
            SetFacing(dir);
            StepHorizontal(dir, moveSpeed * 0.65f);
            PlayFrames(moveFrames, 7.5f);
        }
    }

    private bool CanStepDirection(float dir)
    {
        float nextX = transform.position.x + dir * 0.35f;
        if (nextX < minWalkX || nextX > maxWalkX)
            return false;

        if (!stayOnPlatform)
            return true;

        Vector2 probe = new Vector2(nextX, transform.position.y + 0.3f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(probe, Vector2.down, 1.15f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != null && !hit.collider.isTrigger)
                return true;
        }
        return false;
    }

    private void StepHorizontal(float dir, float speed)
    {
        Vector3 pos = transform.position;
        pos.x = ClampWalkX(pos.x + dir * speed * Time.deltaTime);
        transform.position = pos;
    }

    private float ClampWalkX(float x)
    {
        return Mathf.Clamp(x, minWalkX, maxWalkX);
    }

    private void StartAction(IEnumerator routine)
    {
        if (actionRoutine != null)
            StopCoroutine(actionRoutine);
        actionRoutine = StartCoroutine(routine);
    }

    private IEnumerator MeleeLungeRoutine()
    {
        state = State.Windup;
        nextAttackTime = Time.time + attackCooldown;

        SetAttackFrame(0);
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.72f, 0.45f, 1f);
        yield return new WaitForSeconds(0.28f);
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (state != State.Windup)
            yield break;

        state = State.Attack;
        SetAttackFrame(1);

        // Quick lunge step while respecting platform edges
        for (int i = 0; i < 4; i++)
        {
            if (state != State.Attack)
                yield break;
            if (CanStepDirection(facing))
                StepHorizontal(facing, 5.2f);
            yield return new WaitForSeconds(0.025f);
        }

        if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
        {
            float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            if (dx <= attackRange + 0.45f && dy <= 1.35f)
                playerHealth.TakeDamage(attackDamage);
        }

        SetAttackFrame(2);
        yield return new WaitForSeconds(0.18f);
        if (state == State.Attack)
            state = State.Chase;
        actionRoutine = null;
    }

    private IEnumerator RangedShootRoutine()
    {
        state = State.Windup;
        nextAttackTime = Time.time + attackCooldown;
        SetAttackFrame(0);

        Vector3 muzzlePos = transform.position + new Vector3(facing * 0.48f, 0.72f, 0f);
        Vector3 lockedTarget = playerTransform != null
            ? playerTransform.position + Vector3.up * 0.55f
            : muzzlePos + Vector3.right * facing * 5f;

        if (aimLine != null)
            aimLine.enabled = true;

        float t = 0f;
        const float windupDuration = 0.55f;
        while (t < windupDuration)
        {
            if (state != State.Windup)
            {
                if (aimLine != null) aimLine.enabled = false;
                yield break;
            }
            t += Time.deltaTime;
            if (playerTransform != null && t < windupDuration * 0.65f)
            {
                float dx = playerTransform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.05f)
                    SetFacing(Mathf.Sign(dx));
                muzzlePos = transform.position + new Vector3(facing * 0.48f, 0.72f, 0f);
                lockedTarget = playerTransform.position + Vector3.up * 0.55f;
            }
            if (aimLine != null)
            {
                aimLine.SetPosition(0, muzzlePos);
                aimLine.SetPosition(1, lockedTarget);
            }
            yield return null;
        }

        if (aimLine != null)
            aimLine.enabled = false;

        state = State.Attack;
        SetAttackFrame(1);

        Vector2 dir = ((Vector2)(lockedTarget - muzzlePos)).normalized;
        if (dir.sqrMagnitude < 0.01f)
            dir = Vector2.right * facing;

        SpawnOneShotEffect(muzzleFlashSprite, muzzlePos, Vector3.one, 0.12f, 14, facing < 0f);
        Sprite projectileSprite = shootEffectFrames != null && shootEffectFrames.Length > 0 ? shootEffectFrames[0] : null;
        Sprite impactSprite = shootEffectFrames != null && shootEffectFrames.Length > 1 ? shootEffectFrames[1] : null;
        EnergyBolt2D.Spawn(muzzlePos, dir, 7.2f, attackDamage, new Color(1f, 0.36f, 0.24f, 1f), projectileSprite, impactSprite);

        yield return new WaitForSeconds(0.22f);
        if (state == State.Attack)
            state = State.Chase;
        actionRoutine = null;
    }

    public void Stun(float duration)
    {
        if (state == State.Dead || duration <= 0f)
            return;

        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }
        if (aimLine != null)
            aimLine.enabled = false;
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        state = State.Stunned;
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
        if (state == State.Dead || amount <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        RefreshHealthUI();
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.15f, $"-{amount}",
            new Color(1f, 0.92f, 0.25f, 1f), 24);

        if (Mathf.Abs(hitDirection.x) > 0.01f && CanStepDirection(Mathf.Sign(hitDirection.x)))
            transform.position += new Vector3(Mathf.Sign(hitDirection.x) * 0.12f, 0f, 0f);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (state != State.Stunned)
        {
            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
                actionRoutine = null;
            }
            if (aimLine != null)
                aimLine.enabled = false;
            state = State.Hurt;
            hurtUntil = Time.time + 0.18f;
            PlayAnimation("Hurt", true);
        }
        StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.38f, 0.35f, 1f);
        transform.localScale = Vector3.Scale(baseScale, new Vector3(1.1f, 0.9f, 1f));
        yield return new WaitForSeconds(0.09f);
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
        if (aimLine != null)
            aimLine.enabled = false;

        state = State.Dead;
        PlayAnimation("Dying", true);
        if (stunRenderer != null)
            stunRenderer.gameObject.SetActive(false);
        if (bodyCollider != null)
            bodyCollider.enabled = false;
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(false);

        if (role == SoldierRole.RangedBlaster)
            SpawnOneShotEffect(explosionSprite, transform.position, Vector3.one, 0.65f, 12, false);
        else
            SpawnOneShotEffect(deathEffectSprite, transform.position, Vector3.one, 0.55f, 12, false);

        LootDrop2D.Spawn(transform.position, LootDrop2D.LootType.Gold, Random.Range(75, 125));
        if (Random.value <= 0.35f)
            LootDrop2D.Spawn(transform.position + Vector3.right * 0.25f, LootDrop2D.LootType.SenzuBean, 1);

        PlayerStats2D stats = FindAnyObjectByType<PlayerStats2D>();
        if (stats != null)
            stats.AddPower(45);

        Destroy(gameObject, animationController != null && dyingFrames != null && dyingFrames.Length > 0
            ? Mathf.Max(0.4f, dyingFrames.Length / 7f + 0.08f)
            : 0.4f);
    }

    private void SetFacing(float dir)
    {
        facing = dir;
        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0f;
    }

    private void PlayFrames(Sprite[] seq, float fps)
    {
        if (seq == null || seq.Length == 0 || spriteRenderer == null)
            return;
        if (animationController != null)
        {
            if (seq == idleFrames)
                PlayAnimation("Idle");
            else if (seq == moveFrames)
                PlayAnimation("Run");
            return;
        }
        animTimer += Time.deltaTime;
        spriteRenderer.sprite = seq[Mathf.FloorToInt(animTimer * fps) % seq.Length];
    }

    private void SetAttackFrame(int idx)
    {
        if (attackFrames == null || attackFrames.Length == 0 || spriteRenderer == null)
            return;
        if (animationController != null)
        {
            string stateName = role == SoldierRole.MeleeCharger ? "Attack" : "Shoot";
            int hash = Animator.StringToHash(stateName);
            animator.Play(hash, 0, Mathf.Clamp01(idx / (float)attackFrames.Length));
            activeAnimationHash = hash;
            if (idx == 1 && role == SoldierRole.MeleeCharger)
            {
                Vector3 effectPosition = transform.position + new Vector3(facing * 0.62f, 0.63f, 0f);
                SpawnOneShotEffect(meleeEffectSprite, effectPosition, new Vector3(0.56f, 0.56f, 1f), 0.22f, 8, facing < 0f);
            }
            return;
        }
        spriteRenderer.sprite = attackFrames[Mathf.Clamp(idx, 0, attackFrames.Length - 1)];
    }

    private void PlayAnimation(string stateName, bool restart = false)
    {
        if (animator == null || animationController == null || !animator.enabled)
            return;
        int hash = Animator.StringToHash(stateName);
        if (!restart && activeAnimationHash == hash)
            return;
        animator.Play(hash, 0, 0f);
        activeAnimationHash = hash;
    }

    private void SpawnOneShotEffect(Sprite sprite, Vector3 position, Vector3 scale, float lifetime, int sortingOrder, bool flipX)
    {
        if (sprite == null)
            return;
        GameObject effect = new GameObject("SoldierVisualEffect");
        effect.transform.position = position;
        effect.transform.localScale = scale;
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.flipX = flipX;
        renderer.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        renderer.sortingOrder = sortingOrder;
        Destroy(effect, lifetime);
    }

    private void RefreshHealthUI()
    {
        if (healthText != null)
            healthText.text = $"{currentHealth}/{maxHealth}";
        if (healthFill != null)
            healthFill.fillAmount = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    }
}
