using UnityEngine;

public class Level2Manager2D : MonoBehaviour
{
    [SerializeField] private float arenaTriggerX = 12.6f;
    [SerializeField] private float arenaGateX = 11.2f;
    [SerializeField] private DodoriaBoss2D dodoriaBoss;
    [SerializeField] private LevelPortal2D nextLevelPortal;

    private BoxCollider2D arenaGateCollider;
    private SpriteRenderer arenaGateVisual;
    private PlayerHealth2D playerHealth;
    private Transform playerTransform;
    private bool bossFightActive;
    private bool victoryHandled;

    private void Start()
    {
        GameProgress2D.InitializeForScene("Level_02");

        if (dodoriaBoss == null)
            dodoriaBoss = FindAnyObjectByType<DodoriaBoss2D>();
        if (nextLevelPortal == null)
            nextLevelPortal = FindAnyObjectByType<LevelPortal2D>();

        CreateArenaGate();

        if (dodoriaBoss != null)
        {
            dodoriaBoss.OnDefeated += HandleDodoriaDefeated;
            dodoriaBoss.OnBossHealthChanged += HandleDodoriaHealthChanged;
        }

        PlayerHealth2D ph = FindAnyObjectByType<PlayerHealth2D>();
        if (ph != null)
        {
            playerHealth = ph;
            playerTransform = ph.transform;
            playerHealth.OnDied += HandlePlayerDied;
        }

        PlayerStatusHUD2D.ShowBanner("MÀN 2: HẺM NÚI TRỌNG LỰC — Vượt hẻm núi, lưu Checkpoint và hạ Boss Dodoria!", 4.0f);
    }

    private void OnDestroy()
    {
        if (dodoriaBoss != null)
        {
            dodoriaBoss.OnDefeated -= HandleDodoriaDefeated;
            dodoriaBoss.OnBossHealthChanged -= HandleDodoriaHealthChanged;
        }
        if (playerHealth != null)
            playerHealth.OnDied -= HandlePlayerDied;
        PlayerStatusHUD2D.HideBossBar();
    }

    private void CreateArenaGate()
    {
        GameObject gateObj = new GameObject("FortressArenaGate");
        gateObj.transform.SetParent(transform, false);
        gateObj.transform.position = new Vector3(arenaGateX, -1.0f, 0f);
        gateObj.transform.localScale = new Vector3(0.32f, 6.0f, 1f);

        arenaGateVisual = gateObj.AddComponent<SpriteRenderer>();
        arenaGateVisual.sprite = UIHelper2D.GetWhiteSprite();
        arenaGateVisual.color = new Color(1f, 0.25f, 0.28f, 0.58f);
        arenaGateVisual.sortingOrder = 6;
        arenaGateVisual.enabled = false;

        arenaGateCollider = gateObj.AddComponent<BoxCollider2D>();
        arenaGateCollider.size = new Vector2(1f, 1f);
        arenaGateCollider.enabled = false;
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            PlayerHealth2D ph = FindAnyObjectByType<PlayerHealth2D>();
            if (ph != null)
            {
                playerHealth = ph;
                playerTransform = ph.transform;
                playerHealth.OnDied += HandlePlayerDied;
            }
            return;
        }

        if (victoryHandled || dodoriaBoss == null || dodoriaBoss.IsDead)
            return;

        if (!bossFightActive && !playerHealth.IsDead && playerTransform.position.x >= arenaTriggerX)
        {
            bossFightActive = true;
            SetGateClosed(true);
            PlayerStatusHUD2D.ShowBossBar(dodoriaBoss.BossDisplayName, dodoriaBoss.CurrentHealth, dodoriaBoss.MaxHealth);
            PlayerStatusHUD2D.ShowBanner("BOSS DODORIA XUẤT HIỆN! Dụ Dodoria húc vào vách để gây choáng 3 giây!", 3.8f);
        }
        else if (bossFightActive && !playerHealth.IsDead && playerTransform.position.x < arenaGateX - 1.0f)
        {
            // Player revived back at checkpoint outside the arena -> reset fight cleanly
            ResetArenaForRetry();
        }
    }

    private void HandlePlayerDied()
    {
        if (victoryHandled)
            return;
        SetGateClosed(false);
        bossFightActive = false;
        PlayerStatusHUD2D.HideBossBar();
        if (dodoriaBoss != null)
            dodoriaBoss.ResetForRetry();
    }

    private void ResetArenaForRetry()
    {
        SetGateClosed(false);
        bossFightActive = false;
        PlayerStatusHUD2D.HideBossBar();
        if (dodoriaBoss != null)
            dodoriaBoss.ResetForRetry();
    }

    private void HandleDodoriaHealthChanged(int cur, int max)
    {
        if (bossFightActive && !victoryHandled)
            PlayerStatusHUD2D.ShowBossBar(dodoriaBoss != null ? dodoriaBoss.BossDisplayName : "BOSS DODORIA", cur, max);
    }

    private void HandleDodoriaDefeated()
    {
        if (victoryHandled)
            return;
        victoryHandled = true;
        bossFightActive = false;
        SetGateClosed(false);
        PlayerStatusHUD2D.HideBossBar();

        GameProgress2D.UnlockEnergyRegenFromLevel2();

        if (nextLevelPortal != null)
            nextLevelPortal.UnlockPortal();

        PlayerStatusHUD2D.ShowBanner(
            "CHIẾN THẮNG! Đã mở khóa kỹ năng [L] TÁI TẠO NĂNG LƯỢNG — Cổng sang Màn 3 đã mở!",
            5.5f);
    }

    private void SetGateClosed(bool closed)
    {
        if (arenaGateCollider != null)
            arenaGateCollider.enabled = closed;
        if (arenaGateVisual != null)
            arenaGateVisual.enabled = closed;
    }
}
