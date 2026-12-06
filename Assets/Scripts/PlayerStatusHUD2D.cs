using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerStatusHUD2D : MonoBehaviour
{
    private static PlayerStatusHUD2D instance;

    [SerializeField] private string playerName = "Songoku";
    [SerializeField] private PlayerHealth2D playerHealth;
    [SerializeField] private PlayerStats2D playerStats;

    private Text healthText;
    private Image healthFill;
    private Text kiText;
    private Image kiFill;
    private Text powerText;
    private Text goldText;
    private Text senzuCountText;
    private Text kameCooldownText;
    private Image kameCooldownOverlay;
    private Text chargeSlotText;
    private Image chargeLockedOverlay;
    private Text controlsHintText;
    private Text apeCooldownText;
    private Image apeCooldownOverlay;
    private Text solarCooldownText;
    private Image solarCooldownOverlay;
    private Image screenFlashOverlay;
    private Coroutine flashRoutine;
    private GameObject deathOverlay;

    private GameObject bannerPanel;
    private Text bannerText;
    private Coroutine bannerRoutine;

    private GameObject bossBarPanel;
    private Text bossBarTitle;
    private Image bossBarFill;
    private Text bossBarValue;

    private GameObject level2CompleteModal;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticHud()
    {
        instance = null;
    }

    private void Awake()
    {
        instance = this;
        CreateHud();
    }

    private void Start()
    {
        BindPlayer();
        RefreshAll();
    }

    private void BindPlayer()
    {
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth2D>();
        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats2D>();

        if (playerHealth != null)
            playerHealth.OnHealthChanged += RefreshHealth;
        if (playerStats != null)
            playerStats.OnStatsChanged += RefreshStats;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= RefreshHealth;
        if (playerStats != null)
            playerStats.OnStatsChanged -= RefreshStats;
    }

    private void CreateHud()
    {
        EnsureEventSystem();
        GameObject canvasObject = new GameObject("PlayerHUDCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        BuildTopLeftStatusPanel(canvas.transform);
        BuildTopRightControlsHint(canvas.transform);
        BuildTopCenterBossAndBanner(canvas.transform);
        BuildBottomSkillBar(canvas.transform);
        BuildDeathOverlay(canvas.transform);
        BuildLevel2CompleteModal(canvas.transform);
        BuildScreenFlashOverlay(canvas.transform);
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        esObj.AddComponent<InputSystemUIInputModule>();
#else
        esObj.AddComponent<StandaloneInputModule>();
#endif
    }

    private void BuildTopLeftStatusPanel(Transform root)
    {
        Image panel = UIHelper2D.CreatePanel(root, "StatusPanel",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190f, -92f), new Vector2(348f, 152f),
            new Color(0.06f, 0.09f, 0.14f, 0.85f));

        UIHelper2D.CreateText(panel.transform, "PlayerName", playerName, 24, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f, -24f), new Vector2(210f, 32f),
            new Color(1f, 0.9f, 0.35f, 1f), true);

        powerText = UIHelper2D.CreateText(panel.transform, "PowerText", "SM: 1,200", 18, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-94f, -24f), new Vector2(160f, 28f),
            new Color(0.55f, 0.95f, 1f, 1f), true);

        healthFill = UIHelper2D.CreateFilledBar(panel.transform, "HPBg", "HPFill",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(316f, 28f),
            new Color(0.12f, 0.12f, 0.12f, 0.95f), new Color(0.92f, 0.15f, 0.12f, 1f));
        healthText = UIHelper2D.CreateText(panel.transform, "HPText", "HP 100/100", 18, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(316f, 28f),
            Color.white, true);

        kiFill = UIHelper2D.CreateFilledBar(panel.transform, "KIBg", "KIFill",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(316f, 26f),
            new Color(0.12f, 0.12f, 0.12f, 0.95f), new Color(0.14f, 0.56f, 0.96f, 1f));
        kiText = UIHelper2D.CreateText(panel.transform, "KIText", "KI 100/100", 17, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(316f, 26f),
            Color.white, true);

        goldText = UIHelper2D.CreateText(panel.transform, "GoldText", "Vàng: 0", 18, TextAnchor.MiddleLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(108f, 22f), new Vector2(180f, 28f),
            new Color(1f, 0.85f, 0.25f, 1f), true);
    }

    private void BuildTopRightControlsHint(Transform root)
    {
        Image hintPanel = UIHelper2D.CreatePanel(root, "ControlsHint",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-270f, -60f), new Vector2(500f, 88f),
            new Color(0.06f, 0.09f, 0.14f, 0.78f));

        controlsHintText = UIHelper2D.CreateText(hintPanel.transform, "HintText",
            "A/D, ←/→: Chạy   |   W/↑: Nhảy   |   Giữ Space: Bay\nJ: Đánh   |   T: Khỉ   |   Q: Thái dương   |   H: Đậu",
            16, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(486f, 78f),
            new Color(0.95f, 0.97f, 1f, 1f), false);
    }

    private void BuildTopCenterBossAndBanner(Transform root)
    {
        Image bPanel = UIHelper2D.CreatePanel(root, "BossHealthPanel",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(520f, 58f),
            new Color(0.08f, 0.05f, 0.10f, 0.88f));
        bossBarTitle = UIHelper2D.CreateText(bPanel.transform, "BossName", "BOSS", 19, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(140f, -15f), new Vector2(260f, 24f),
            new Color(1f, 0.42f, 0.72f, 1f), true);
        bossBarValue = UIHelper2D.CreateText(bPanel.transform, "BossHPVal", "0/0", 16, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-95f, -15f), new Vector2(170f, 24f),
            Color.white, true);
        bossBarFill = UIHelper2D.CreateFilledBar(bPanel.transform, "BossHPBg", "BossHPFill",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(492f, 18f),
            new Color(0.14f, 0.1f, 0.14f, 0.95f), new Color(0.95f, 0.2f, 0.52f, 1f));
        bossBarPanel = bPanel.gameObject;
        bossBarPanel.SetActive(false);

        Image msgPanel = UIHelper2D.CreatePanel(root, "BannerPanel",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(760f, 54f),
            new Color(0.05f, 0.10f, 0.18f, 0.90f));
        bannerText = UIHelper2D.CreateText(msgPanel.transform, "BannerText", "", 20, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(736f, 44f),
            new Color(1f, 0.92f, 0.45f, 1f), true);
        bannerPanel = msgPanel.gameObject;
        bannerPanel.SetActive(false);
    }

    private void BuildBottomSkillBar(Transform root)
    {
        Image bar = UIHelper2D.CreatePanel(root, "SkillHotbar",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(556f, 92f),
            new Color(0.06f, 0.09f, 0.14f, 0.85f));

        CreateSkillSlot(bar.transform, -220f, "UI/skill_melee", "J", "Đánh", out _, out _);
        CreateSkillSlot(bar.transform, -132f, "UI/skill_kame", "K", "Kame", out kameCooldownOverlay, out kameCooldownText);
        CreateSkillSlot(bar.transform, -44f, "UI/skill_charge", "L", "Tái tạo", out chargeLockedOverlay, out chargeSlotText);
        CreateSkillSlot(bar.transform, 44f, "UI/skill_ape", "T", "Khỉ", out apeCooldownOverlay, out apeCooldownText);
        CreateSkillSlot(bar.transform, 132f, "UI/skill_solar", "Q", "T.Dương", out solarCooldownOverlay, out solarCooldownText);
        CreateSkillSlot(bar.transform, 220f, "UI/item_senzu", "H", "x5", out _, out senzuCountText);
    }

    private void CreateSkillSlot(Transform parent, float xPos, string iconResource, string keyHint,
        string bottomLabel, out Image overlay, out Text cornerText)
    {
        Image slotBg = UIHelper2D.CreatePanel(parent, $"Slot_{keyHint}",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(74f, 74f),
            new Color(0.16f, 0.2f, 0.28f, 0.95f));

        Sprite icon = SpriteLoader2D.LoadSprite(iconResource, 100f, new Vector2(0.5f, 0.5f), false);
        if (icon != null)
        {
            Image iconImg = UIHelper2D.CreatePanel(slotBg.transform, "Icon",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(52f, 52f),
                Color.white);
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
        }

        overlay = UIHelper2D.CreatePanel(slotBg.transform, "CooldownOverlay",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f),
            new Color(0f, 0f, 0f, 0.65f));
        overlay.type = Image.Type.Filled;
        overlay.fillMethod = Image.FillMethod.Vertical;
        overlay.fillAmount = 0f;
        overlay.gameObject.SetActive(false);

        UIHelper2D.CreateText(slotBg.transform, "KeyLabel", keyHint, 15, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(28f, 20f),
            new Color(1f, 0.9f, 0.35f, 1f), true);

        cornerText = UIHelper2D.CreateText(slotBg.transform, "SubLabel", bottomLabel, 14, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(70f, 20f),
            Color.white, true);
    }

    private void BuildDeathOverlay(Transform root)
    {
        Image bg = UIHelper2D.CreatePanel(root, "DeathOverlay",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 170f),
            new Color(0.05f, 0.05f, 0.08f, 0.9f));

        UIHelper2D.CreateText(bg.transform, "DeathTitle", "BẠN ĐÃ KIỆT SỨC!", 32, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(440f, 44f),
            new Color(1f, 0.32f, 0.28f, 1f), true);

        UIHelper2D.CreateText(bg.transform, "DeathHint", "Nhấn phím [R] để hồi sinh tại điểm lưu", 20, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(440f, 34f),
            Color.white, false);

        deathOverlay = bg.gameObject;
        deathOverlay.SetActive(false);
    }

    private void BuildLevel2CompleteModal(Transform root)
    {
        Image bg = UIHelper2D.CreatePanel(root, "Level2CompleteModal",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 290f),
            new Color(0.05f, 0.08f, 0.14f, 0.95f));

        UIHelper2D.CreateText(bg.transform, "ModalTitle", "HOÀN THÀNH MÀN 2: HẺM NÚI TRỌNG LỰC!", 26, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(600f, 40f),
            new Color(1f, 0.88f, 0.3f, 1f), true);

        UIHelper2D.CreateText(bg.transform, "ModalBody",
            "Bạn đã đánh bại Boss Dodoria và mở khóa kỹ năng:\n[L] TÁI TẠO NĂNG LƯỢNG!\n\nCổng chuyển tiếp sang Màn 3 đã kích hoạt.\n(Màn 3 đang được phát triển ở phần tiếp theo.)",
            19, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(580f, 130f),
            Color.white, false);

        CreateModalButton(bg.transform, "BtnContinue", "Tiếp tục Màn 2", new Vector2(-190f, -98f), () =>
        {
            if (level2CompleteModal != null)
                level2CompleteModal.SetActive(false);
        });
        CreateModalButton(bg.transform, "BtnReplay", "Chơi lại Màn 2", new Vector2(0f, -98f), () =>
        {
            GameProgress2D.ResetLevel2CompletionForReplay();
            SceneManager.LoadScene("Level_02");
        });
        CreateModalButton(bg.transform, "BtnMenuM1", "Về Màn 1", new Vector2(190f, -98f), () =>
        {
            SceneManager.LoadScene("SampleScene");
        });

        level2CompleteModal = bg.gameObject;
        level2CompleteModal.SetActive(false);
    }

    private static void CreateModalButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        Image btnImg = UIHelper2D.CreatePanel(parent, name,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(170f, 44f),
            new Color(0.18f, 0.42f, 0.72f, 1f));
        Button btn = btnImg.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        UIHelper2D.CreateText(btnImg.transform, "Label", label, 17, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, true);
    }

    public static void ShowBanner(string message, float duration = 3.5f)
    {
        if (instance == null)
            instance = FindAnyObjectByType<PlayerStatusHUD2D>();
        if (instance != null)
            instance.DisplayBanner(message, duration);
    }

    private void DisplayBanner(string message, float duration)
    {
        if (bannerPanel == null || bannerText == null)
            return;
        if (bannerRoutine != null)
            StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(message, duration));
    }

    private IEnumerator BannerRoutine(string message, float duration)
    {
        bannerText.text = message;
        bannerPanel.SetActive(true);
        yield return new WaitForSeconds(Mathf.Max(1f, duration));
        bannerPanel.SetActive(false);
        bannerRoutine = null;
    }

    public static void ShowBossBar(string bossName, int current, int max)
    {
        if (instance == null)
            instance = FindAnyObjectByType<PlayerStatusHUD2D>();
        if (instance == null || instance.bossBarPanel == null)
            return;

        instance.bossBarPanel.SetActive(true);
        if (instance.bossBarTitle != null)
            instance.bossBarTitle.text = bossName;
        if (instance.bossBarValue != null)
            instance.bossBarValue.text = $"{current}/{max}";
        if (instance.bossBarFill != null)
            instance.bossBarFill.fillAmount = max > 0 ? (float)current / max : 0f;
    }

    public static void HideBossBar()
    {
        if (instance != null && instance.bossBarPanel != null)
            instance.bossBarPanel.SetActive(false);
    }

    public static void ShowLevel2VictoryModal()
    {
        if (instance == null)
            instance = FindAnyObjectByType<PlayerStatusHUD2D>();
        if (instance != null && instance.level2CompleteModal != null)
            instance.level2CompleteModal.SetActive(true);
    }

    private void BuildScreenFlashOverlay(Transform root)
    {
        screenFlashOverlay = UIHelper2D.CreatePanel(root, "SolarFlashOverlay",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0f));
        screenFlashOverlay.raycastTarget = false;
        screenFlashOverlay.gameObject.SetActive(false);
    }

    public static void TriggerScreenFlash(int flashCount = 2)
    {
        if (instance == null)
            instance = FindAnyObjectByType<PlayerStatusHUD2D>();
        if (instance != null)
            instance.PlayScreenFlash(flashCount);
    }

    public void PlayScreenFlash(int flashCount = 2)
    {
        if (screenFlashOverlay == null)
            return;
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(ScreenFlashRoutine(Mathf.Max(1, flashCount)));
    }

    private IEnumerator ScreenFlashRoutine(int flashCount)
    {
        screenFlashOverlay.gameObject.SetActive(true);
        for (int i = 0; i < flashCount; i++)
        {
            yield return FadeFlash(0f, 0.94f, 0.06f);
            yield return new WaitForSeconds(0.06f);
            yield return FadeFlash(0.94f, 0f, i == flashCount - 1 ? 0.2f : 0.12f);
            if (i < flashCount - 1)
                yield return new WaitForSeconds(0.07f);
        }
        screenFlashOverlay.gameObject.SetActive(false);
        flashRoutine = null;
    }

    private IEnumerator FadeFlash(float fromAlpha, float toAlpha, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(t / duration));
            screenFlashOverlay.color = new Color(1f, 1f, 1f, a);
            yield return null;
        }
        screenFlashOverlay.color = new Color(1f, 1f, 1f, toAlpha);
    }

    private void RefreshAll()
    {
        if (playerHealth != null)
            RefreshHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        RefreshStats();
    }

    private void RefreshHealth(int current, int maximum)
    {
        if (healthText != null)
            healthText.text = $"HP {current}/{maximum}";
        if (healthFill != null)
            healthFill.fillAmount = maximum > 0 ? (float)current / maximum : 0f;
        if (deathOverlay != null)
            deathOverlay.SetActive(current <= 0);
    }

    private void RefreshStats()
    {
        if (playerStats == null)
            return;

        if (kiText != null)
            kiText.text = $"KI {Mathf.FloorToInt(playerStats.CurrentKi)}/{Mathf.FloorToInt(playerStats.MaxKi)}";
        if (kiFill != null)
            kiFill.fillAmount = playerStats.MaxKi > 0f ? playerStats.CurrentKi / playerStats.MaxKi : 0f;
        if (powerText != null)
            powerText.text = $"SM: {playerStats.Power:N0}";
        if (goldText != null)
            goldText.text = $"Vàng: {playerStats.Gold:N0}";
        if (senzuCountText != null)
            senzuCountText.text = $"x{playerStats.SenzuCount}";

        if (kameCooldownOverlay != null && kameCooldownText != null)
        {
            if (!playerStats.IsKameUnlocked)
            {
                kameCooldownOverlay.gameObject.SetActive(true);
                kameCooldownOverlay.fillAmount = 1f;
                kameCooldownText.text = "Khóa";
                kameCooldownText.color = new Color(0.8f, 0.8f, 0.8f, 1f);
            }
            else
            {
                float rem = playerStats.KameCooldownRemaining;
                if (rem > 0.01f)
                {
                    kameCooldownOverlay.gameObject.SetActive(true);
                    kameCooldownOverlay.fillAmount = rem / Mathf.Max(0.1f, playerStats.KameCooldown);
                    kameCooldownText.text = $"{rem:0.0}s";
                    kameCooldownText.color = Color.white;
                }
                else
                {
                    kameCooldownOverlay.gameObject.SetActive(false);
                    kameCooldownText.text = "Kame";
                    kameCooldownText.color = Color.white;
                }
            }
        }

        if (chargeLockedOverlay != null && chargeSlotText != null)
        {
            if (!playerStats.IsEnergyRegenUnlocked)
            {
                chargeLockedOverlay.gameObject.SetActive(true);
                chargeLockedOverlay.fillAmount = 1f;
                chargeSlotText.text = "Khóa";
                chargeSlotText.color = new Color(0.8f, 0.8f, 0.8f, 1f);
            }
            else
            {
                chargeLockedOverlay.gameObject.SetActive(false);
                chargeSlotText.text = "Tái tạo";
                chargeSlotText.color = Color.white;
            }
        }

        if (controlsHintText != null)
        {
            string kameHint = playerStats.IsKameUnlocked ? "   |   K: Kame" : "";
            string chargeHint = playerStats.IsEnergyRegenUnlocked ? "   |   L: Tái tạo" : "";
            controlsHintText.text =
                $"A/D, ←/→: Chạy   |   W/↑: Nhảy   |   Giữ Space: Bay\nJ: Đánh{kameHint}{chargeHint}   |   T: Khỉ   |   Q: Thái dương   |   H: Đậu";
        }

        if (apeCooldownOverlay != null && apeCooldownText != null)
        {
            if (playerStats.IsApeForm)
            {
                apeCooldownOverlay.gameObject.SetActive(false);
                apeCooldownText.text = $"{playerStats.ApeTimeRemaining:0}s";
                apeCooldownText.color = new Color(0.4f, 1f, 0.45f, 1f);
            }
            else if (playerStats.ApeCooldownRemaining > 0.01f)
            {
                apeCooldownOverlay.gameObject.SetActive(true);
                apeCooldownOverlay.fillAmount = playerStats.ApeCooldownRemaining / Mathf.Max(0.1f, playerStats.ApeCooldown);
                apeCooldownText.text = $"{playerStats.ApeCooldownRemaining:0}s";
                apeCooldownText.color = Color.white;
            }
            else
            {
                apeCooldownOverlay.gameObject.SetActive(false);
                apeCooldownText.text = "Khỉ";
                apeCooldownText.color = Color.white;
            }
        }

        if (solarCooldownOverlay != null && solarCooldownText != null)
        {
            float rem = playerStats.SolarCooldownRemaining;
            if (rem > 0.01f)
            {
                solarCooldownOverlay.gameObject.SetActive(true);
                solarCooldownOverlay.fillAmount = rem / Mathf.Max(0.1f, playerStats.SolarCooldown);
                solarCooldownText.text = $"{rem:0.0}s";
            }
            else
            {
                solarCooldownOverlay.gameObject.SetActive(false);
                solarCooldownText.text = "T.Dương";
            }
        }
    }
}
