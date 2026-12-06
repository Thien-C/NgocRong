using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class NPCHealth2D : MonoBehaviour, IDamageable2D
{
    [SerializeField] private string npcName = "NPC";
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private Vector3 statusOffset = new Vector3(0f, 1.15f, 0f);
    [SerializeField] private float barWidth = 1.05f;

    private int currentHealth;
    private bool isDead;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;
    private Color originalColor = Color.white;
    private Coroutine hitEffectRoutine;
    private Text healthText;
    private Image healthFill;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public Transform TargetTransform => transform;
    public event Action<int, int> OnHealthChanged;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        originalScale = transform.localScale;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        foreach (Collider2D npcCollider in GetComponentsInChildren<Collider2D>())
            npcCollider.isTrigger = true;

        OnHealthChanged += RefreshHealthUI;
        UIHelper2D.CreateWorldHealthBar(transform, npcName, statusOffset, barWidth,
            out _, out healthText, out healthFill);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, Vector2.zero);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        FloatingText2D.Spawn(transform.position + Vector3.up * 0.9f, $"-{amount}",
            new Color(1f, 0.92f, 0.3f, 1f), 22);

        if (currentHealth > 0)
        {
            if (hitEffectRoutine != null)
                StopCoroutine(hitEffectRoutine);
            hitEffectRoutine = StartCoroutine(PlayHitEffect());
        }
        else
        {
            isDead = true;
            Destroy(gameObject);
        }
    }

    private void RefreshHealthUI(int health, int maximum)
    {
        if (healthText != null)
            healthText.text = $"{health}/{maximum}";
        if (healthFill != null)
            healthFill.fillAmount = maximum > 0 ? (float)health / maximum : 0f;
    }

    private IEnumerator PlayHitEffect()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.38f, 0.32f, 1f);
        transform.localScale = Vector3.Scale(originalScale, new Vector3(1.15f, 0.88f, 1f));
        yield return new WaitForSeconds(0.09f);
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
        transform.localScale = originalScale;
        hitEffectRoutine = null;
    }
}
