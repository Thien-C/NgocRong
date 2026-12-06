using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FloatingText2D : MonoBehaviour
{
    private class ActivePopup
    {
        public Text label;
        public RectTransform rect;
        public Vector3 worldPosition;
        public Color baseColor;
        public float elapsed;
        public float duration;
        public float riseSpeed;
    }

    private static FloatingText2D instance;
    private Canvas worldCanvas;
    private readonly List<ActivePopup> activePopups = new List<ActivePopup>(16);
    private readonly Stack<Text> pool = new Stack<Text>(16);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        instance = null;
    }

    public static void Spawn(Vector3 worldPos, string message, Color color, int fontSize = 24, float duration = 0.85f)
    {
        EnsureInstance();
        instance.CreatePopup(worldPos, message, color, fontSize, duration);
    }

    private static void EnsureInstance()
    {
        if (instance != null && instance.gameObject != null)
            return;

        GameObject go = new GameObject("FloatingTextManager");
        instance = go.AddComponent<FloatingText2D>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        EnsureWorldCanvas();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void EnsureWorldCanvas()
    {
        if (worldCanvas != null)
            return;
        worldCanvas = GetComponent<Canvas>();
        if (worldCanvas == null)
            worldCanvas = gameObject.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 250;
        worldCanvas.worldCamera = Camera.main;
        if (GetComponent<CanvasScaler>() == null)
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
    }

    private void CreatePopup(Vector3 worldPos, string message, Color color, int fontSize, float duration)
    {
        EnsureWorldCanvas();
        if (worldCanvas == null)
            return;
        if (worldCanvas.worldCamera == null)
            worldCanvas.worldCamera = Camera.main;

        Text label = pool.Count > 0 ? pool.Pop() : BuildLabel();
        label.gameObject.SetActive(true);
        label.text = message;
        label.fontSize = Mathf.Max(36, fontSize * 2);
        label.color = color;

        RectTransform rect = label.rectTransform;
        rect.position = worldPos;
        rect.localScale = Vector3.one * 0.008f;

        activePopups.Add(new ActivePopup
        {
            label = label,
            rect = rect,
            worldPosition = worldPos,
            baseColor = color,
            elapsed = 0f,
            duration = Mathf.Max(0.25f, duration),
            riseSpeed = 1.05f
        });
    }

    private Text BuildLabel()
    {
        return UIHelper2D.CreateText(worldCanvas.transform, "PopupText", "", 24, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 60f),
            Color.white, true);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = activePopups.Count - 1; i >= 0; i--)
        {
            ActivePopup p = activePopups[i];
            p.elapsed += dt;
            float t = Mathf.Clamp01(p.elapsed / p.duration);
            p.worldPosition += Vector3.up * (p.riseSpeed * dt);
            p.rect.position = p.worldPosition;

            Color c = p.baseColor;
            c.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
            p.label.color = c;

            if (p.elapsed >= p.duration)
            {
                p.label.gameObject.SetActive(false);
                pool.Push(p.label);
                activePopups.RemoveAt(i);
            }
        }
    }
}
