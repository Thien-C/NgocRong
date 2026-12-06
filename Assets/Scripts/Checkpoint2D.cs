using UnityEngine;

public class Checkpoint2D : MonoBehaviour
{
    [SerializeField] private string checkpointTitle = "CHECKPOINT! Đã lưu điểm hồi sinh";

    private SpriteRenderer flagRenderer;
    private Sprite inactiveSprite;
    private Sprite[] activeFrames;
    private bool activated;
    private float animTimer;

    private void Awake()
    {
        flagRenderer = GetComponent<SpriteRenderer>();
        if (flagRenderer == null)
            flagRenderer = gameObject.AddComponent<SpriteRenderer>();
        flagRenderer.sortingOrder = 4;

        inactiveSprite = SpriteLoader2D.LoadSprite("Props/flag_inactive", 42f, new Vector2(0.5f, 0.04f), false);
        activeFrames = SpriteLoader2D.LoadSequence("Props/flag", 2, 42f, new Vector2(0.5f, 0.04f), false);

        if (inactiveSprite != null)
            flagRenderer.sprite = inactiveSprite;

        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.4f, 1.8f);
            col.offset = new Vector2(0f, 0.8f);
        }
        col.isTrigger = true;
    }

    private void Update()
    {
        if (!activated || activeFrames == null || activeFrames.Length == 0 || flagRenderer == null)
            return;

        animTimer += Time.deltaTime;
        flagRenderer.sprite = activeFrames[Mathf.FloorToInt(animTimer * 6f) % activeFrames.Length];
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || other == null)
            return;

        PlayerStats2D stats = other.GetComponentInParent<PlayerStats2D>();
        if (stats == null || stats.IsDead)
            return;

        activated = true;
        stats.SetRespawnPosition(transform.position + Vector3.up * 0.1f);
        FloatingText2D.Spawn(transform.position + Vector3.up * 1.6f, "CHECKPOINT!",
            new Color(0.35f, 0.85f, 1f, 1f), 26, 1.4f);
        PlayerStatusHUD2D.ShowBanner(checkpointTitle, 3.0f);
    }
}
