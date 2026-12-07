using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerAnimator2D : MonoBehaviour
{
    public enum ActionOverride
    {
        None,
        Attack,
        ChargeKi,
        KameCharge,
        KameFire
    }

    private class AnimationSet
    {
        public Sprite[] idle;
        public Sprite[] walk;
        public Sprite[] jump;
        public Sprite[] fly;
        public Sprite[] kick;
        public Sprite[] punch;
        public Sprite[] charge;
        public Sprite[] kameCharge;
        public Sprite[] kameFire;
    }

    [SerializeField] private float framesPerSecond = 9f;
    private const float KidPpu = 68f;
    private static readonly Vector2 KidPivot = new Vector2(0.5f, 6f / 64f);
    private const float ApePpu = 225f;
    private static readonly Vector2 ApePivot = new Vector2(0.5f, 32f / 320f);

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer auraBodyRenderer;
    private SpriteRenderer auraGroundRenderer;
    private Material defaultSpriteMaterial;
    private Material solidWhiteMaterial;

    private AnimationSet kidSet;
    private AnimationSet apeSet;
    private AnimationSet activeSet;
    private bool isApeForm;

    private Sprite[] auraBodyFrames;
    private Sprite[] auraGroundFrames;

    private Sprite[][] bossHitFrames;
    private static readonly float[] BossHitPhaseDurations = { 0.15f, 0.40f, 0.18f, 0.17f, 0.05f, 0.60f, 0.40f, 0.05f };
    private bool bossHitSequenceActive;
    private float bossHitSequenceTime;

    private Sprite[] activeOverrideFrames;
    private ActionOverride currentOverride = ActionOverride.None;
    private float overrideRemaining;
    private bool overrideLoop;
    private float animationTime;
    private float auraTime;

    public float AttackFramesPerSecond => Mathf.Max(1f, framesPerSecond);

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            defaultSpriteMaterial = spriteRenderer.sharedMaterial;

        Shader whiteShader = Shader.Find("NRO/SolidWhiteSprite");
        if (whiteShader == null)
            whiteShader = Shader.Find("GUI/Text Shader");
        if (whiteShader != null)
            solidWhiteMaterial = new Material(whiteShader);

        kidSet = LoadAnimationSet("NROPlayer", KidPpu, KidPivot, 4, 6, 4, 4);
        apeSet = LoadAnimationSet("NROApe", ApePpu, ApePivot, 3, 2, 2, 2);
        activeSet = kidSet;

        auraBodyFrames = SpriteLoader2D.LoadSequence("Aura/aura_body", 4, 280f, new Vector2(0.5f, 0.15f), false);
        auraGroundFrames = SpriteLoader2D.LoadSequence("Aura/aura_ground", 4, 240f, new Vector2(0.5f, 0.35f), false);

        LoadBossHitFrames();

        CreateAuraRenderers();
    }

    private static AnimationSet LoadAnimationSet(string folder, float ppu, Vector2 pivot,
        int idleCount, int jumpCount, int flyCount, int chargeCount)
    {
        return new AnimationSet
        {
            idle = SpriteLoader2D.LoadSequence($"{folder}/idle", idleCount, ppu, pivot, false),
            walk = SpriteLoader2D.LoadSequence($"{folder}/walk", 4, ppu, pivot, false),
            jump = SpriteLoader2D.LoadSequence($"{folder}/jump", jumpCount, ppu, pivot, false),
            fly = SpriteLoader2D.LoadSequence($"{folder}/fly", flyCount, ppu, pivot, false),
            kick = SpriteLoader2D.LoadSequence($"{folder}/attack", 4, ppu, pivot, false),
            punch = SpriteLoader2D.LoadSequence($"{folder}/punch", 4, ppu, pivot, false),
            charge = SpriteLoader2D.LoadSequence($"{folder}/charge", chargeCount, ppu, pivot, false),
            kameCharge = SpriteLoader2D.LoadSequence($"{folder}/kame_charge", 2, ppu, pivot, false),
            kameFire = SpriteLoader2D.LoadSequence($"{folder}/kame_fire", 2, ppu, pivot, false)
        };
    }

    public void SetApeForm(bool ape)
    {
        isApeForm = ape;
        activeSet = ape && apeSet != null && apeSet.idle.Length > 0 ? apeSet : kidSet;
        ClearSkillOverride();
    }

    public void SetSolidWhite(bool enabled)
    {
        if (spriteRenderer == null)
            return;

        if (enabled && solidWhiteMaterial != null)
        {
            spriteRenderer.material = solidWhiteMaterial;
            spriteRenderer.color = Color.white;
        }
        else if (defaultSpriteMaterial != null)
        {
            spriteRenderer.material = defaultSpriteMaterial;
            spriteRenderer.color = Color.white;
        }
    }

    private void CreateAuraRenderers()
    {
        GameObject bodyObj = new GameObject("PlayerAuraBody");
        bodyObj.transform.SetParent(transform, false);
        bodyObj.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        bodyObj.transform.localScale = Vector3.one * 0.55f;
        auraBodyRenderer = bodyObj.AddComponent<SpriteRenderer>();
        auraBodyRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        auraBodyRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        bodyObj.SetActive(false);

        GameObject groundObj = new GameObject("PlayerAuraGround");
        groundObj.transform.SetParent(transform, false);
        groundObj.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        groundObj.transform.localScale = Vector3.one * 0.85f;
        auraGroundRenderer = groundObj.AddComponent<SpriteRenderer>();
        auraGroundRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        auraGroundRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        groundObj.SetActive(false);
    }

    public Sprite[] ChooseRandomAttack()
    {
        return Random.Range(0, 2) == 0 ? activeSet.punch : activeSet.kick;
    }

    public void PlayAttack(Sprite[] frames, float duration)
    {
        currentOverride = ActionOverride.Attack;
        activeOverrideFrames = frames;
        overrideLoop = false;
        overrideRemaining = duration;
        animationTime = 0f;
    }

    public void PlaySkillState(ActionOverride state, float duration, bool loop = false)
    {
        if (currentOverride == state && loop && overrideRemaining > 0.02f)
        {
            overrideRemaining = duration;
            return;
        }

        currentOverride = state;
        overrideLoop = loop;
        overrideRemaining = duration;
        animationTime = 0f;
        switch (state)
        {
            case ActionOverride.ChargeKi:
                activeOverrideFrames = activeSet.charge;
                break;
            case ActionOverride.KameCharge:
                activeOverrideFrames = activeSet.kameCharge;
                break;
            case ActionOverride.KameFire:
                activeOverrideFrames = activeSet.kameFire;
                break;
            default:
                activeOverrideFrames = null;
                currentOverride = ActionOverride.None;
                break;
        }
    }

    public void ClearSkillOverride()
    {
        currentOverride = ActionOverride.None;
        overrideRemaining = 0f;
        activeOverrideFrames = null;
    }

    public void PlayBossHitSequence()
    {
        if (isApeForm)
            return;

        if (bossHitFrames == null || bossHitFrames.Length != BossHitPhaseDurations.Length)
            LoadBossHitFrames();

        for (int i = 0; i < bossHitFrames.Length; i++)
        {
            if (bossHitFrames[i] == null || bossHitFrames[i].Length == 0)
                return;
        }

        currentOverride = ActionOverride.None;
        activeOverrideFrames = null;
        overrideRemaining = 0f;
        animationTime = 0f;
        bossHitSequenceTime = 0f;
        bossHitSequenceActive = true;
        if (spriteRenderer != null)
            spriteRenderer.sprite = bossHitFrames[0][0];
    }

    private void LoadBossHitFrames()
    {
        bossHitFrames = new[]
        {
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/hitreaction", 1, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/knockback", 3, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/flying", 3, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/falling", 1, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/groundimpact", 1, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/lyingdown", 7, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/gettingup", 3, KidPpu, KidPivot, false),
            SpriteLoader2D.LoadSequence("NROPlayer/Knockback/Frames/recovery", 1, KidPpu, KidPivot, false)
        };
    }

    public void Tick(float horizontal, bool grounded, bool isFlying, bool isChargingKi)
    {
        if (spriteRenderer == null || activeSet == null)
            return;

        if (bossHitSequenceActive)
        {
            TickBossHitSequence();
            UpdateAura(false, false, false);
            if (bossHitSequenceActive)
                return;
        }

        if (overrideRemaining > 0f)
        {
            overrideRemaining = Mathf.Max(0f, overrideRemaining - Time.deltaTime);
            if (overrideRemaining <= 0f)
                currentOverride = ActionOverride.None;
        }

        Sprite[] frames;
        bool loop;

        if (currentOverride != ActionOverride.None && activeOverrideFrames != null && activeOverrideFrames.Length > 0)
        {
            frames = activeOverrideFrames;
            loop = overrideLoop;
        }
        else if (isChargingKi && activeSet.charge.Length > 0)
        {
            frames = activeSet.charge;
            loop = true;
        }
        else if (isFlying && activeSet.fly.Length > 0)
        {
            animationTime += Time.deltaTime;
            int flyIndex = isApeForm
                ? (Mathf.Abs(horizontal) > 0.01f ? Mathf.Min(1, activeSet.fly.Length - 1) : 0)
                : Mathf.FloorToInt(animationTime * 15f) % activeSet.fly.Length;
            spriteRenderer.sprite = activeSet.fly[flyIndex];
            UpdateAura(isFlying, isChargingKi, false);
            return;
        }
        else if (!grounded && activeSet.jump.Length > 0)
        {
            frames = activeSet.jump;
            loop = activeSet.jump.Length > 2;
        }
        else if (Mathf.Abs(horizontal) > 0.01f && activeSet.walk.Length > 0)
        {
            frames = activeSet.walk;
            loop = true;
        }
        else
        {
            frames = activeSet.idle;
            loop = true;
        }

        if (frames != null && frames.Length > 0)
        {
            animationTime += Time.deltaTime;
            int frameIndex = Mathf.FloorToInt(animationTime * AttackFramesPerSecond);
            frameIndex = loop ? frameIndex % frames.Length : Mathf.Min(frameIndex, frames.Length - 1);
            spriteRenderer.sprite = frames[frameIndex];
        }

        UpdateAura(isFlying, isChargingKi, currentOverride == ActionOverride.KameCharge);
    }

    private void TickBossHitSequence()
    {
        bossHitSequenceTime += Time.deltaTime;
        float totalDuration = 0f;
        for (int i = 0; i < BossHitPhaseDurations.Length; i++)
            totalDuration += BossHitPhaseDurations[i];
        if (bossHitSequenceTime >= totalDuration)
        {
            bossHitSequenceActive = false;
            return;
        }

        float phaseStart = 0f;
        for (int phase = 0; phase < bossHitFrames.Length; phase++)
        {
            float duration = BossHitPhaseDurations[phase];
            if (bossHitSequenceTime < phaseStart + duration)
            {
                Sprite[] frames = bossHitFrames[phase];
                float phaseTime = Mathf.Clamp(bossHitSequenceTime - phaseStart, 0f, duration);
                int frame = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(phaseTime / duration * frames.Length));
                spriteRenderer.sprite = frames[frame];
                return;
            }
            phaseStart += duration;
        }

        bossHitSequenceActive = false;
    }

    private void UpdateAura(bool isFlying, bool isChargingKi, bool isKameCharging)
    {
        if (auraBodyRenderer == null || auraGroundRenderer == null)
            return;

        bool showBody = (isFlying || isChargingKi || isKameCharging || isApeForm) && auraBodyFrames.Length > 0;
        bool showGround = isChargingKi && auraGroundFrames.Length > 0;

        auraBodyRenderer.gameObject.SetActive(showBody);
        auraGroundRenderer.gameObject.SetActive(showGround);

        if (!showBody && !showGround)
            return;

        auraTime += Time.deltaTime;
        int idx = Mathf.FloorToInt(auraTime * 12f);
        float formMult = isApeForm ? 1.5f : 1f;

        if (showBody)
        {
            auraBodyRenderer.sprite = auraBodyFrames[idx % auraBodyFrames.Length];
            auraBodyRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
            if (isChargingKi)
            {
                auraBodyRenderer.color = new Color(1f, 0.92f, 0.35f, 0.85f);
                auraBodyRenderer.transform.localScale = Vector3.one * (0.62f * formMult);
            }
            else if (isKameCharging)
            {
                auraBodyRenderer.color = new Color(0.35f, 0.88f, 1f, 0.85f);
                auraBodyRenderer.transform.localScale = Vector3.one * (0.58f * formMult);
            }
            else if (isApeForm && !isFlying)
            {
                auraBodyRenderer.color = new Color(1f, 0.38f, 0.2f, 0.42f);
                auraBodyRenderer.transform.localScale = Vector3.one * 0.86f;
            }
            else
            {
                auraBodyRenderer.color = new Color(0.75f, 0.95f, 1f, 0.55f);
                auraBodyRenderer.transform.localScale = Vector3.one * (0.48f * formMult);
            }
        }

        if (showGround)
        {
            auraGroundRenderer.sprite = auraGroundFrames[idx % auraGroundFrames.Length];
            auraGroundRenderer.color = new Color(1f, 0.9f, 0.35f, 0.85f);
            auraGroundRenderer.transform.localScale = Vector3.one * (0.85f * formMult);
            auraGroundRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        }
    }
}
