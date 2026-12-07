using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerAnimator2D))]
public class PlayerCombat2D : MonoBehaviour
{
    [SerializeField] private float attackRange = 0.85f;
    [SerializeField] private float attackForwardOffset = 0.55f;
    [SerializeField] private LayerMask npcLayerMask = ~0;
    [SerializeField] private float swingEffectScale = 1.4f;
    [SerializeField] private float impactEffectScale = 0.7f;
    [SerializeField] private float pixelsPerUnit = 64f;

    private PlayerAnimator2D animator;
    private PlayerMovement2D movement;
    private PlayerStats2D stats;
    private SpriteRenderer spriteRenderer;
    private CapsuleCollider2D capsuleCollider;

    private Sprite[] swingFrames;
    private Sprite impactSprite;
    private Sprite[] kameBallFrames;
    private Sprite[] kameAuraFrames;
    private Sprite[] apeRoarFrames;
    private Sprite apeSmokeSprite;
    private Sprite moonSprite;

    private readonly List<Collider2D> hitResults = new List<Collider2D>(12);
    private readonly HashSet<IDamageable2D> damagedTargets = new HashSet<IDamageable2D>();
    private readonly List<GameObject> swingPool = new List<GameObject>(3);
    private readonly List<GameObject> impactPool = new List<GameObject>(2);
    private readonly List<GameObject> apeRoarPool = new List<GameObject>(2);
    private Transform poolRoot;
    private KamehamehaBeam2D kameBeam;
    private GameObject kameChargeOrb;
    private GameObject kameChargeAura;
    private SpriteRenderer kameChargeAuraRenderer;
    private GameObject activeTransformMoon;
    private GameObject activeTransformSmoke;
    private float nextMeleeTime;
    private float nextLockedNoticeTime;
    private bool stunLocked;

    public bool IsBusy { get; private set; }
    public bool IsChargingKi { get; private set; }

    public void SetStunLocked(bool locked)
    {
        if (locked && !stunLocked)
            GameAudio2D.Play(GameSfx2D.Stun, 0.75f);
        stunLocked = locked;
        if (locked)
            CancelForStun();
    }

    public void CancelForStun()
    {
        stunLocked = true;
        StopAllCoroutines();
        IsBusy = false;
        IsChargingKi = false;

        if (kameChargeOrb != null)
            kameChargeOrb.SetActive(false);
        if (kameChargeAura != null)
            kameChargeAura.SetActive(false);
        if (kameBeam != null)
            kameBeam.gameObject.SetActive(false);
        if (activeTransformMoon != null)
            Destroy(activeTransformMoon);
        if (activeTransformSmoke != null)
            Destroy(activeTransformSmoke);
        activeTransformMoon = null;
        activeTransformSmoke = null;

        SetPoolInactive(swingPool);
        SetPoolInactive(impactPool);
        SetPoolInactive(apeRoarPool);
        if (animator != null)
        {
            animator.SetSolidWhite(false);
            animator.ClearSkillOverride();
        }
    }

