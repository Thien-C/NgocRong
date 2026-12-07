using System.Collections;
using UnityEngine;

public class FallingRockSpawner2D : MonoBehaviour
{
    [SerializeField] private float waveInterval = 3.6f;
    [SerializeField] private float warningDuration = 1.25f;
    [SerializeField] private float fallSpeed = 11.5f;
    [SerializeField] private int rockDamage = 18;
    [SerializeField] private float activationMargin = 7.5f;

    private float nextWaveTime;
    private Transform playerTransform;
    private PlayerHealth2D playerHealth;
    private SpriteRenderer activeMapBounds;

    private void Start()
    {
        nextWaveTime = Time.time + 1.4f;
        FindPlayer();
    }

    private void FindPlayer()
    {
        PlayerHealth2D ph = PlayerHealth2D.FindPlayer();
        if (ph != null)
        {
            playerHealth = ph;
            playerTransform = ph.transform;
            ResolveActiveMapSettings();
        }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        if (playerHealth != null && playerHealth.IsDead)
            return;

        ResolveActiveMapSettings();
        if (activeMapBounds != null && !activeMapBounds.bounds.Contains(transform.position))
            return;

        if (Time.time < nextWaveTime)
            return;

        float px = playerTransform.position.x;
        float mapMinX = activeMapBounds != null ? activeMapBounds.bounds.min.x + 1.5f : px - activationMargin;
        float mapMaxX = activeMapBounds != null ? activeMapBounds.bounds.max.x - 1.5f : px + activationMargin;
        float minX = Mathf.Max(mapMinX, px - activationMargin);
        float maxX = Mathf.Min(mapMaxX, px + activationMargin);
        if (maxX < minX)
        {
            nextWaveTime = Time.time + 0.6f;
            return;
        }

        nextWaveTime = Time.time + waveInterval;
        int rockCount = Random.Range(1, 3);
        float spawnY = activeMapBounds != null ? activeMapBounds.bounds.max.y + 2f : 5.2f;
        float rayStartY = activeMapBounds != null ? activeMapBounds.bounds.max.y + 1f : 1.5f;
        float rayDistance = activeMapBounds != null ? activeMapBounds.bounds.size.y + 10f : 12f;
        float fallbackLandY = activeMapBounds != null ? activeMapBounds.bounds.min.y : -8f;
        float previousX = float.NegativeInfinity;
        for (int i = 0; i < rockCount; i++)
        {
            float x = Random.Range(minX, maxX);
            for (int attempt = 0; attempt < 5 && Mathf.Abs(x - previousX) < 1.5f; attempt++)
                x = Random.Range(minX, maxX);
            previousX = x;
            float delay = i * 0.35f;
            StartCoroutine(SpawnRockWithDelay(x, spawnY, rayStartY, rayDistance, fallbackLandY, delay));
        }
    }

    private void ResolveActiveMapSettings()
    {
        if (playerTransform == null)
            return;

        if (activeMapBounds != null && activeMapBounds.bounds.Contains(playerTransform.position))
            return;

        activeMapBounds = MapSceneHelper2D.FindMapBoundsRendererContaining(playerTransform.position);
    }

    private IEnumerator SpawnRockWithDelay(float worldX, float spawnY, float rayStartY,
        float rayDistance, float fallbackLandY, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        float landY = FindLandingY(worldX, rayStartY, rayDistance, fallbackLandY);
        FallingRock2D.Spawn(worldX, spawnY, landY, warningDuration, fallSpeed, rockDamage);
    }

    private static float FindLandingY(float worldX, float rayStartY, float rayDistance, float fallbackLandY)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(worldX, rayStartY), Vector2.down, rayDistance);
        float highestY = fallbackLandY;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
                continue;
            if (hit.collider.GetComponentInParent<PlayerController2D>() != null)
                continue;
            if (hit.point.y > highestY)
                highestY = hit.point.y;
        }
        return highestY;
    }
}

