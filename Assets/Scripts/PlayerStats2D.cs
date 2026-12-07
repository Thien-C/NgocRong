using System;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth2D))]
public class PlayerStats2D : MonoBehaviour
{
    [SerializeField] private float maxKi = 100f;
    [SerializeField] private int startingSenzuBeans = 5;
    [SerializeField] private long startingPower = 1200;
    [SerializeField] private int baseMeleeDamage = 12;
    [SerializeField] private int kamehamehaDamage = 55;
    [SerializeField] private float kamehamehaKiCost = 25f;
    [SerializeField] private float kamehamehaCooldown = 2.5f;
    [SerializeField] private float apeDuration = 18f;
    [SerializeField] private float apeKiCost = 30f;
    [SerializeField] private float apeCooldown = 25f;
    [SerializeField] private float solarKiCost = 20f;
    [SerializeField] private float solarCooldown = 12f;
    [SerializeField] private float solarStunDuration = 3f;

    private PlayerHealth2D health;
    private float currentKi;
    private float kameCooldownRemaining;
    private float apeTimeRemaining;
    private float apeCooldownRemaining;
    private float solarCooldownRemaining;
    private Vector3 respawnPosition;
    private float kiRegenBuffer;
    private float hpRegenBuffer;

    public float CurrentKi => currentKi;
    public float MaxKi => maxKi;
    public int Gold { get; private set; }
    public long Power { get; private set; }
    public int SenzuCount { get; private set; }
    public bool IsApeForm { get; private set; }
    public Vector3 RespawnPosition => respawnPosition;
    public float ApeTimeRemaining => apeTimeRemaining;
    public float ApeCooldown => apeCooldown;
    public float ApeCooldownRemaining => apeCooldownRemaining;
    public float ApeKiCost => apeKiCost;
    public float SolarCooldown => solarCooldown;
    public float SolarCooldownRemaining => solarCooldownRemaining;
    public float SolarKiCost => solarKiCost;
    public float SolarStunDuration => solarStunDuration;
    public int MeleeDamage => IsApeForm ? Mathf.RoundToInt(baseMeleeDamage * 2.5f) : baseMeleeDamage;
    public int KameDamage => IsApeForm ? Mathf.RoundToInt(kamehamehaDamage * 2f) : kamehamehaDamage;
    public float KameKiCost => kamehamehaKiCost;
    public float KameCooldown => kamehamehaCooldown;
    public float KameCooldownRemaining => kameCooldownRemaining;
    public bool IsKameUnlocked => GameProgress2D.IsKameUnlocked;
    public bool IsEnergyRegenUnlocked => GameProgress2D.IsEnergyRegenUnlocked;
    public bool IsDead => health != null && health.IsDead;

    public event Action OnStatsChanged;
    public event Action<bool> OnApeFormChanged;

    private void Awake()
    {
        health = GetComponent<PlayerHealth2D>();
        maxKi = Mathf.Max(10f, maxKi);
        currentKi = maxKi;
        SenzuCount = Mathf.Max(0, startingSenzuBeans);
        Power = startingPower;
        respawnPosition = transform.position;
    }

    private void Start()
    {
        respawnPosition = transform.position;
        GameProgress2D.OnProgressChanged += NotifyChanged;
        NotifyChanged();
    }

    private void OnDestroy()
    {
        GameProgress2D.OnProgressChanged -= NotifyChanged;
    }

    private void Update()
    {
        bool changed = false;

        if (kameCooldownRemaining > 0f)
        {
            kameCooldownRemaining = Mathf.Max(0f, kameCooldownRemaining - Time.deltaTime);
            changed = true;
        }

        if (apeCooldownRemaining > 0f)
        {
            apeCooldownRemaining = Mathf.Max(0f, apeCooldownRemaining - Time.deltaTime);
            changed = true;
        }

        if (solarCooldownRemaining > 0f)
        {
            solarCooldownRemaining = Mathf.Max(0f, solarCooldownRemaining - Time.deltaTime);
            changed = true;
        }

        if (IsApeForm)
        {
            apeTimeRemaining = Mathf.Max(0f, apeTimeRemaining - Time.deltaTime);
            changed = true;
            if (apeTimeRemaining <= 0f)
                EndApeForm(true);
        }

        if (changed)
            NotifyChanged();
    }

    public bool TryConsumeKi(float amount)
    {
        if (IsDead || currentKi < amount)
            return false;

        currentKi = Mathf.Max(0f, currentKi - amount);
        NotifyChanged();
        return true;
    }

    public float DrainKiContinuous(float amount)
    {
        if (IsDead || currentKi <= 0f)
            return 0f;

        float drained = Mathf.Min(currentKi, amount);
        currentKi = Mathf.Max(0f, currentKi - drained);
        NotifyChanged();
        return drained;
    }

