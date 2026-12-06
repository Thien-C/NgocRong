using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KamehamehaBeam2D : MonoBehaviour
{
    private const float BeamPpu = 280f;
    private const float MaxRange = 8.5f;
    private const float BeamRadius = 0.65f;

    private Sprite[] muzzleFrames;
    private Sprite[] beamFrames;
    private Sprite[] tipFrames;
    private Sprite hitSprite;

    private SpriteRenderer muzzleRenderer;
    private SpriteRenderer beamRenderer;
    private SpriteRenderer tipRenderer;

    private void Awake()
    {
        muzzleFrames = SpriteLoader2D.LoadSequence("Skills/kame_muzzle", 4, BeamPpu, new Vector2(0.15f, 0.5f), false);
        beamFrames = SpriteLoader2D.LoadSequence("Skills/kame_beam", 4, BeamPpu, new Vector2(0.5f, 0.5f), false);
        tipFrames = SpriteLoader2D.LoadSequence("Skills/kame_tip", 4, BeamPpu, new Vector2(0.5f, 0.5f), false);
        hitSprite = SpriteLoader2D.LoadSprite("Skills/kame_hit", 128f, new Vector2(0.5f, 0.5f), false);

        muzzleRenderer = CreatePart("Muzzle", 12);
        beamRenderer = CreatePart("Beam", 11);
        tipRenderer = CreatePart("Tip", 12);
        gameObject.SetActive(false);
    }

    private SpriteRenderer CreatePart(string partName, int order)
    {
        GameObject child = new GameObject(partName);
        child.transform.SetParent(transform, false);
        SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        return sr;
    }

    public IEnumerator FireRoutine(Vector3 origin, float facingDirection, int damage, PlayerStats2D stats)
    {
        gameObject.SetActive(true);
        transform.position = origin;
        bool flip = facingDirection < 0f;
        muzzleRenderer.flipX = flip;
        beamRenderer.flipX = flip;
        tipRenderer.flipX = flip;

        float beamLength = MaxRange;
        List<IDamageable2D> targetsHit = FindTargetsInBeam(origin, facingDirection, MaxRange);
        for (int i = 0; i < targetsHit.Count; i++)
        {
            IDamageable2D target = targetsHit[i];
            if (target == null || target.IsDead)
                continue;
            target.TakeDamage(damage, Vector2.right * facingDirection);
            if (stats != null)
                stats.AddPower(50);
            StartCoroutine(SpawnHitBurst(target.TargetTransform.position + Vector3.up * 0.45f));
        }

        float elapsed = 0f;
        const float duration = 0.46f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            int idx = Mathf.Clamp(Mathf.FloorToInt(progress * 8f) % 4, 0, 3);

            float currentLen = Mathf.Lerp(1.8f, beamLength, Mathf.Clamp01(progress * 3.2f));
            float fadeAlpha = progress > 0.75f ? Mathf.Lerp(1f, 0f, (progress - 0.75f) / 0.25f) : 1f;
            Color tint = new Color(1f, 1f, 1f, fadeAlpha);

            if (muzzleFrames.Length > 0)
            {
                muzzleRenderer.sprite = muzzleFrames[idx % muzzleFrames.Length];
                muzzleRenderer.color = tint;
                muzzleRenderer.transform.localPosition = new Vector3(facingDirection * 0.25f, 0f, 0f);
            }

            if (beamFrames.Length > 0)
            {
                Sprite bSprite = beamFrames[idx % beamFrames.Length];
                beamRenderer.sprite = bSprite;
                beamRenderer.color = tint;
                float unitW = bSprite.bounds.size.x;
                float scaleX = unitW > 0.01f ? currentLen / unitW : currentLen;
                beamRenderer.transform.localScale = new Vector3(scaleX, 1f, 1f);
                beamRenderer.transform.localPosition = new Vector3(facingDirection * (0.35f + currentLen * 0.5f), 0f, 0f);
            }

            if (tipFrames.Length > 0)
            {
                tipRenderer.sprite = tipFrames[idx % tipFrames.Length];
                tipRenderer.color = tint;
                tipRenderer.transform.localPosition = new Vector3(facingDirection * (0.35f + currentLen), 0f, 0f);
            }

            yield return null;
        }

        gameObject.SetActive(false);
    }

    private List<IDamageable2D> FindTargetsInBeam(Vector3 origin, float facingDirection, float length)
    {
        Vector2 boxCenter = (Vector2)origin + Vector2.right * (facingDirection * length * 0.5f);
        Vector2 boxSize = new Vector2(length, BeamRadius * 2f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);

        HashSet<IDamageable2D> unique = new HashSet<IDamageable2D>();
        List<IDamageable2D> list = new List<IDamageable2D>(8);
        foreach (Collider2D col in hits)
        {
            if (col == null)
                continue;
            IDamageable2D target = col.GetComponentInParent<IDamageable2D>();
            if (target != null && !target.IsDead && unique.Add(target))
                list.Add(target);
        }
        return list;
    }

    private IEnumerator SpawnHitBurst(Vector3 pos)
    {
        if (hitSprite == null)
            yield break;

        GameObject burst = new GameObject("KameHitBurst");
        burst.transform.position = pos;
        burst.transform.localScale = Vector3.one * 0.75f;
        SpriteRenderer sr = burst.AddComponent<SpriteRenderer>();
        sr.sprite = hitSprite;
        sr.sortingOrder = 15;
        sr.color = new Color(0.75f, 0.96f, 1f, 1f);

        yield return new WaitForSeconds(0.18f);
        Destroy(burst);
    }
}
