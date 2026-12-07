using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DodoriaBoss2D : MonoBehaviour, IDamageable2D, IStunnable2D
{
    public enum BossState
    {
        Idle,
        Approach,
        Telegraph,
        Attack,
        Stunned,
        Dead
    }

    private enum AttackPattern
    {
        BullCharge,
        GroundStomp,
        MouthBeam
    }

    [Header("Identity & Stats")]
    [SerializeField] private string bossName = "BOSS DODORIA";
    [SerializeField] private int maxHealth = 2200;
    [SerializeField] private float moveSpeed = 2.15f;
    [SerializeField] private float aggroRange = 13.5f;
    [SerializeField] private float actionCooldown = 1.45f;

    [Header("Arena Bounds")]
    [SerializeField] private float arenaMinX = 11.8f;
    [SerializeField] private float arenaMaxX = 23.4f;
    [SerializeField] private float floorY = -4.0f;

    [Header("Attack Tuning")]
    [SerializeField] private int chargeDamage = 28;
    [SerializeField] private float chargeSpeed = 10.6f;
    [SerializeField] private float wallStunDuration = 3.0f;
    [SerializeField] private int stompDamage = 22;
    [SerializeField] private int beamDamage = 32;

    private const float DodoriaPpu = 42f;
    private const float BeamLengthMultiplier = 2f;
    private const float WallStunPoseDuration = 1f / 8f;
    private static readonly Vector2 DodoriaPivot = new Vector2(0.5f, 6f / 96f);
    private static readonly Color DodoriaTitleColor = new Color(1f, 0.35f, 0.72f, 1f);
    private static readonly int IdleStateHash = Animator.StringToHash("Base Layer.Idle");
    private static readonly int MoveStateHash = Animator.StringToHash("Base Layer.Move");
    private static readonly int ChargeStateHash = Animator.StringToHash("Base Layer.Charge");
    private static readonly int BeamStateHash = Animator.StringToHash("Base Layer.Beam");
    private static readonly int HurtStateHash = Animator.StringToHash("Base Layer.Hurt");
    private static readonly int DyingStateHash = Animator.StringToHash("Base Layer.Dying");
    private static readonly int StunStateHash = Animator.StringToHash("Base Layer.Stun");
    private static readonly int StompStateHash = Animator.StringToHash("Base Layer.Stomp");
    private static readonly int ShockwaveStateHash = Animator.StringToHash("Base Layer.Shockwave");
    private static readonly int DustStateHash = Animator.StringToHash("Base Layer.Dust");

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D bossCollider;
    private Rigidbody2D bossBody;
    private Transform mouthFirePoint;

    private Sprite[] idleFrames;
    private Sprite[] moveFrames;
    private Sprite[] chargeFrames;
    private Sprite[] stompFrames;
    private Sprite[] beamFrames;
    private Sprite[] stunFrames;
    private Sprite[] hurtFrames;
    private Sprite[] dyingFrames;
    private Sprite hurtSprite;
    private Animator animator;
    private int activeAnimatorStateHash;
    private float hurtAnimationUntil;

    private SpriteRenderer stunStarsRenderer;
    private Sprite[] stunIconFrames;
    private Sprite shockwaveSprite;
    private Sprite[] shockwaveFrames;
    private Sprite[] dustFrames;

    private GameObject healthBarCanvas;
    private Text healthText;
    private Image healthFill;

    private Vector3 spawnPosition;
    private Vector3 baseScale;
    private int currentHealth;
    private BossState state = BossState.Idle;
    private float facing = -1f;
    private float nextActionTime;
    private float stunnedUntil;
    private float wallStunStartedAt;
    private float animTimer;
    private bool hasDied;
    private bool combatEnabled = true;
    private int nextPatternIndex;

    private Transform playerTransform;
    private PlayerHealth2D playerHealth;
    private Coroutine activeRoutine;
    private Coroutine flashRoutine;
    private GameObject activeTelegraphObj;

    public bool IsDead => hasDied || state == BossState.Dead;
    public Transform TargetTransform => transform;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public string BossDisplayName => bossName;
    public BossState CurrentState => state;

    public event Action OnDefeated;
    public event Action<int, int> OnBossHealthChanged;

    public void SetCombatEnabled(bool enabled)
    {
        if (hasDied)
            return;

        combatEnabled = enabled;
        if (!enabled)
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
            ClearActiveTelegraph();
            state = BossState.Idle;
        }
        else
            nextActionTime = Time.time + 1f;
    }

    public void ConfigureArena(float minX, float maxX, float groundY)
    {
        arenaMinX = minX;
        arenaMaxX = maxX;
        floorY = groundY;
    }

    public void RefreshPreviewSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            return;
        sr.sortingOrder = 5;
        sr.flipX = true;
        Sprite preview = SpriteLoader2D.LoadSprite("Bosses/Dodoria/Generated/idle_0", DodoriaPpu, DodoriaPivot, false);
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
        animator = GetComponent<Animator>();

        bossBody = GetComponent<Rigidbody2D>();
        if (bossBody == null)
            bossBody = gameObject.AddComponent<Rigidbody2D>();
        bossBody.bodyType = RigidbodyType2D.Kinematic;
        bossBody.gravityScale = 0f;
        bossBody.freezeRotation = true;
        bossBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        bossBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        bossBody.constraints = RigidbodyConstraints2D.FreezeRotation;

        mouthFirePoint = transform.Find("MouthFirePoint");
        if (mouthFirePoint == null)
        {
            GameObject point = new GameObject("MouthFirePoint");
            mouthFirePoint = point.transform;
            mouthFirePoint.SetParent(transform, false);
        }
        UpdateMouthFirePoint();

        bossCollider = GetComponent<BoxCollider2D>();
        if (bossCollider == null)
        {
            bossCollider = gameObject.AddComponent<BoxCollider2D>();
            bossCollider.size = new Vector2(1.25f, 1.85f);
            bossCollider.offset = new Vector2(0f, 0.92f);
        }
        bossCollider.isTrigger = true;

        LoadSprites();
    }

    private void LoadSprites()
    {
        const string dir = "Bosses/Dodoria";
        string generatedDir = $"{dir}/Generated";
        idleFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/idle", 5, DodoriaPpu, DodoriaPivot, false);
        moveFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/move", 5, DodoriaPpu, DodoriaPivot, false);
        chargeFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/charge", 3, DodoriaPpu, DodoriaPivot, false);
        stompFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/stomp", 6, DodoriaPpu, DodoriaPivot, false);
        beamFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/beam", 4, DodoriaPpu, DodoriaPivot, false);
        stunFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/stun", 5, DodoriaPpu, DodoriaPivot, false);
        hurtFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/hurt", 3, DodoriaPpu, DodoriaPivot, false);
        dyingFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/dying", 5, DodoriaPpu, DodoriaPivot, false);
        hurtSprite = hurtFrames.Length > 0 ? hurtFrames[0] : null;
        shockwaveSprite = SpriteLoader2D.LoadSprite("Hazards/shockwave", 50f, new Vector2(0.5f, 0.05f), false);
        shockwaveFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/shockwave", 2, 50f, new Vector2(0.5f, 0.26f), false);
        dustFrames = SpriteLoader2D.LoadSequence($"{generatedDir}/dust", 3, 42f, new Vector2(0.5f, 0.2f), false);

        if (idleFrames.Length > 0 && spriteRenderer != null)
            spriteRenderer.sprite = idleFrames[0];
    }

    private void Start()
    {
        spawnPosition = transform.position;
        floorY = spawnPosition.y;
        currentHealth = maxHealth;
        SetFacing(-1f);
        nextActionTime = Time.time + 1.0f;

        UIHelper2D.CreateWorldHealthBar(transform, bossName, new Vector3(0f, 2.35f, 0f), 1.35f,
            out healthBarCanvas, out healthText, out healthFill, DodoriaTitleColor);
        RefreshHealthUI();

        stunIconFrames = SpriteLoader2D.LoadSequence("Skills/stun", 2, 90f, new Vector2(0.5f, 0.5f), false);
        GameObject stunObj = new GameObject("DodoriaStunStars");
        stunObj.transform.SetParent(transform, false);
        stunObj.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        stunObj.transform.localScale = Vector3.one * 0.9f;
        stunStarsRenderer = stunObj.AddComponent<SpriteRenderer>();
        stunStarsRenderer.sortingOrder = 18;
        stunObj.SetActive(false);

        FindPlayer();
    }

    private void FindPlayer()
    {
        PlayerHealth2D ph = PlayerHealth2D.FindPlayer();
        if (ph != null)
        {
            playerHealth = ph;
            playerTransform = ph.transform;
        }
    }

    public void ResetForRetry()
    {
        if (hasDied)
            return;

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        ClearActiveTelegraph();

        SetBossPosition(spawnPosition);
        transform.localScale = baseScale;
        SetFacing(-1f);
        currentHealth = maxHealth;
        state = BossState.Idle;
        stunnedUntil = 0f;
        nextActionTime = Time.time + 1.0f;
        if (stunStarsRenderer != null)
            stunStarsRenderer.gameObject.SetActive(false);
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
        RefreshHealthUI();
    }

    private void Update()
    {
        if (IsDead)
            return;

        if (!combatEnabled)
        {
            state = BossState.Idle;
            TickFrames(idleFrames, 2.5f);
            return;
        }

        if (playerTransform == null)
            FindPlayer();

        if (state == BossState.Stunned)
        {
            if (Time.time >= stunnedUntil)
            {
                if (stunStarsRenderer != null)
                    stunStarsRenderer.gameObject.SetActive(false);
                state = BossState.Idle;
                nextActionTime = Time.time + 0.6f;
            }
            else
            {
                if (stunStarsRenderer != null && stunIconFrames != null && stunIconFrames.Length > 0)
                    stunStarsRenderer.sprite = stunIconFrames[Mathf.FloorToInt(Time.time * 10f) % stunIconFrames.Length];
                TickWallStunAnimation();
                return;
            }
        }

        if (state == BossState.Telegraph || state == BossState.Attack)
            return;

        UpdateApproachAndDecision();
    }

    private void UpdateApproachAndDecision()
    {
        bool hasTarget = playerTransform != null && playerHealth != null && !playerHealth.IsDead;
        if (!hasTarget)
        {
            state = BossState.Idle;
            TickFrames(idleFrames, 2.5f);
            return;
        }

        float dx = playerTransform.position.x - transform.position.x;
        float absDx = Mathf.Abs(dx);
        bool inArenaZone = playerTransform.position.x >= arenaMinX - 1.5f && absDx <= aggroRange;

        if (!inArenaZone)
        {
            state = BossState.Idle;
            float homeDx = spawnPosition.x - transform.position.x;
            if (Mathf.Abs(homeDx) > 0.25f)
            {
                SetFacing(Mathf.Sign(homeDx));
                MoveX(Mathf.Sign(homeDx) * moveSpeed);
                TickFrames(moveFrames, 5.5f);
            }
            else
            {
                SetFacing(-1f);
                TickFrames(idleFrames, 2.5f);
            }
            return;
        }

        state = BossState.Approach;
        if (absDx > 0.1f)
            SetFacing(Mathf.Sign(dx));

        if (Time.time >= nextActionTime)
        {
            AttackPattern pattern = ChooseNextPattern(absDx);
            BeginRoutine(ExecutePatternRoutine(pattern));
            return;
        }

        // Slow menacing advance
        if (absDx > 2.4f)
        {
            MoveX(Mathf.Sign(dx) * moveSpeed);
            TickFrames(moveFrames, 6f);
        }
        else
        {
            TickFrames(idleFrames, 3f);
        }
    }

    private AttackPattern ChooseNextPattern(float absDx)
    {
        // Cycle through all 3 signature attacks so the player experiences every mechanic cleanly
        AttackPattern chosen = (AttackPattern)(nextPatternIndex % 3);
        nextPatternIndex++;

        // Slightly bias toward stomp if player is hugging Dodoria while beam was picked
        if (chosen == AttackPattern.MouthBeam && absDx < 2.2f)
            chosen = AttackPattern.GroundStomp;
        return chosen;
    }

    private void BeginRoutine(IEnumerator routine)
    {
        if (activeRoutine != null)
            StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(routine);
    }

    private IEnumerator ExecutePatternRoutine(AttackPattern pattern)
    {
        switch (pattern)
        {
            case AttackPattern.BullCharge:
                yield return BullChargeRoutine();
                break;
            case AttackPattern.GroundStomp:
                yield return GroundStompRoutine();
                break;
            case AttackPattern.MouthBeam:
                yield return MouthBeamRoutine();
                break;
        }

        if (!IsDead && state != BossState.Stunned)
        {
            state = BossState.Idle;
            nextActionTime = Time.time + actionCooldown;
        }
        activeRoutine = null;
    }

    // 1. HÚC CÀN QUA KHU VỰC ĐẤU — Đâm vào vách sẽ choáng 3 giây!
    private IEnumerator BullChargeRoutine()
    {
        state = BossState.Telegraph;
        float chargeDir = playerTransform != null && Mathf.Abs(playerTransform.position.x - transform.position.x) > 0.1f
            ? Mathf.Sign(playerTransform.position.x - transform.position.x)
            : facing;
        SetFacing(chargeDir);

        FloatingText2D.Spawn(transform.position + Vector3.up * 2.25f, "CHUẨN BỊ HÚC CÀN!",
            new Color(1f, 0.35f, 0.2f, 1f), 23, 0.85f);

        // Visual telegraph: lane danger strip showing charge direction across the arena
        float laneEnd = chargeDir > 0f ? arenaMaxX : arenaMinX;
        float laneLen = Mathf.Max(1.5f, Mathf.Abs(laneEnd - transform.position.x));
        float laneCenter = (transform.position.x + laneEnd) * 0.5f;

        GameObject laneObj = new GameObject("ChargeTelegraphLane");
        laneObj.transform.position = new Vector3(laneCenter, floorY + 0.12f, 0f);
        laneObj.transform.localScale = new Vector3(laneLen, 0.24f, 1f);
        SpriteRenderer laneSr = laneObj.AddComponent<SpriteRenderer>();
        laneSr.sprite = UIHelper2D.GetWhiteSprite();
        laneSr.sortingOrder = 7;
        activeTelegraphObj = laneObj;

        const float telegraphTime = 0.90f;
        float t = 0f;
        while (t < telegraphTime)
        {
            if (state != BossState.Telegraph)
            {
                ClearActiveTelegraph();
                yield break;
            }
            t += Time.deltaTime;
            float pulse = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 15f));
            laneSr.color = new Color(1f, 0.18f, 0.15f, 0.35f + 0.45f * pulse);
            if (animator != null && animator.runtimeAnimatorController != null)
                PlayAnimatorState("Charge");
            else
                SetSpriteFrame(chargeFrames, 0);
            yield return null;
        }
        ClearActiveTelegraph();

        // Charge phase!
        state = BossState.Attack;
        bool dealtDamage = false;
        bool hitWall = false;
        float chargeElapsed = 0f;
        const float maxChargeDuration = 1.6f;

        while (chargeElapsed < maxChargeDuration && state == BossState.Attack)
        {
            chargeElapsed += Time.deltaTime;
            if (animator != null && animator.runtimeAnimatorController != null)
                PlayAnimatorState("Charge");
            else
                SetSpriteFrame(chargeFrames, Mathf.FloorToInt(chargeElapsed * 12f) % Mathf.Max(1, chargeFrames.Length));

            float nextX = transform.position.x + chargeDir * chargeSpeed * Time.deltaTime;
            if (nextX <= arenaMinX + 0.15f || nextX >= arenaMaxX - 0.15f)
            {
                SetBossPosition(new Vector3(Mathf.Clamp(nextX, arenaMinX + 0.15f, arenaMaxX - 0.15f), transform.position.y, 0f));
                hitWall = true;
                break;
            }

            SetBossPosition(new Vector3(nextX, transform.position.y, 0f));

            // Check single-hit collision with player (player can jump over since hurtbox top is floorY + 1.05!)
            if (!dealtDamage && playerTransform != null && playerHealth != null && !playerHealth.IsDead)
            {
                float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
                float playerBottomY = playerTransform.position.y;
                if (dx <= 1.05f && playerBottomY <= floorY + 1.02f)
                {
                    float knockbackDirection = Mathf.Sign(playerTransform.position.x - transform.position.x);
                    DamagePlayerAndReact(chargeDamage, knockbackDirection);
                    dealtDamage = true;
                }
            }

            yield return null;
        }

        if (hitWall && state == BossState.Attack)
        {
            // Dodoria slammed into the fortress wall -> Stunned for 3 seconds!
            FloatingText2D.Spawn(transform.position + Vector3.up * 2.2f, "ĐÂM VÀO VÁCH! CHOÁNG 3s!",
                new Color(1f, 0.92f, 0.25f, 1f), 25, 1.3f);
            ApplyWallCrashStun(wallStunDuration);
            yield break;
        }

        yield return new WaitForSeconds(0.25f);
    }

    // 2. DẬM CHÂN TẠO SÓNG XUNG KÍCH SÁT MẶT ĐẤT
    private IEnumerator GroundStompRoutine()
    {
        state = BossState.Telegraph;
        FloatingText2D.Spawn(transform.position + Vector3.up * 2.25f, "DẬM ĐẤT!",
            new Color(1f, 0.65f, 0.22f, 1f), 23, 0.75f);

        GameObject ringObj = new GameObject("StompTelegraph");
        ringObj.transform.position = new Vector3(transform.position.x, floorY + 0.1f, 0f);
        ringObj.transform.localScale = new Vector3(2.4f, 0.22f, 1f);
        SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
        ringSr.sprite = UIHelper2D.GetWhiteSprite();
        ringSr.sortingOrder = 7;
        activeTelegraphObj = ringObj;

        const float telegraphTime = 0.75f;
        float t = 0f;
        while (t < telegraphTime)
        {
            if (state != BossState.Telegraph)
            {
                ClearActiveTelegraph();
                yield break;
            }
            t += Time.deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
            ringSr.color = new Color(1f, 0.55f, 0.15f, 0.45f + 0.4f * pulse);
            SetSpriteFrame(stompFrames, 0);
            yield return null;
        }
        ClearActiveTelegraph();

        state = BossState.Attack;
        const int footContactFrame = 3;
        const float stompFrameDuration = 1f / 8f;
        bool useStompAnimator = animator != null && animator.runtimeAnimatorController != null;
        if (useStompAnimator)
        {
            PlayAnimatorState("Stomp");
            yield return new WaitForSeconds(footContactFrame * stompFrameDuration);
        }
        else
        {
            for (int frame = 0; frame < footContactFrame; frame++)
            {
                SetSpriteFrame(stompFrames, frame);
                yield return new WaitForSeconds(stompFrameDuration);
            }
            SetSpriteFrame(stompFrames, footContactFrame);
        }

        if (state != BossState.Attack)
            yield break;

        // Damage and both traveling waves begin on Stomp frame 3, the first foot-contact pose.
        if (playerTransform != null && playerHealth != null && !playerHealth.IsDead)
        {
            float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
            if (dx <= 1.55f && playerTransform.position.y <= floorY + 0.85f)
                DamagePlayerAndReact(stompDamage, Mathf.Sign(playerTransform.position.x - transform.position.x));
        }

        Vector3 stompOrigin = new Vector3(transform.position.x, floorY + 0.02f, 0f);
        GameAudio2D.Play(GameSfx2D.Shockwave, 0.85f);
        SpawnStompEffectsAndWaves(stompOrigin);

        for (int burst = 1; burst < 3; burst++)
        {
            if (!useStompAnimator)
            {
                yield return new WaitForSeconds(stompFrameDuration);
                SetSpriteFrame(stompFrames, footContactFrame + burst);
                yield return new WaitForSeconds(stompFrameDuration);
            }
            else
                yield return new WaitForSeconds(0.25f);

            if (state != BossState.Attack)
                yield break;

            SpawnStompWavePair(stompOrigin);
        }

        // Keep the final contact pose through the third wave before recovery.
        yield return new WaitForSeconds(stompFrameDuration);
    }

    private void SpawnStompEffectsAndWaves(Vector3 origin)
    {
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        if (dustFrames != null && dustFrames.Length > 0)
        {
            GameObject dust = new GameObject("DodoriaStompDustFX");
            dust.transform.position = origin;
            dust.transform.localScale = Vector3.one * 1.15f;
            SpriteRenderer dustRenderer = dust.AddComponent<SpriteRenderer>();
            dustRenderer.sprite = dustFrames[0];
            dustRenderer.sortingOrder = 12;
            if (controller != null)
            {
                Animator dustAnimator = dust.AddComponent<Animator>();
                dustAnimator.runtimeAnimatorController = controller;
                dustAnimator.Play(DustStateHash, 0, 0f);
                StartCoroutine(DestroyEffectAfter(dust, 0.5f));
            }
            else
                StartCoroutine(PlayEffectFramesThenDestroy(dustRenderer, dustFrames, 8f));
        }

        SpawnStompWavePair(origin);
    }

    private void SpawnStompWavePair(Vector3 origin)
    {
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        DodoriaShockwave2D.Spawn(origin, -1f, 6.4f, stompDamage, arenaMinX, arenaMaxX,
            shockwaveFrames, shockwaveSprite, controller);
        DodoriaShockwave2D.Spawn(origin, 1f, 6.4f, stompDamage, arenaMinX, arenaMaxX,
            shockwaveFrames, shockwaveSprite, controller);
    }

    private IEnumerator PlayEffectFramesThenDestroy(SpriteRenderer effectRenderer, Sprite[] frames, float fps)
    {
        for (int i = 0; i < frames.Length; i++)
        {
            if (effectRenderer == null)
                yield break;
            effectRenderer.sprite = frames[i];
            yield return new WaitForSeconds(1f / fps);
        }
        if (effectRenderer != null)
            Destroy(effectRenderer.gameObject);
    }

    private IEnumerator DestroyEffectAfter(GameObject effect, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (effect != null)
            Destroy(effect);
    }

    // 3. BẮN CHÙM TIA NĂNG LƯỢNG TỪ MIỆNG
    private IEnumerator MouthBeamRoutine()
    {
        state = BossState.Telegraph;
        GameAudio2D.Play(GameSfx2D.BossBeamCharge, 0.8f);
        if (playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f)
                SetFacing(Mathf.Sign(dx));
        }

        FloatingText2D.Spawn(transform.position + Vector3.up * 2.25f, "TIA NĂNG LƯỢNG!",
            new Color(1f, 0.4f, 0.92f, 1f), 23, 0.9f);

        GameObject warnRoot = new GameObject("BeamTelegraph");
        SpriteRenderer warnSr = CreateBeamLayer(warnRoot.transform, "Telegraph", 0.16f,
            new Color(1f, 0.20f, 0.80f, 0.58f), 10);
        activeTelegraphObj = warnRoot;

        const float chargeTime = 0.95f;
        float t = 0f;
        while (t < chargeTime)
        {
            if (state != BossState.Telegraph)
            {
                ClearActiveTelegraph();
                yield break;
            }
            t += Time.deltaTime;
            SetSpriteFrame(beamFrames, 0);
            float pulse = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 16f));
            Vector3 mouth = GetMouthWorldPosition();
            float endX = facing > 0f ? arenaMaxX + 0.5f : arenaMinX - 0.5f;
            PlaceBeamLayer(warnRoot.transform, mouth, endX, 0.10f + pulse * 0.08f);
            warnSr.color = new Color(1f, 0.20f, 0.80f, 0.28f + 0.36f * pulse);
            yield return null;
        }
        ClearActiveTelegraph();

        // Fire active beam (single damage instance per cast!)
        state = BossState.Attack;
        GameAudio2D.Play(GameSfx2D.BossBeamFire, 0.9f);
        SetSpriteFrame(beamFrames, 1);

        GameObject beamObj = new GameObject("DodoriaMouthBeamFX");
        SpriteRenderer rim = CreateBeamLayer(beamObj.transform, "Rim", 1.04f,
            new Color(1f, 0.12f, 0.78f, 0.88f), 13);
        SpriteRenderer glow = CreateBeamLayer(beamObj.transform, "Glow", 0.68f,
            new Color(0.76f, 0.18f, 1f, 0.98f), 14);
        SpriteRenderer core = CreateBeamLayer(beamObj.transform, "WhiteCore", 0.32f,
            new Color(1f, 0.93f, 1f, 1f), 15);
        ParticleSystem beamParticles = beamObj.AddComponent<ParticleSystem>();
        beamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule particleMain = beamParticles.main;
        particleMain.playOnAwake = false;
        particleMain.duration = 0.42f;
        particleMain.loop = true;
        particleMain.startLifetime = 0.18f;
        particleMain.startSpeed = 0.12f;
        particleMain.startSize = 0.09f;
        particleMain.startColor = new Color(1f, 0.72f, 1f, 0.9f);
        particleMain.maxParticles = 48;
        ParticleSystem.EmissionModule particleEmission = beamParticles.emission;
        particleEmission.rateOverTime = 28f;
        ParticleSystem.ShapeModule particleShape = beamParticles.shape;
        particleShape.shapeType = ParticleSystemShapeType.Box;
        particleShape.scale = new Vector3(1f, 1.2f, 0.05f);
        beamObj.GetComponent<ParticleSystemRenderer>().sortingOrder = 16;
        beamParticles.Play();
        BoxCollider2D beamCollider = beamObj.AddComponent<BoxCollider2D>();
        beamCollider.isTrigger = true;

        bool hitDealt = false;
        const float fireDuration = 0.42f;
        float f = 0f;
        while (f < fireDuration && state == BossState.Attack)
        {
            f += Time.deltaTime;
            float fade = f > 0.28f ? Mathf.Lerp(0.92f, 0f, (f - 0.28f) / 0.14f) : 0.92f;
            Vector3 mouth = GetMouthWorldPosition();
            float arenaEndX = facing > 0f ? arenaMaxX + 0.5f : arenaMinX - 0.5f;
            float endX = mouth.x + (arenaEndX - mouth.x) * BeamLengthMultiplier;
            PlaceBeamLayer(beamObj.transform, mouth, endX, 1.04f);
            beamCollider.size = new Vector2(1f, 1.04f);
            beamCollider.offset = Vector2.zero;
            beamCollider.enabled = true;
            rim.color = new Color(1f, 0.12f, 0.78f, fade);
            glow.color = new Color(0.76f, 0.18f, 1f, fade);
            core.color = new Color(1f, 0.93f, 1f, fade);

            if (!hitDealt && playerTransform != null && playerHealth != null && !playerHealth.IsDead)
            {
                Collider2D[] hits = Physics2D.OverlapBoxAll(beamCollider.bounds.center, beamCollider.bounds.size, 0f);
                foreach (Collider2D hit in hits)
                {
                    if (hit != null && hit.GetComponentInParent<PlayerHealth2D>() == playerHealth)
                    {
                        playerHealth.TakeDamage(beamDamage);
                        hitDealt = true;
                        break;
                    }
                }
            }
            yield return null;
        }

        if (beamCollider != null)
            beamCollider.enabled = false;
        Destroy(beamObj);
        yield return new WaitForSeconds(0.25f);
    }

    private void DamagePlayerAndReact(int damage, float knockbackDirection)
    {
        if (playerHealth == null || playerHealth.IsDead || damage <= 0)
            return;

        int healthBeforeHit = playerHealth.CurrentHealth;
        playerHealth.TakeDamage(damage);
        if (playerHealth.CurrentHealth >= healthBeforeHit)
            return;

        PlayerController2D playerController = playerHealth.GetComponent<PlayerController2D>();
        if (playerController != null)
            playerController.ApplyBossHitReaction(knockbackDirection);
    }

    private void ApplyWallCrashStun(float duration)
    {
        bool alreadyStunned = state == BossState.Stunned && Time.time < stunnedUntil;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        state = BossState.Stunned;
        if (!alreadyStunned)
        {
            GameAudio2D.Play(GameSfx2D.Stun, 0.8f);
            wallStunStartedAt = Time.time;
            SetSpriteFrame(stunFrames, 0);
        }
        if (stunStarsRenderer != null)
        {
            stunStarsRenderer.gameObject.SetActive(true);
            if (stunIconFrames != null && stunIconFrames.Length > 0)
                stunStarsRenderer.sprite = stunIconFrames[0];
        }
    }

    public void Stun(float duration)
    {
        if (IsDead || !combatEnabled || duration <= 0f)
            return;

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        ClearActiveTelegraph();

        ApplyWallCrashStun(duration);
        FloatingText2D.Spawn(transform.position + Vector3.up * 2.1f, "CHOÁNG!",
            new Color(1f, 0.96f, 0.35f, 1f), 23);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (IsDead || !combatEnabled || amount <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        RefreshHealthUI();
        OnBossHealthChanged?.Invoke(currentHealth, maxHealth);

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.8f, $"-{amount}",
            new Color(1f, 0.92f, 0.25f, 1f), 24);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);
        if (state != BossState.Telegraph && state != BossState.Attack && state != BossState.Stunned &&
            animator != null && animator.runtimeAnimatorController != null && hurtFrames.Length > 0)
        {
            hurtAnimationUntil = Time.time + hurtFrames.Length / 8f;
            PlayAnimatorState("Hurt");
        }
        flashRoutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.42f, 0.42f, 1f);
        yield return new WaitForSeconds(0.09f);
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
        flashRoutine = null;
    }

    private void Die()
    {
        if (hasDied)
            return;
        hasDied = true;
        combatEnabled = false;

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        ClearActiveTelegraph();
        state = BossState.Dead;

        if (stunStarsRenderer != null)
            stunStarsRenderer.gameObject.SetActive(false);
        if (bossCollider != null)
            bossCollider.enabled = false;
        if (bossBody != null)
        {
            bossBody.linearVelocity = Vector2.zero;
            bossBody.simulated = false;
        }
        if (healthBarCanvas != null)
            healthBarCanvas.SetActive(false);
        if (animator != null)
            animator.enabled = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = Color.white;
        }

        LootDrop2D.Spawn(transform.position, LootDrop2D.LootType.Gold, 500);
        LootDrop2D.Spawn(transform.position + Vector3.right * 0.45f, LootDrop2D.LootType.SenzuBean, 2);

        PlayerHealth2D player = PlayerHealth2D.FindPlayer();
        PlayerStats2D stats = player != null ? player.GetComponent<PlayerStats2D>() : null;
        if (stats != null)
            stats.AddPower(350);

        FloatingText2D.Spawn(transform.position + Vector3.up * 2.0f, $"\u0110\u00c3 H\u1ea0 {bossName}!",
            DodoriaTitleColor, 28, 1.8f);

        StartCoroutine(DeathSequenceRoutine());
    }

    private IEnumerator DeathSequenceRoutine()
    {
        // The death clip is authored at 8 FPS; only its first four poses play before Dialogue 02.
        for (int i = 0; i < 4 && i < dyingFrames.Length; i++)
        {
            if (spriteRenderer != null)
                spriteRenderer.sprite = dyingFrames[i];
            yield return new WaitForSecondsRealtime(1f / 8f);
        }

        if (dyingFrames.Length > 3 && spriteRenderer != null)
            spriteRenderer.sprite = dyingFrames[3];

        DodoriaDialogueUI2D dialogue = FindAnyObjectByType<DodoriaDialogueUI2D>();
        if (dialogue != null)
        {
            DodoriaDialogueLine[] defeatedLines =
            {
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Dodoria, "Kh\u00f4ng th\u1ec3 n\u00e0o... M\u1ed9t t\u00ean Saiyan... nh\u01b0 ng\u01b0\u01a1i... sao c\u00f3 th\u1ec3 m\u1ea1nh \u0111\u1ebfn v\u1eady...?"),
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "S\u1ee9c m\u1ea1nh kh\u00f4ng cho ng\u01b0\u01a1i quy\u1ec1n ch\u00e0 \u0111\u1ea1p l\u00ean m\u1ea1ng s\u1ed1ng c\u1ee7a ng\u01b0\u1eddi kh\u00e1c."),
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Dodoria, "Frieza... s\u1ebd kh\u00f4ng bao gi\u1edd tha th\u1ee9 cho ng\u01b0\u01a1i...!"),
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "V\u1eady th\u00ec h\u00e3y \u0111\u1ec3 h\u1eafn \u0111\u1ebfn. Ta s\u1ebd kh\u00f4ng l\u00f9i b\u01b0\u1edbc!")
            };
            yield return dialogue.PlaySequence(defeatedLines, true);
        }

        if (dyingFrames.Length > 4 && spriteRenderer != null)
            spriteRenderer.sprite = dyingFrames[4];
        yield return new WaitForSecondsRealtime(2f);

        GameObject explosion = SpawnDeathExplosion();
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
        if (bossBody != null)
            bossBody.simulated = false;
        if (explosion != null)
            yield return PlayDeathExplosion(explosion);

        if (dialogue != null)
        {
            DodoriaDialogueLine[] finalLines =
            {
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Narrator, "Goku tung đòn kết liễu. Dodoria bị đánh bại và biến mất trong vụ nổ năng lượng."),
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "Mong r\u1eb1ng s\u1ebd kh\u00f4ng c\u00f2n ai ph\u1ea3i ch\u1ecbu \u0111au kh\u1ed5 v\u00ec nh\u1eefng k\u1ebb nh\u01b0 ng\u01b0\u01a1i n\u1eefa."),
                new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "Nh\u01b0ng Frieza... c\u00f3 v\u1ebb nh\u01b0 \u0111\u00e2y m\u1edbi ch\u1ec9 l\u00e0 kh\u1edfi \u0111\u1ea7u.")
            };
            yield return dialogue.PlaySequence(finalLines);
        }

        OnDefeated?.Invoke();
        Destroy(gameObject);
    }

    private GameObject SpawnDeathExplosion()
    {
        Sprite explosionSprite = SpriteLoader2D.LoadSprite("Mobs/EliteSoldier/Effects/explosion_0", 80f,
            new Vector2(0.5f, 0.45f), false);
        if (explosionSprite == null)
            return null;

        GameObject explosion = new GameObject("DodoriaDeathExplosion");
        explosion.transform.position = transform.position;
        explosion.transform.localScale = Vector3.one * 0.85f;
        SpriteRenderer renderer = explosion.AddComponent<SpriteRenderer>();
        renderer.sprite = explosionSprite;
        renderer.sortingOrder = 14;
        return explosion;
    }

    private IEnumerator PlayDeathExplosion(GameObject explosion)
    {
        SpriteRenderer renderer = explosion.GetComponent<SpriteRenderer>();
        Vector3 startScale = explosion.transform.localScale;
        const float duration = 0.7f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            explosion.transform.localScale = Vector3.Lerp(startScale, startScale * 1.4f, progress);
            if (renderer != null)
                renderer.color = new Color(1f, 1f, 1f, 1f - progress);
            yield return null;
        }
        Destroy(explosion);
    }

    private void ClearActiveTelegraph()
    {
        if (activeTelegraphObj != null)
        {
            Destroy(activeTelegraphObj);
            activeTelegraphObj = null;
        }
    }

    private void MoveX(float deltaPerSec)
    {
        Vector3 pos = bossBody != null ? (Vector3)bossBody.position : transform.position;
        pos.x = Mathf.Clamp(pos.x + deltaPerSec * Time.deltaTime, arenaMinX, arenaMaxX);
        SetBossPosition(pos);
    }

    private void SetBossPosition(Vector3 position)
    {
        if (bossBody != null)
        {
            bossBody.position = new Vector2(position.x, position.y);
            transform.position = new Vector3(position.x, position.y, position.z);
        }
        else transform.position = position;
    }

    private void UpdateMouthFirePoint()
    {
        if (mouthFirePoint != null)
            mouthFirePoint.localPosition = new Vector3(facing * 0.10f, 1.52f, 0f);
    }

    private Vector3 GetMouthWorldPosition()
    {
        UpdateMouthFirePoint();
        return mouthFirePoint != null ? mouthFirePoint.position : transform.position + new Vector3(facing * 0.5f, 1.83f, 0f);
    }

    private static SpriteRenderer CreateBeamLayer(Transform root, string name, float height, Color color, int order)
    {
        GameObject layer = new GameObject(name);
        layer.transform.SetParent(root, false);
        SpriteRenderer sr = layer.AddComponent<SpriteRenderer>();
        sr.sprite = UIHelper2D.GetWhiteSprite();
        sr.color = color;
        sr.sortingOrder = order;
        layer.transform.localScale = new Vector3(1f, height, 1f);
        return sr;
    }

    private static void PlaceBeamLayer(Transform layer, Vector3 origin, float endX, float height)
    {
        float length = Mathf.Max(0.05f, Mathf.Abs(endX - origin.x));
        layer.position = new Vector3((origin.x + endX) * 0.5f, origin.y, origin.z);
        layer.localScale = new Vector3(length, height, 1f);
    }

    private void SetFacing(float dir)
    {
        facing = dir;
        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0f;
        UpdateMouthFirePoint();
    }

    private void TickFrames(Sprite[] seq, float fps)
    {
        if (seq == null || seq.Length == 0 || spriteRenderer == null)
        {
            if (animator != null && animator.enabled)
            {
                animator.enabled = false;
                activeAnimatorStateHash = 0;
            }
            return;
        }
        string stateName = seq == idleFrames ? "Idle" : seq == moveFrames ? "Move" : seq == stunFrames ? "Stun" : null;
        if (stateName != null && animator != null && animator.runtimeAnimatorController != null)
        {
            if (Time.time < hurtAnimationUntil)
            {
                PlayAnimatorState("Hurt");
                return;
            }
            PlayAnimatorState(stateName);
            return;
        }
        animTimer += Time.deltaTime;
        spriteRenderer.sprite = seq[Mathf.FloorToInt(animTimer * fps) % seq.Length];
    }

    private void SetSpriteFrame(Sprite[] seq, int idx)
    {
        if (animator != null && animator.enabled)
        {
            animator.enabled = false;
            activeAnimatorStateHash = 0;
        }
        if (seq == null || seq.Length == 0 || spriteRenderer == null)
            return;
        spriteRenderer.sprite = seq[Mathf.Clamp(idx, 0, seq.Length - 1)];
    }

    private void TickWallStunAnimation()
    {
        if (stunFrames == null || stunFrames.Length == 0)
            return;

        float elapsed = Time.time - wallStunStartedAt;
        int pose = elapsed < WallStunPoseDuration
            ? 0
            : elapsed < WallStunPoseDuration * 2f
                ? 1
                : 2;
        SetSpriteFrame(stunFrames, Mathf.Min(pose, stunFrames.Length - 1));
    }

    private void PlayAnimatorState(string stateName, float normalizedTime = 0f)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;
        int stateHash = GetAnimatorStateHash(stateName);
        if (stateHash == 0)
            return;
        if (!animator.enabled)
            animator.enabled = true;
        if (activeAnimatorStateHash != stateHash)
        {
            animator.Play(stateHash, 0, normalizedTime);
            activeAnimatorStateHash = stateHash;
        }
    }

    private static int GetAnimatorStateHash(string stateName)
    {
        switch (stateName)
        {
            case "Idle": return IdleStateHash;
            case "Move": return MoveStateHash;
            case "Charge": return ChargeStateHash;
            case "Beam": return BeamStateHash;
            case "Hurt": return HurtStateHash;
            case "Dying": return DyingStateHash;
            case "Stun": return StunStateHash;
            case "Stomp": return StompStateHash;
            case "Shockwave": return ShockwaveStateHash;
            case "Dust": return DustStateHash;
            default: return 0;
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

public class DodoriaShockwave2D : MonoBehaviour
{
    private float dir;
    private float speed;
    private int damage;
    private float minX;
    private float maxX;
    private bool hitPlayer;
    private float animTimer;
    private Sprite[] animationFrames;
    private SpriteRenderer waveRenderer;
    private Animator waveAnimator;
    private Rigidbody2D waveBody;
    private BoxCollider2D waveCollider;

    public static void Spawn(Vector3 position, float direction, float moveSpeed, int dmg, float arenaMinX, float arenaMaxX,
        Sprite[] frames, Sprite fallbackSprite, RuntimeAnimatorController controller)
    {
        GameObject obj = new GameObject("DodoriaShockwave");
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(1.1f, 0.5f, 1f);

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearVelocity = Vector2.right * (direction * moveSpeed);
        BoxCollider2D hitbox = obj.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        hitbox.size = new Vector2(0.75f, 0.55f);
        hitbox.offset = new Vector2(0f, 0.28f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = frames != null && frames.Length > 0 ? frames[0] : fallbackSprite != null ? fallbackSprite : UIHelper2D.GetWhiteSprite();
        sr.flipX = direction < 0f;
        sr.sortingOrder = 13;

        DodoriaShockwave2D wave = obj.AddComponent<DodoriaShockwave2D>();
        wave.dir = direction;
        wave.speed = moveSpeed;
        wave.damage = dmg;
        // Guarantee that a wave spawned beside an arena edge has a visible run-up
        // before it is retired, so neither side vanishes immediately at spawn.
        const float minimumTravelDistance = 4f;
        wave.minX = Mathf.Min(arenaMinX - 0.5f, position.x - minimumTravelDistance);
        wave.maxX = Mathf.Max(arenaMaxX + 0.5f, position.x + minimumTravelDistance);
        wave.animationFrames = frames;
        wave.waveRenderer = sr;
        wave.waveBody = body;
        wave.waveCollider = hitbox;
        if (controller != null && frames != null && frames.Length > 0)
        {
            wave.waveAnimator = obj.AddComponent<Animator>();
            wave.waveAnimator.runtimeAnimatorController = controller;
            wave.waveAnimator.Play(Animator.StringToHash("Base Layer.Shockwave"), 0, 0f);
        }
    }

    private void Update()
    {
        if (waveAnimator == null && animationFrames != null && animationFrames.Length > 1 && waveRenderer != null)
        {
            animTimer += Time.deltaTime;
            waveRenderer.sprite = animationFrames[Mathf.FloorToInt(animTimer * 8f) % animationFrames.Length];
        }

        if (!hitPlayer)
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(waveCollider.bounds.center, waveCollider.bounds.size, 0f);
            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                    continue;
                PlayerHealth2D ph = hit.GetComponentInParent<PlayerHealth2D>();
                if (ph != null && !ph.IsDead)
                {
                    // Traveling waves are the ranged part of GroundStomp, so they share its reaction.
                    int healthBeforeHit = ph.CurrentHealth;
                    ph.TakeDamage(damage);
                    if (ph.CurrentHealth < healthBeforeHit)
                    {
                        PlayerController2D playerController = ph.GetComponent<PlayerController2D>();
                        if (playerController != null)
                            playerController.ApplyBossHitReaction(dir);
                    }
                    hitPlayer = true;
                    break;
                }
            }
        }

        if (transform.position.x <= minX || transform.position.x >= maxX)
            Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        if (waveBody != null)
            waveBody.MovePosition(waveBody.position + Vector2.right * (dir * speed * Time.fixedDeltaTime));
    }
}