public class FallingRock2D : MonoBehaviour
{
    private enum RockSize
    {
        Small,
        Medium,
        Large
    }

    private const string ResourceRoot = "Hazards/FallingRock";
    private const float PixelsPerUnit = 80f;
    private const float DamageRadius = 0.56f;
    private const float ContactOffset = 0.35f;
    private const float ImpactFps = 12f;
    private const float DustFps = 10f;

    private static RuntimeAnimatorController sharedAnimatorController;
    private static Sprite[] sharedImpactFrames;
    private static Sprite[] sharedDustFrames;
    private static Sprite[] sharedFragmentSprites;

    private float startY;
    private float landY;
    private float warningDuration;
    private float fallSpeed;
    private int damage;
    private bool hitPlayer;
    private RockSize rockSize;
    private Sprite rockSprite;
    private Sprite warningSprite;

    public static void Spawn(float worldX, float spawnY, float targetLandY, float warnTime, float speed, int dmg)
    {
        GameObject obj = new GameObject("FallingRock");
        obj.transform.position = new Vector3(worldX, targetLandY, 0f);
        FallingRock2D rock = obj.AddComponent<FallingRock2D>();
        rock.startY = spawnY;
        rock.landY = targetLandY;
        rock.warningDuration = Mathf.Max(0.75f, warnTime);
        rock.fallSpeed = Mathf.Max(5f, speed);
        rock.damage = dmg;
        rock.rockSize = (RockSize)Random.Range(0, 3);
        rock.Begin();
    }

    private void Begin()
    {
        string sizeName = rockSize.ToString();
        rockSprite = SpriteLoader2D.LoadSprite($"{ResourceRoot}/Frames/Falling_{sizeName}_0",
            PixelsPerUnit, new Vector2(0.5f, 0.5f), false);
        warningSprite = SpriteLoader2D.LoadSprite("Hazards/warning", 64f, new Vector2(0.5f, 0.5f), false);
        if (sharedAnimatorController == null)
            sharedAnimatorController = Resources.Load<RuntimeAnimatorController>($"{ResourceRoot}/Animations/FallingRock");
        if (sharedImpactFrames == null)
            sharedImpactFrames = SpriteLoader2D.LoadSequence($"{ResourceRoot}/Frames/Rock_Impact", 6,
                PixelsPerUnit, new Vector2(0.5f, 0f), false);
        if (sharedDustFrames == null)
            sharedDustFrames = SpriteLoader2D.LoadSequence($"{ResourceRoot}/Frames/Rock_Dust", 6,
                PixelsPerUnit, new Vector2(0.5f, 0f), false);
        if (sharedFragmentSprites == null)
            sharedFragmentSprites = SpriteLoader2D.LoadSequence($"{ResourceRoot}/Effects/Rock_Fragment", 3,
                PixelsPerUnit, new Vector2(0.5f, 0.5f), false);
        StartCoroutine(SequenceRoutine());
    }

