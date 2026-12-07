using System.Collections;
using UnityEngine;

public class Level2Manager2D : MonoBehaviour
{
    [SerializeField] private float arenaTriggerX = 12.6f;
    [SerializeField] private float arenaGateX = 11.2f;
    [SerializeField] private DodoriaBoss2D dodoriaBoss;
    [SerializeField] private LevelPortal2D nextLevelPortal;

    private DodoriaDialogueUI2D dialogueUI;
    private BoxCollider2D arenaGateCollider;
    private SpriteRenderer arenaGateVisual;
    private PlayerHealth2D playerHealth;
    private Transform playerTransform;
    private SpriteRenderer activeMapBounds;
    private bool bossFightActive;
    private bool victoryHandled;
    private bool encounterStarted;
    private bool encounterDialogueActive;

    private void Start()
    {
        GameProgress2D.InitializeForActiveScene();

        PlayerHealth2D ph = PlayerHealth2D.FindPlayer();
        if (ph != null)
        {
            playerHealth = ph;
            playerTransform = ph.transform;
            playerHealth.OnDied += HandlePlayerDied;
            activeMapBounds = MapSceneHelper2D.FindMapBoundsRendererContaining(playerTransform.position);
        }

        ResolveBossForActiveMap();
        if (nextLevelPortal == null)
            nextLevelPortal = FindAnyObjectByType<LevelPortal2D>();
        if (nextLevelPortal != null)
            nextLevelPortal.OnPortalActivated += HandlePortalActivated;

        CreateArenaGate();

        if (dodoriaBoss != null)
        {
            dodoriaBoss.SetCombatEnabled(false);
            dodoriaBoss.OnDefeated += HandleDodoriaDefeated;
            dodoriaBoss.OnBossHealthChanged += HandleDodoriaHealthChanged;
        }
        dialogueUI = GetComponent<DodoriaDialogueUI2D>();
        if (dialogueUI == null)
            dialogueUI = gameObject.AddComponent<DodoriaDialogueUI2D>();

        if (ph != null)
        {
            PlayerStats2D playerStats = ph.GetComponent<PlayerStats2D>();
            if (playerStats != null && playerStats.IsApeForm)
                playerStats.EndApeForm(false);
        }

        PlayerStatusHUD2D.ShowBanner("M\u00c0N 2: H\u1ebbM N\u00daI TR\u1eccNG L\u1ef0C \u2014 V\u01b0\u1ee3t h\u1ebbm n\u00fai, l\u01b0u Checkpoint v\u00e0 h\u1ea1 Boss Dodoria!", 4.0f);
    }

    private void ResolveBossForActiveMap()
    {
        DodoriaBoss2D[] bosses = FindObjectsByType<DodoriaBoss2D>();
        DodoriaBoss2D bossOnActiveMap = null;

        if (activeMapBounds != null)
        {
            if (dodoriaBoss != null && activeMapBounds.bounds.Contains(dodoriaBoss.transform.position))
                bossOnActiveMap = dodoriaBoss;
            else
            {
                foreach (DodoriaBoss2D candidate in bosses)
                {
                    if (activeMapBounds.bounds.Contains(candidate.transform.position))
                    {
                        bossOnActiveMap = candidate;
                        break;
                    }
                }
            }
        }

        if (bossOnActiveMap != null)
        {
            dodoriaBoss = bossOnActiveMap;
            ConfigureArenaForActiveMap();

            foreach (DodoriaBoss2D boss in bosses)
            {
                if (boss != dodoriaBoss)
                    boss.SetCombatEnabled(false);
            }
        }
        else if (dodoriaBoss == null)
            dodoriaBoss = FindAnyObjectByType<DodoriaBoss2D>();
    }

    private void ConfigureArenaForActiveMap()
    {
        const float arenaHalfWidth = 6.75f;
        float mapMinX = activeMapBounds.bounds.min.x + 0.5f;
        float mapMaxX = activeMapBounds.bounds.max.x - 0.5f;
        float minX = Mathf.Clamp(dodoriaBoss.transform.position.x - arenaHalfWidth,
            mapMinX, mapMaxX - 2f);
        float maxX = Mathf.Clamp(dodoriaBoss.transform.position.x + arenaHalfWidth,
            minX + 2f, mapMaxX);

        arenaTriggerX = minX;
        arenaGateX = minX - 1f;
        dodoriaBoss.ConfigureArena(minX, maxX, dodoriaBoss.transform.position.y);
    }

    private void OnDestroy()
    {
        if (dodoriaBoss != null)
        {
            dodoriaBoss.OnDefeated -= HandleDodoriaDefeated;
            dodoriaBoss.OnBossHealthChanged -= HandleDodoriaHealthChanged;
        }
        if (nextLevelPortal != null)
            nextLevelPortal.OnPortalActivated -= HandlePortalActivated;
        if (playerHealth != null)
            playerHealth.OnDied -= HandlePlayerDied;
        PlayerStatusHUD2D.HideBossBar();
    }