    private static void SetPoolInactive(List<GameObject> pool)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
                pool[i].SetActive(false);
        }
    }

    private void Awake()
    {
        animator = GetComponent<PlayerAnimator2D>();
        movement = GetComponent<PlayerMovement2D>();
        stats = GetComponent<PlayerStats2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        capsuleCollider = GetComponent<CapsuleCollider2D>();

        swingFrames = SpriteLoader2D.LoadSequence("CombatFX/wind", 3, pixelsPerUnit, new Vector2(0.5f, 0.5f), false);
        impactSprite = SpriteLoader2D.LoadSprite("CombatFX/impact", pixelsPerUnit, new Vector2(0.5f, 0.5f), false);
        kameBallFrames = SpriteLoader2D.LoadSequence("Skills/kame_ball", 6, 220f, new Vector2(0.5f, 0.5f), false);
        kameAuraFrames = SpriteLoader2D.LoadSequence("Skills/kame_aura", 7, 220f, new Vector2(0.5f, 0.5f), false);
        apeRoarFrames = SpriteLoader2D.LoadSequence("CombatFX/ape_roar", 2, 160f, new Vector2(0.5f, 0.5f), false);
        apeSmokeSprite = SpriteLoader2D.LoadSprite("Skills/ape_smoke", 150f, new Vector2(0.5f, 0.1f), false);
        moonSprite = SpriteLoader2D.LoadSprite("Skills/moon", 100f, new Vector2(0.5f, 0.5f), false);

        if (stats != null)
            stats.OnApeFormChanged += HandleApeFormChanged;

        GameObject root = new GameObject("CombatEffectPool");
        root.transform.SetParent(transform.parent, true);
        poolRoot = root.transform;
        PrewarmPool(swingPool, "SwingEffect", Mathf.Max(2, swingFrames.Length));
        PrewarmPool(impactPool, "ImpactEffect", 2);
        PrewarmPool(apeRoarPool, "ApeRoarEffect", 2);

        GameObject beamObj = new GameObject("KamehamehaBeam");
        beamObj.transform.SetParent(poolRoot, false);
        kameBeam = beamObj.AddComponent<KamehamehaBeam2D>();

        kameChargeOrb = new GameObject("KameChargeOrb");
        kameChargeOrb.transform.SetParent(transform, false);
        SpriteRenderer orbSr = kameChargeOrb.AddComponent<SpriteRenderer>();
        orbSr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 2 : 10;
        kameChargeOrb.SetActive(false);

        if (kameAuraFrames != null && kameAuraFrames.Length > 0)
        {
            kameChargeAura = new GameObject("KameChargeAura");
            kameChargeAura.transform.SetParent(transform, false);
            kameChargeAura.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            kameChargeAuraRenderer = kameChargeAura.AddComponent<SpriteRenderer>();
            kameChargeAuraRenderer.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 1 : 4;
            kameChargeAura.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (stats != null)
            stats.OnApeFormChanged -= HandleApeFormChanged;
    }

    private void HandleApeFormChanged(bool isApe)
    {
        if (animator != null)
            animator.SetApeForm(isApe);

        if (capsuleCollider != null)
        {
            if (isApe)
            {
                capsuleCollider.size = new Vector2(0.48f, 0.86f);
                capsuleCollider.offset = new Vector2(0f, 0.43f);
            }
            else
            {
                capsuleCollider.size = new Vector2(0.30f, 0.50f);
                capsuleCollider.offset = new Vector2(0f, 0.25f);
            }
        }
    }

    public void Attack(float facingDirection)
    {
        if (stunLocked || IsBusy || IsChargingKi || animator == null || Time.time < nextMeleeTime)
            return;

        nextMeleeTime = Time.time + 0.22f;
        GameAudio2D.Play(GameSfx2D.PunchSwing, 0.78f);
        Sprite[] attackFrames = animator.ChooseRandomAttack();
        float duration = attackFrames.Length > 0 ? attackFrames.Length / animator.AttackFramesPerSecond : 0.25f;
        animator.PlayAttack(attackFrames, duration);
        StartCoroutine(PlaySwingEffect(facingDirection));
        if (stats != null && stats.IsApeForm && apeRoarFrames != null && apeRoarFrames.Length > 0)
            StartCoroutine(PlayApeRoarEffect(facingDirection));

        int damage = stats != null ? stats.MeleeDamage : 12;
        if (PerformMeleeHit(facingDirection, damage, out Vector3 impactPoint))
        {
            GameAudio2D.Play(GameSfx2D.PunchHit, 0.75f);
            StartCoroutine(PlayImpactEffect(impactPoint));
            if (stats != null)
                stats.AddPower(stats.IsApeForm ? 30 : 15);
        }
    }

    public void TryCastKamehameha(float facingDirection)
    {
        if (stats == null)
            stats = GetComponent<PlayerStats2D>();

        if (stunLocked || IsBusy || IsChargingKi || stats == null)
            return;

        if (!GameProgress2D.IsKameUnlocked || !stats.IsKameUnlocked)
        {
            NotifyLockedSkill("Chưa mở khóa Kame! (Hoàn thành Màn 1)");
            return;
        }

        if (!stats.CanCastKamehameha())
        {
            string reason = stats.KameCooldownRemaining > 0f
                ? $"Chờ {stats.KameCooldownRemaining:0.0}s"
                : "Không đủ KI!";
            FloatingText2D.Spawn(transform.position + Vector3.up * 1.1f, reason,
                new Color(1f, 0.75f, 0.25f, 1f), 20);
            return;
        }

        if (!stats.TryConsumeKi(stats.KameKiCost))
            return;

        stats.StartKamehamehaCooldown();
        StartCoroutine(KamehamehaRoutine(facingDirection));
    }

    public void NotifyLockedEnergyRegen()
    {
        NotifyLockedSkill("Chưa mở khóa Tái tạo năng lượng! (Hạ Dodoria)");
    }

    private void NotifyLockedSkill(string message)
    {
        if (Time.time < nextLockedNoticeTime)
            return;
        nextLockedNoticeTime = Time.time + 0.75f;
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.15f, message,
            new Color(1f, 0.52f, 0.35f, 1f), 20, 1.1f);
    }

    public void TryTransformApe()
    {
        if (stunLocked || IsBusy || IsChargingKi || stats == null)
            return;

        if (GameProgress2D.AreAdvancedSkillsLocked)
        {
            NotifyLockedSkill("Hóa Khỉ sẽ được mở khóa sau các Boss tiếp theo.");
            return;
        }

        if (!stats.CanTransformApe())
        {
            string reason = stats.IsApeForm
                ? $"Đang Hóa Khỉ ({stats.ApeTimeRemaining:0}s)"
                : (stats.ApeCooldownRemaining > 0f
                    ? $"Hóa Khỉ chờ {stats.ApeCooldownRemaining:0.0}s"
                    : "Không đủ KI!");
            FloatingText2D.Spawn(transform.position + Vector3.up * 1.2f, reason,
                new Color(1f, 0.72f, 0.25f, 1f), 20);
            return;
        }

        StartCoroutine(TransformApeRoutine());
    }

    public void TryCastSolarFlare()
    {
        if (stunLocked || IsBusy || IsChargingKi || stats == null)
            return;

        if (GameProgress2D.AreAdvancedSkillsLocked)
        {
            NotifyLockedSkill("Thái Dương Hạ San sẽ được mở khóa sau các Boss tiếp theo.");
            return;
        }

        if (!stats.CanCastSolarFlare())
        {
            string reason = stats.SolarCooldownRemaining > 0f
                ? $"Thái dương chờ {stats.SolarCooldownRemaining:0.0}s"
                : "Không đủ KI!";
            FloatingText2D.Spawn(transform.position + Vector3.up * 1.2f, reason,
                new Color(1f, 0.92f, 0.45f, 1f), 20);
            return;
        }

        if (!stats.TryBeginSolarFlare())
            return;

        StartCoroutine(SolarFlareRoutine());
    }

    private IEnumerator SolarFlareRoutine()
    {
        IsBusy = true;
        if (movement != null)
            movement.SetMovementLocked(true);

        bool ape = stats != null && stats.IsApeForm;
        animator.PlaySkillState(PlayerAnimator2D.ActionOverride.ChargeKi, 0.7f, true);
        animator.SetSolidWhite(true);
        FloatingText2D.Spawn(transform.position + Vector3.up * (ape ? 2.15f : 1.3f),
            "THÁI DƯƠNG HẠ SAN!!", Color.white, 26, 1.0f);

        yield return new WaitForSeconds(0.16f);
        PlayerStatusHUD2D.TriggerScreenFlash(2);
        yield return new WaitForSeconds(0.42f);

        StunEnemiesInSight(stats != null ? stats.SolarStunDuration : 3f);

        yield return new WaitForSeconds(0.14f);
        animator.SetSolidWhite(false);
        animator.ClearSkillOverride();
        if (movement != null)
            movement.SetMovementLocked(false);
        IsBusy = false;
    }

    private void StunEnemiesInSight(float duration)
    {
        Camera cam = Camera.main;
        MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>();
        int stunnedCount = 0;

        foreach (MonoBehaviour mb in behaviours)
        {
            if (mb is not IStunnable2D stunnable || stunnable.IsDead || stunnable.TargetTransform == null)
                continue;

            if (IsTransformInSight(cam, stunnable.TargetTransform))
            {
                stunnable.Stun(duration);
                stunnedCount++;
            }
        }

        if (stunnedCount > 0 && stats != null)
            stats.AddPower(stunnedCount * 20);
    }

    private bool IsTransformInSight(Camera cam, Transform target)
    {
        if (cam != null)
        {
            Vector3 vp = cam.WorldToViewportPoint(target.position + Vector3.up * 0.5f);
            return vp.z > 0f && vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f;
        }
        return Vector2.Distance(transform.position, target.position) <= 12f;
    }

    private IEnumerator TransformApeRoutine()
    {
        IsBusy = true;
        if (movement != null)
            movement.SetMovementLocked(true);

        animator.PlaySkillState(PlayerAnimator2D.ActionOverride.ChargeKi, 0.45f, true);
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.45f, "BIẾN KHỈ KHỔNG LỒ!!",
            new Color(1f, 0.42f, 0.2f, 1f), 26, 1.1f);

        GameObject moonObj = null;
        if (moonSprite != null)
        {
            moonObj = new GameObject("FullMoonFX");
            activeTransformMoon = moonObj;
            moonObj.transform.position = transform.position + new Vector3(0f, 3.0f, 0f);
            moonObj.transform.localScale = Vector3.one * 1.4f;
            SpriteRenderer moonSr = moonObj.AddComponent<SpriteRenderer>();
            moonSr.sprite = moonSprite;
            moonSr.sortingOrder = 14;
        }

        yield return new WaitForSeconds(0.32f);

        GameObject smokeObj = null;
        if (apeSmokeSprite != null)
        {
            smokeObj = new GameObject("ApeSmokeFX");
            activeTransformSmoke = smokeObj;
            smokeObj.transform.position = transform.position;
            smokeObj.transform.localScale = Vector3.one * 2.2f;
            SpriteRenderer smokeSr = smokeObj.AddComponent<SpriteRenderer>();
            smokeSr.sprite = apeSmokeSprite;
            smokeSr.sortingOrder = 16;
            smokeSr.color = new Color(1f, 0.96f, 0.9f, 0.95f);
        }

        stats.TryBeginApeTransform();
        yield return new WaitForSeconds(0.28f);

        if (smokeObj != null)
            Destroy(smokeObj);
        if (moonObj != null)
            Destroy(moonObj);
        activeTransformSmoke = null;
        activeTransformMoon = null;

        animator.ClearSkillOverride();
        if (movement != null)
            movement.SetMovementLocked(false);
        IsBusy = false;
    }

    public void UpdateKiCharge(bool chargeHeld)
    {
        if (stats == null)
            stats = GetComponent<PlayerStats2D>();

        if (stunLocked)
        {
            IsChargingKi = false;
            if (movement != null)
                movement.SetMovementLocked(true);
            return;
        }

        if (IsBusy || !GameProgress2D.IsEnergyRegenUnlocked || (stats != null && !stats.IsEnergyRegenUnlocked))
        {
            IsChargingKi = false;
            return;
        }

        IsChargingKi = chargeHeld;
        if (movement != null)
            movement.SetMovementLocked(IsChargingKi);

        if (IsChargingKi && stats != null)
            stats.RegenerateVitality(12f, 24f, Time.deltaTime);
    }

    private IEnumerator KamehamehaRoutine(float facingDirection)
    {
        IsBusy = true;
        GameAudio2D.Play(GameSfx2D.KameCharge, 0.85f);
        if (movement != null)
            movement.SetMovementLocked(true);

        bool ape = stats != null && stats.IsApeForm;
        const float chargeDuration = 0.36f;
        animator.PlaySkillState(PlayerAnimator2D.ActionOverride.KameCharge, chargeDuration, true);
        FloatingText2D.Spawn(transform.position + Vector3.up * (ape ? 2.1f : 1.25f), "KA...ME...HA...",
            new Color(0.45f, 0.92f, 1f, 1f), 22, 0.6f);

        if (kameChargeAura != null)
            kameChargeAura.SetActive(true);

        if (kameChargeOrb != null && kameBallFrames.Length > 0)
        {
            kameChargeOrb.SetActive(true);
            kameChargeOrb.transform.localPosition = new Vector3(-facingDirection * 0.06f, ape ? 0.34f : 0.19f, 0f);
            SpriteRenderer orbSr = kameChargeOrb.GetComponent<SpriteRenderer>();

            float t = 0f;
            while (t < chargeDuration)
            {
                t += Time.deltaTime;
                int f = Mathf.FloorToInt((t / chargeDuration) * kameBallFrames.Length * 2f) % kameBallFrames.Length;
                orbSr.sprite = kameBallFrames[f];
                float s = Mathf.Lerp(0.25f, ape ? 0.8f : 0.55f, t / chargeDuration);
                kameChargeOrb.transform.localScale = Vector3.one * s;
                UpdateKameChargeAura(t, chargeDuration);
                yield return null;
            }
            kameChargeOrb.SetActive(false);
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < chargeDuration)
            {
                elapsed += Time.deltaTime;
                UpdateKameChargeAura(elapsed, chargeDuration);
                yield return null;
            }
        }
        if (kameChargeAura != null)
            kameChargeAura.SetActive(false);

        const float fireDuration = 0.46f;
        animator.PlaySkillState(PlayerAnimator2D.ActionOverride.KameFire, fireDuration, true);
        GameAudio2D.Play(GameSfx2D.KameFire, 0.9f);
        Vector3 beamOrigin = transform.position + new Vector3(facingDirection * (ape ? 0.68f : 0.38f), ape ? 0.88f : 0.50f, 0f);
        int damage = stats != null ? stats.KameDamage : 55;
        yield return StartCoroutine(kameBeam.FireRoutine(beamOrigin, facingDirection, damage, stats));

        animator.ClearSkillOverride();
        if (movement != null)
            movement.SetMovementLocked(false);
        IsBusy = false;
    }

    private void UpdateKameChargeAura(float elapsed, float duration)
    {
        if (kameChargeAuraRenderer == null || kameAuraFrames == null || kameAuraFrames.Length == 0)
            return;

        float progress = Mathf.Clamp01(elapsed / duration);
        int frame = Mathf.FloorToInt(progress * kameAuraFrames.Length * 2f) % kameAuraFrames.Length;
        kameChargeAuraRenderer.sprite = kameAuraFrames[frame];
        kameChargeAuraRenderer.color = new Color(0.72f, 0.93f, 1f, Mathf.Lerp(0.5f, 0.9f, progress));
        float scale = Mathf.Lerp(0.8f, 1.35f, progress) + Mathf.Sin(elapsed * 24f) * 0.05f;
        kameChargeAura.transform.localScale = Vector3.one * scale;
    }

    private bool PerformMeleeHit(float facingDirection, int damage, out Vector3 impactPoint)
    {
        bool ape = stats != null && stats.IsApeForm;
        float offset = ape ? attackForwardOffset * 1.45f : attackForwardOffset;
        float range = ape ? attackRange * 1.45f : attackRange;
        float height = ape ? 0.88f : 0.55f;

        Vector2 center = (Vector2)transform.position + Vector2.right * facingDirection * offset + Vector2.up * height;
        hitResults.Clear();
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(npcLayerMask);
        filter.useTriggers = true;
        Physics2D.OverlapCircle(center, range, filter, hitResults);

        damagedTargets.Clear();
        impactPoint = Vector3.zero;
        bool didHit = false;
        foreach (Collider2D hit in hitResults)
        {
            if (hit == null || hit.gameObject == gameObject)
                continue;

            IDamageable2D target = hit.GetComponentInParent<IDamageable2D>();
            if (target != null && !target.IsDead && damagedTargets.Add(target))
            {
                target.TakeDamage(damage, Vector2.right * facingDirection);
                if (!didHit)
                {
                    impactPoint = hit.ClosestPoint(center);
                    didHit = true;
                }
            }
        }
        return didHit;
    }

    private void PrewarmPool(List<GameObject> pool, string objectName, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject effect = new GameObject(objectName);
            effect.transform.SetParent(poolRoot, false);
            effect.AddComponent<SpriteRenderer>();
            effect.SetActive(false);
            pool.Add(effect);
        }
    }

    private GameObject GetPooledEffect(List<GameObject> pool, string objectName)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].activeSelf)
                return pool[i];
        }
        PrewarmPool(pool, objectName, 1);
        return pool[pool.Count - 1];
    }

    private void ConfigureEffect(GameObject effect, Sprite sprite, Vector3 position, float scale, int orderOffset)
    {
        effect.transform.position = position;
        effect.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = effect.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteRenderer != null)
        {
            sr.sortingLayerID = spriteRenderer.sortingLayerID;
            sr.sortingOrder = spriteRenderer.sortingOrder + orderOffset;
        }
        effect.SetActive(true);
    }

    private IEnumerator PlaySwingEffect(float facingDirection)
    {
        if (swingFrames == null || swingFrames.Length == 0)
            yield break;

        bool ape = stats != null && stats.IsApeForm;
        Vector3 origin = transform.position + new Vector3(facingDirection * (ape ? attackForwardOffset * 1.4f : attackForwardOffset), ape ? 0.92f : 0.65f, 0f);
        GameObject effect = GetPooledEffect(swingPool, "SwingEffect");
        ConfigureEffect(effect, swingFrames[0], origin, ape ? swingEffectScale * 1.5f : swingEffectScale, 2);
        SpriteRenderer sr = effect.GetComponent<SpriteRenderer>();
        sr.flipX = facingDirection < 0f;
        sr.color = ape ? new Color(1f, 0.55f, 0.25f, 0.95f) : new Color(1f, 0.92f, 0.58f, 0.95f);

        float frameDuration = Mathf.Max(0.025f, 0.16f / swingFrames.Length);
        for (int i = 0; i < swingFrames.Length; i++)
        {
            if (effect == null)
                yield break;
            sr.sprite = swingFrames[i];
            effect.transform.position = origin + new Vector3(facingDirection * i * 0.06f, i * 0.025f, 0f);
            yield return new WaitForSeconds(frameDuration);
        }
        if (effect != null)
            effect.SetActive(false);
    }

    private IEnumerator PlayApeRoarEffect(float facingDirection)
    {
        if (apeRoarFrames == null || apeRoarFrames.Length == 0)
            yield break;

        Vector3 startPos = transform.position + new Vector3(facingDirection * 1.1f, 0.95f, 0f);
        GameObject effect = GetPooledEffect(apeRoarPool, "ApeRoarEffect");
        ConfigureEffect(effect, apeRoarFrames[0], startPos, 1.15f, 4);

        SpriteRenderer sr = effect.GetComponent<SpriteRenderer>();
        sr.flipX = facingDirection < 0f;

        const float duration = 0.24f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (effect == null)
                yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int idx = t < 0.5f ? 0 : Mathf.Min(1, apeRoarFrames.Length - 1);
            sr.sprite = apeRoarFrames[idx];
            effect.transform.position = startPos + Vector3.right * (facingDirection * Mathf.Lerp(0f, 1.2f, t));
            effect.transform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.45f, t);
            float alpha = t > 0.55f ? Mathf.Lerp(0.95f, 0f, (t - 0.55f) / 0.45f) : 0.95f;
            sr.color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }

        if (effect != null)
            effect.SetActive(false);
    }

    private IEnumerator PlayImpactEffect(Vector3 position)
    {
        if (impactSprite == null)
            yield break;

        GameObject effect = GetPooledEffect(impactPool, "ImpactEffect");
        ConfigureEffect(effect, impactSprite, position, impactEffectScale, 3);
        effect.GetComponent<SpriteRenderer>().color = new Color(1f, 0.82f, 0.35f, 1f);
        yield return new WaitForSeconds(0.12f);
        if (effect != null)
            effect.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        PlayerMovement2D move = GetComponent<PlayerMovement2D>();
        float facing = move != null ? move.FacingDirection : 1f;
        Gizmos.color = Color.red;
        Vector3 center = transform.position + Vector3.right * facing * attackForwardOffset + Vector3.up * 0.55f;
        Gizmos.DrawWireSphere(center, attackRange);
    }
}