    private IEnumerator SequenceRoutine()
    {
        // 1. Clear visual telegraph on landing spot + vertical danger shaft
        GameObject warnRoot = new GameObject("RockWarningTelegraph");
        warnRoot.transform.SetParent(transform, false);

        GameObject zoneMarker = new GameObject("DangerZone");
        zoneMarker.transform.SetParent(warnRoot.transform, false);
        zoneMarker.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        zoneMarker.transform.localScale = new Vector3(1.15f, 0.14f, 1f);
        SpriteRenderer zoneSr = zoneMarker.AddComponent<SpriteRenderer>();
        zoneSr.sprite = UIHelper2D.GetWhiteSprite();
        zoneSr.sortingOrder = 8;

        GameObject guideLine = new GameObject("DangerColumn");
        guideLine.transform.SetParent(warnRoot.transform, false);
        float colHeight = Mathf.Max(2f, startY - landY);
        guideLine.transform.localPosition = new Vector3(0f, colHeight * 0.5f, 0f);
        guideLine.transform.localScale = new Vector3(0.08f, colHeight, 1f);
        SpriteRenderer lineSr = guideLine.AddComponent<SpriteRenderer>();
        lineSr.sprite = UIHelper2D.GetWhiteSprite();
        lineSr.sortingOrder = 7;

        GameObject iconObj = new GameObject("WarningIcon");
        iconObj.transform.SetParent(warnRoot.transform, false);
        iconObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        iconObj.transform.localScale = Vector3.one * 0.9f;
        SpriteRenderer iconSr = iconObj.AddComponent<SpriteRenderer>();
        iconSr.sprite = warningSprite != null ? warningSprite : UIHelper2D.GetWhiteSprite();
        iconSr.sortingOrder = 16;

        float elapsed = 0f;
        while (elapsed < warningDuration)
        {
            elapsed += Time.deltaTime;
            float pulse = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(elapsed * 14f));
            zoneSr.color = new Color(1f, 0.22f, 0.12f, 0.45f + 0.45f * pulse);
            lineSr.color = new Color(1f, 0.4f, 0.15f, 0.18f + 0.22f * pulse);
            iconSr.color = new Color(1f, 0.92f, 0.7f, 0.5f + 0.5f * pulse);
            iconObj.transform.localScale = Vector3.one * (0.85f + 0.18f * pulse);
            yield return null;
        }

        // 2. Rock falls from sky
        GameAudio2D.Play(GameSfx2D.RockFall, 0.8f);
        GameObject boulderObj = new GameObject("BoulderBody");
        boulderObj.transform.SetParent(transform, false);
        boulderObj.transform.position = new Vector3(transform.position.x, startY, 0f);
        SpriteRenderer rockSr = boulderObj.AddComponent<SpriteRenderer>();
        rockSr.sortingOrder = 14;
        rockSr.sprite = rockSprite != null ? rockSprite : UIHelper2D.GetWhiteSprite();
        Animator rockAnimator = boulderObj.AddComponent<Animator>();
        if (sharedAnimatorController != null)
        {
            rockAnimator.runtimeAnimatorController = sharedAnimatorController;
            rockAnimator.Play($"Falling_{rockSize}", 0, 0f);
        }

        float fallVelocity = 0f;
        while (boulderObj.transform.position.y > landY + ContactOffset)
        {
            float dt = Time.deltaTime;
            fallVelocity = Mathf.Min(fallSpeed, fallVelocity + 24f * dt);
            Vector3 p = boulderObj.transform.position;
            p.y -= fallVelocity * dt;
            boulderObj.transform.position = p;

            CheckPlayerHit(p);
            yield return null;
        }

        Destroy(warnRoot);
        Vector3 impactPosition = new Vector3(transform.position.x, landY, 0f);
        GameAudio2D.Play(GameSfx2D.RockImpact, 0.9f);
        SpawnAnimatedEffect("RockImpactEffect", "Rock_Impact", impactPosition, GetImpactScale(),
            sharedImpactFrames, ImpactFps, 15);
        SpawnRockFragments(impactPosition);
        Destroy(boulderObj);

        float impactDuration = sharedImpactFrames != null && sharedImpactFrames.Length > 0
            ? (sharedImpactFrames.Length + 1f) / ImpactFps
            : 0.1f;
        yield return new WaitForSeconds(impactDuration);

        SpawnAnimatedEffect("RockDustEffect", "Rock_Dust", impactPosition,
            GetImpactScale(), sharedDustFrames, DustFps, 14);

