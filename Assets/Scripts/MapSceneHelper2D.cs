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
}