    public void RestoreKi(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        float before = currentKi;
        currentKi = Mathf.Min(maxKi, currentKi + amount);
        if (!Mathf.Approximately(before, currentKi))
            NotifyChanged();
    }

    public void RegenerateVitality(float hpPerSecond, float kiPerSecond, float dt)
    {
        if (IsDead)
            return;

        kiRegenBuffer += kiPerSecond * dt;
        if (kiRegenBuffer >= 1f)
        {
            int kiGain = Mathf.FloorToInt(kiRegenBuffer);
            kiRegenBuffer -= kiGain;
            RestoreKi(kiGain);
        }

        hpRegenBuffer += hpPerSecond * dt;
        if (hpRegenBuffer >= 1f)
        {
            int hpGain = Mathf.FloorToInt(hpRegenBuffer);
            hpRegenBuffer -= hpGain;
            if (health != null && health.CurrentHealth < health.MaxHealth)
                health.Heal(hpGain);
        }
    }

    public bool CanCastKamehameha()
    {
        return IsKameUnlocked && !IsDead && kameCooldownRemaining <= 0f && currentKi >= kamehamehaKiCost;
    }

    public bool CanUseEnergyRegen()
    {
        return IsEnergyRegenUnlocked && !IsDead;
    }

    public void SetRespawnPosition(Vector3 position)
    {
        respawnPosition = position;
    }

    public void StartKamehamehaCooldown()
    {
        kameCooldownRemaining = kamehamehaCooldown;
        NotifyChanged();
    }

    public bool CanTransformApe()
    {
        return !GameProgress2D.AreAdvancedSkillsLocked && !IsDead && !IsApeForm &&
               apeCooldownRemaining <= 0f && currentKi >= apeKiCost;
    }

    public bool CanCastSolarFlare()
    {
        return !GameProgress2D.AreAdvancedSkillsLocked && !IsDead &&
               solarCooldownRemaining <= 0f && currentKi >= solarKiCost;
    }

    public bool TryBeginSolarFlare()
    {
        if (!CanCastSolarFlare())
            return false;

        currentKi = Mathf.Max(0f, currentKi - solarKiCost);
        solarCooldownRemaining = solarCooldown;
        NotifyChanged();
        return true;
    }

    public bool TryBeginApeTransform()
    {
        if (!CanTransformApe())
            return false;

        currentKi = Mathf.Max(0f, currentKi - apeKiCost);
        IsApeForm = true;
        apeTimeRemaining = apeDuration;
        apeCooldownRemaining = apeCooldown;
        if (health != null)
            health.Heal(Mathf.RoundToInt(health.MaxHealth * 0.3f));
        OnApeFormChanged?.Invoke(true);
        NotifyChanged();
        return true;
    }

    public void EndApeForm(bool showPopup)
    {
        if (!IsApeForm)
            return;

        IsApeForm = false;
        apeTimeRemaining = 0f;
        OnApeFormChanged?.Invoke(false);
        if (showPopup)
            FloatingText2D.Spawn(transform.position + Vector3.up * 1.4f, "Hết thời gian Hóa Khỉ",
                new Color(1f, 0.78f, 0.35f, 1f), 20);
        NotifyChanged();
    }

    public bool UseSenzuBean()
    {
        if (IsDead || SenzuCount <= 0)
            return false;

        bool needsHp = health != null && health.CurrentHealth < health.MaxHealth;
        bool needsKi = currentKi < maxKi - 0.5f;
        if (!needsHp && !needsKi)
        {
            FloatingText2D.Spawn(transform.position + Vector3.up * 1.1f, "HP/KI đang đầy!",
                new Color(0.8f, 0.95f, 1f, 1f), 20);
            return false;
        }

        SenzuCount--;
        if (health != null)
            health.RestoreFull();
        currentKi = maxKi;
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.1f, "Đậu thần! +Đầy HP/KI",
            new Color(0.35f, 1f, 0.45f, 1f), 24);
        NotifyChanged();
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
            return;
        Gold += amount;
        NotifyChanged();
    }

    public void AddSenzuBean(int amount = 1)
    {
        if (amount <= 0)
            return;
        SenzuCount += amount;
        NotifyChanged();
    }

    public void AddPower(long amount)
    {
        if (amount <= 0)
            return;
        Power += amount;
        NotifyChanged();
    }

    public void ReviveAtSpawn()
    {
        EndApeForm(false);
        if (health != null)
            health.RestoreFull();
        currentKi = maxKi;
        kameCooldownRemaining = 0f;
        apeCooldownRemaining = 0f;
        solarCooldownRemaining = 0f;
        transform.position = respawnPosition;

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
            body.linearVelocity = Vector2.zero;

        FloatingText2D.Spawn(transform.position + Vector3.up * 1.1f, "Hồi sinh!",
            new Color(0.4f, 0.95f, 1f, 1f), 26);
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        OnStatsChanged?.Invoke();
    }
}
