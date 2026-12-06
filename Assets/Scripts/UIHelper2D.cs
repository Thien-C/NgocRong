using UnityEngine;
using UnityEngine.UI;

public static class UIHelper2D
{
    private static Font cachedFont;
    private static Sprite whiteSprite;

    public static Font GetBuiltinFont()
    {
        if (cachedFont == null)
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (cachedFont == null)
            cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return cachedFont;
    }

    public static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        }
        return whiteSprite;
    }

    public static RectTransform CreateRect(Transform parent, string objectName, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return rect;
    }

    public static Text CreateText(Transform parent, string objectName, string value, int fontSize,
        TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size,
        Color color, bool bold = false, bool addShadow = true)
    {
        RectTransform rect = CreateRect(parent, objectName, anchorMin, anchorMax, anchoredPosition, size);
        Text text = rect.gameObject.AddComponent<Text>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.font = GetBuiltinFont();
        text.color = color;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        if (addShadow)
        {
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
        return text;
    }

    public static Image CreatePanel(Transform parent, string objectName, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        RectTransform rect = CreateRect(parent, objectName, anchorMin, anchorMax, anchoredPosition, size);
        Image img = rect.gameObject.AddComponent<Image>();
        img.sprite = GetWhiteSprite();
        img.color = color;
        return img;
    }

    public static Image CreateFilledBar(Transform parent, string bgName, string fillName,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size,
        Color bgColor, Color fillColor)
    {
        RectTransform barRect = CreateRect(parent, bgName, anchorMin, anchorMax, anchoredPosition, size);
        Image bg = barRect.gameObject.AddComponent<Image>();
        bg.sprite = GetWhiteSprite();
        bg.color = bgColor;

        RectTransform fillRect = CreateRect(barRect, fillName, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4f, -4f));
        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = GetWhiteSprite();
        fill.color = fillColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        return fill;
    }

    public static void CreateWorldHealthBar(Transform owner, string title, Vector3 offset, float barWidth,
        out GameObject canvasObject, out Text valueText, out Image fillImage, Color? titleColor = null)
    {
        canvasObject = new GameObject("WorldHealthCanvas");
        canvasObject.transform.SetParent(owner, false);
        canvasObject.transform.localPosition = offset;
        canvasObject.transform.localScale = Vector3.one * (barWidth / 340f);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;
        canvas.worldCamera = Camera.main;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 2f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(420f, 160f);

        CreateText(canvasRect, "UnitName", title, 44, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(420f, 52f),
            titleColor ?? new Color(1f, 0.94f, 0.45f, 1f), true);

        fillImage = CreateFilledBar(canvasRect, "HealthBg", "HealthFill",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 32f),
            new Color(0.08f, 0.08f, 0.08f, 0.92f), new Color(0.92f, 0.14f, 0.12f, 1f));

        valueText = CreateText(canvasRect, "HealthValue", "", 32, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(420f, 40f),
            Color.white, true);
    }
}