    private void CreateArenaGate()
    {
        GameObject gateObj = new GameObject("FortressArenaGate");
        gateObj.transform.SetParent(transform, false);
        gateObj.transform.position = new Vector3(arenaGateX, FindArenaFloorY(arenaGateX) + 3f, 0f);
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

    private float FindArenaFloorY(float worldX)
    {
        float rayStartY = activeMapBounds != null ? activeMapBounds.bounds.max.y + 1f : 5f;
        float rayDistance = activeMapBounds != null ? activeMapBounds.bounds.size.y + 10f : 20f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(worldX, rayStartY), Vector2.down, rayDistance);
        float highestY = float.NegativeInfinity;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != null && !hit.collider.isTrigger && hit.point.y > highestY)
                highestY = hit.point.y;
        }

        if (!float.IsNegativeInfinity(highestY))
            return highestY;
        if (activeMapBounds != null)
            return activeMapBounds.bounds.min.y;
        return dodoriaBoss != null ? dodoriaBoss.transform.position.y : -4f;
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            PlayerHealth2D ph = PlayerHealth2D.FindPlayer();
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

        if (!playerHealth.IsDead && !encounterStarted && playerTransform.position.x >= arenaTriggerX)
        {
            encounterStarted = true;
            encounterDialogueActive = true;
            StartCoroutine(PlayEncounterDialogueRoutine());
        }
        else if (!playerHealth.IsDead && encounterStarted && !encounterDialogueActive && !bossFightActive &&
                 playerTransform.position.x >= arenaTriggerX)
        {
            StartBossFight();
        }
        else if (bossFightActive && !playerHealth.IsDead && playerTransform.position.x < arenaGateX - 1.0f)
        {
            // Player revived back at checkpoint outside the arena -> reset fight cleanly
            ResetArenaForRetry();
        }
    }

    private IEnumerator PlayEncounterDialogueRoutine()
    {
        DodoriaDialogueLine[] lines =
        {
            new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "Ng\u01b0\u01a1i l\u00e0 k\u1ebb \u0111\u00e3 t\u1ea5n c\u00f4ng nh\u1eefng ng\u01b0\u1eddi d\u00e2n v\u00f4 t\u1ed9i sao?"),
            new DodoriaDialogueLine(DodoriaDialogueSpeaker.Dodoria, "Ha ha ha! M\u1ed9t t\u00ean Saiyan nh\u1ecf b\u00e9 m\u00e0 c\u0169ng d\u00e1m \u0111\u1ee9ng tr\u01b0\u1edbc m\u1eb7t ta sao?"),
            new DodoriaDialogueLine(DodoriaDialogueSpeaker.Goku, "Ta kh\u00f4ng quan t\u00e2m ng\u01b0\u01a1i m\u1ea1nh \u0111\u1ebfn \u0111\u00e2u. Ta s\u1ebd kh\u00f4ng \u0111\u1ec3 ng\u01b0\u01a1i l\u00e0m h\u1ea1i th\u00eam b\u1ea5t k\u1ef3 ai!"),
            new DodoriaDialogueLine(DodoriaDialogueSpeaker.Dodoria, "Ng\u01b0\u01a1i s\u1ebd ph\u1ea3i h\u1ed1i h\u1eadn v\u00ec \u0111\u00e3 ch\u1ecdc gi\u1eadn ta! H\u00e3y chu\u1ea9n b\u1ecb ch\u1ebft \u0111i!"),
        };

        if (dialogueUI != null)
            yield return dialogueUI.PlaySequence(lines);

        encounterDialogueActive = false;
        if (!victoryHandled && playerHealth != null && !playerHealth.IsDead)
            StartBossFight();
    }

    private void StartBossFight()
    {
        if (bossFightActive || victoryHandled || dodoriaBoss == null || dodoriaBoss.IsDead)
            return;

        bossFightActive = true;
        SetGateClosed(true);
        dodoriaBoss.SetCombatEnabled(true);
        PlayerStatusHUD2D.ShowBossBar(dodoriaBoss.BossDisplayName, dodoriaBoss.CurrentHealth, dodoriaBoss.MaxHealth);
        PlayerStatusHUD2D.ShowBanner("BOSS DODORIA XU\u1ea4T HI\u1ec6N! D\u1ee5 Dodoria h\u00fac v\u00e0o v\u00e1ch \u0111\u1ec3 g\u00e2y cho\u00e1ng 3 gi\u00e2y!", 3.8f);
    }

    private void HandlePlayerDied()
    {
        if (victoryHandled)
            return;
        SetGateClosed(false);
        bossFightActive = false;
        PlayerStatusHUD2D.HideBossBar();
        if (dodoriaBoss != null)
        {
            dodoriaBoss.ResetForRetry();
            dodoriaBoss.SetCombatEnabled(false);
        }
    }

    private void ResetArenaForRetry()
    {
        SetGateClosed(false);
        bossFightActive = false;
        PlayerStatusHUD2D.HideBossBar();
        if (dodoriaBoss != null)
        {
            dodoriaBoss.ResetForRetry();
            dodoriaBoss.SetCombatEnabled(false);
        }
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
        PlayerController2D player = PlayerHealth2D.FindController();
        if (player != null)
            player.RestoreControlAfterBossSequence();

        if (nextLevelPortal != null)
            nextLevelPortal.UnlockPortal();
    }

    private void HandlePortalActivated()
    {
        GameProgress2D.MarkLevel2Completed();
    }

    private void SetGateClosed(bool closed)
    {
        if (arenaGateCollider != null)
            arenaGateCollider.enabled = closed;
        if (arenaGateVisual != null)
            arenaGateVisual.enabled = closed;
    }
}
