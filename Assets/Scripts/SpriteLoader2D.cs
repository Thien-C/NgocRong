using System.Collections.Generic;
using UnityEngine;

public static class SpriteLoader2D
{
    private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

    public static Sprite LoadSprite(string resourcePath, float pixelsPerUnit, Vector2 pivot, bool warnIfMissing = true)
    {
        string key = $"{resourcePath}|{pixelsPerUnit}|{pivot.x:F2},{pivot.y:F2}";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            if (warnIfMissing)
                Debug.LogWarning($"Missing sprite resource: Resources/{resourcePath}.png");
            return null;
        }

        texture.filterMode = FilterMode.Point;
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            pivot,
            pixelsPerUnit,
            0,
            SpriteMeshType.FullRect);
        SpriteCache[key] = sprite;
        return sprite;
    }

    public static Sprite[] LoadSequence(string resourcePrefix, int count, float pixelsPerUnit, Vector2 pivot, bool warnIfMissing = true)
    {
        Sprite[] frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = LoadSprite($"{resourcePrefix}_{i}", pixelsPerUnit, pivot, warnIfMissing);
            if (frames[i] == null)
                return new Sprite[0];
        }
        return frames;
    }
}