        float dustDuration = sharedDustFrames != null && sharedDustFrames.Length > 0
            ? (sharedDustFrames.Length + 1f) / DustFps
            : 0.1f;
        yield return new WaitForSeconds(dustDuration);
        Destroy(gameObject);
    }

    private float GetImpactScale()
    {
        switch (rockSize)
        {
            case RockSize.Small: return 0.5f;
            case RockSize.Medium: return 0.58f;
            default: return 0.68f;
        }
    }

    private void SpawnAnimatedEffect(string objectName, string stateName, Vector3 position, float scale,
        Sprite[] fallbackFrames, float fps, int sortingOrder)
    {
        GameObject effect = new GameObject(objectName);
        effect.transform.position = position;
        effect.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = sortingOrder;
        if (fallbackFrames != null && fallbackFrames.Length > 0)
            renderer.sprite = fallbackFrames[0];

        Animator animator = effect.AddComponent<Animator>();
        if (sharedAnimatorController != null)
        {
            animator.runtimeAnimatorController = sharedAnimatorController;
            animator.Play(stateName, 0, 0f);
        }
        else if (fallbackFrames != null && fallbackFrames.Length > 0)
        {
            StartCoroutine(AnimateEffectFallback(renderer, effect, fallbackFrames, fps));
        }

        float lifetime = fallbackFrames != null && fallbackFrames.Length > 0
            ? (fallbackFrames.Length + 1f) / fps
            : 0.1f;
        Destroy(effect, lifetime);
    }

    private System.Collections.IEnumerator AnimateEffectFallback(SpriteRenderer renderer, GameObject effect,
        Sprite[] frames, float fps)
    {
        for (int i = 0; i < frames.Length && effect != null; i++)
        {
            if (renderer != null)
                renderer.sprite = frames[i];
            yield return new WaitForSeconds(1f / fps);
        }
    }

    private void SpawnRockFragments(Vector3 position)
    {
        if (sharedFragmentSprites == null || sharedFragmentSprites.Length == 0)
            return;

        float speed = rockSize == RockSize.Small ? 1.7f : rockSize == RockSize.Medium ? 2.2f : 2.8f;
        for (int i = 0; i < sharedFragmentSprites.Length; i++)
        {
            Sprite fragmentSprite = sharedFragmentSprites[i];
            if (fragmentSprite == null)
                continue;

            float side = i == 1 ? 0f : (i == 0 ? -1f : 1f);
            Vector2 velocity = new Vector2(side * speed, speed * (i == 1 ? 0.8f : 0.55f));
            GameObject fragment = new GameObject("RockVisualFragment");
            fragment.transform.position = position;
            SpriteRenderer renderer = fragment.AddComponent<SpriteRenderer>();
            renderer.sprite = fragmentSprite;
            renderer.sortingOrder = 16;
            FallingRockFragmentVisual2D visual = fragment.AddComponent<FallingRockFragmentVisual2D>();
            visual.Initialize(velocity, side == 0f ? -120f : side * 240f);
        }
    }

    private void CheckPlayerHit(Vector3 boulderWorldPos)
    {
        if (hitPlayer)
            return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(boulderWorldPos, DamageRadius);
        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;
            PlayerHealth2D ph = hit.GetComponentInParent<PlayerHealth2D>();
            if (ph != null && !ph.IsDead)
            {
                ph.TakeDamage(damage);
                hitPlayer = true;
                return;
            }
        }
    }
}

public class FallingRockFragmentVisual2D : MonoBehaviour
{
    private Vector2 velocity;
    private float angularVelocity;
    private float elapsed;
    private const float Lifetime = 0.62f;
    private SpriteRenderer spriteRenderer;

    public void Initialize(Vector2 initialVelocity, float initialAngularVelocity)
    {
        velocity = initialVelocity;
        angularVelocity = initialAngularVelocity;
        spriteRenderer = GetComponent<SpriteRenderer>();
        Destroy(gameObject, Lifetime);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        velocity += Physics2D.gravity * (0.75f * dt);
        transform.position += (Vector3)(velocity * dt);
        transform.Rotate(0f, 0f, angularVelocity * dt);

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = Mathf.Clamp01(1f - elapsed / Lifetime);
            spriteRenderer.color = color;
        }
    }
}
