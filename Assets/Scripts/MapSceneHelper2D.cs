using UnityEngine;

public static class MapSceneHelper2D
{
    public static MapColliderFromCsv FindActiveMapCollider()
    {
        return Object.FindAnyObjectByType<MapColliderFromCsv>();
    }

    public static SpriteRenderer FindActiveMapBoundsRenderer()
    {
        MapColliderFromCsv mapCollider = FindActiveMapCollider();
        if (mapCollider != null && mapCollider.TryGetComponent(out SpriteRenderer mapSr))
            return mapSr;

        GameObject map0 = GameObject.Find("Map0_Full");
        if (map0 != null && map0.TryGetComponent(out SpriteRenderer map0Sr))
            return map0Sr;

        return null;
    }

    public static SpriteRenderer FindMapBoundsRendererContaining(Vector3 position)
    {
        SpriteRenderer bestMatch = null;
        float largestArea = 0f;

        foreach (SpriteRenderer candidate in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (!candidate.enabled || !candidate.bounds.Contains(position))
                continue;

            Vector3 size = candidate.bounds.size;
            float area = size.x * size.y;
            if (area <= largestArea)
                continue;

            bestMatch = candidate;
            largestArea = area;
        }

        return bestMatch;
    }
}
