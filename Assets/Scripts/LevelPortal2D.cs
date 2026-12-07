using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LevelPortal2D : MonoBehaviour
{
    public enum PortalMode
    {
        LoadTargetScene = 0,
        ShowNextLevelPlaceholder = 1
    }

    public event Action OnPortalActivated;

    [SerializeField] private PortalMode portalMode = PortalMode.LoadTargetScene;
    [SerializeField] private string targetSceneName = "Level_02";
    [SerializeField] private string portalLabel = "Cổng Màn 2";
    [SerializeField] private bool startsLocked = false;

    private SpriteRenderer spriteRenderer;
    private Sprite[] portalFrames;
    private bool isUnlocked;
    private bool playerInside;
    private float animTimer;

    public static void EnsureLevel1ExitPortal(Vector3 position)
    {
        LevelPortal2D existing = FindAnyObjectByType<LevelPortal2D>();
        if (existing != null)
        {
            existing.UnlockPortal();
            return;
        }

        GameObject obj = new GameObject("Portal_To_Level02");
        obj.transform.position = position;
        LevelPortal2D portal = obj.AddComponent<LevelPortal2D>();
        portal.portalMode = PortalMode.LoadTargetScene;
        portal.targetSceneName = "Level_02";
        portal.portalLabel = "Cổng sang Màn 2: Hẻm Núi Trọng Lực";
        portal.startsLocked = false;
        portal.UnlockPortal();
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 6;

        portalFrames = SpriteLoader2D.LoadSequence("Props/portal", 2, 40f, new Vector2(0.5f, 0.05f), false);
        if (portalFrames != null && portalFrames.Length > 0)
            spriteRenderer.sprite = portalFrames[0];

        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.4f, 2.0f);
            col.offset = new Vector2(0f, 1.0f);
        }
        col.isTrigger = true;

        isUnlocked = !startsLocked;
        ApplyVisualVisibility();
    }

    public void Configure(PortalMode mode, string sceneName, string label, bool locked)
    {
        portalMode = mode;
        targetSceneName = sceneName;
        portalLabel = label;
        startsLocked = locked;
        isUnlocked = !locked;
        ApplyVisualVisibility();
    }

    public void UnlockPortal()
    {
        isUnlocked = true;
        ApplyVisualVisibility();
    }

    private void ApplyVisualVisibility()
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = isUnlocked;
    }

    private void Update()
    {
        if (!isUnlocked)
            return;

        animTimer += Time.deltaTime;
        if (portalFrames != null && portalFrames.Length > 0 && spriteRenderer != null)
            spriteRenderer.sprite = portalFrames[Mathf.FloorToInt(animTimer * 6f) % portalFrames.Length];

        if (playerInside && WasInteractPressed())
            ActivatePortal();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isUnlocked || other == null)
            return;
        if (other.GetComponentInParent<PlayerController2D>() == null)
            return;

        playerInside = true;
        FloatingText2D.Spawn(transform.position + Vector3.up * 2.1f, $"[E] {portalLabel}",
            new Color(0.45f, 0.95f, 1f, 1f), 21, 1.6f);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other != null && other.GetComponentInParent<PlayerController2D>() != null)
            playerInside = false;
    }

    private void ActivatePortal()
    {
        OnPortalActivated?.Invoke();
        if (portalMode == PortalMode.LoadTargetScene && !string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
            return;
        }

        PlayerStatusHUD2D.ShowLevel2VictoryModal();
    }

    private static bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return);
#else
        return false;
#endif
    }
}
