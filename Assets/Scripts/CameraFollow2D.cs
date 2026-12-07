using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0.55f, -10f);
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private bool followY = true;
    [SerializeField] private bool clampToMapBounds = true;
    [SerializeField] private SpriteRenderer mapBoundsSource;

    private Vector3 velocity;
    private bool hasSnappedToTarget;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureCameraFollow()
    {
        Camera cameraComponent = Camera.main;
        if (cameraComponent == null)
            cameraComponent = FindAnyObjectByType<Camera>();
        if (cameraComponent == null)
            return;

        CameraFollow2D follow = cameraComponent.GetComponent<CameraFollow2D>();
        if (follow == null)
            follow = cameraComponent.gameObject.AddComponent<CameraFollow2D>();

        if (cameraComponent.clearFlags == CameraClearFlags.Nothing)
        {
            cameraComponent.clearFlags = CameraClearFlags.SolidColor;
            cameraComponent.backgroundColor = new Color(0.36f, 0.72f, 0.96f, 1f);
        }

        follow.ResolveTarget();
    }

    public void ResolveTarget()
    {
        if (target == null)
        {
            PlayerController2D player = PlayerHealth2D.FindController();
            if (player != null)
                target = player.transform;
        }
        if (target != null && transform.IsChildOf(target))
            transform.SetParent(null, true);
    }

    private void LateUpdate()
    {
        if (target == null)
            ResolveTarget();
        if (target == null)
            return;

        if (clampToMapBounds &&
            (mapBoundsSource == null || !mapBoundsSource.bounds.Contains(target.position)))
        {
            SpriteRenderer targetMap = MapSceneHelper2D.FindMapBoundsRendererContaining(target.position);
            if (targetMap != null)
                mapBoundsSource = targetMap;
            else if (mapBoundsSource == null)
                mapBoundsSource = MapSceneHelper2D.FindActiveMapBoundsRenderer();
            if (mapBoundsSource == null)
                mapBoundsSource = FindAnyObjectByType<SpriteRenderer>();
        }

        Vector3 destination = target.position + offset;
        if (!followY)
            destination.y = transform.position.y;

        destination = ClampToMap(destination);
        if (!hasSnappedToTarget)
        {
            transform.position = destination;
            hasSnappedToTarget = true;
            return;
        }

        Vector3 smoothed = Vector3.SmoothDamp(
            transform.position,
            destination,
            ref velocity,
            Mathf.Max(0.01f, smoothTime));
        transform.position = ClampToMap(smoothed);
    }

    private Vector3 ClampToMap(Vector3 position)
    {
        Camera cameraComponent = GetComponent<Camera>();
        if (!clampToMapBounds || mapBoundsSource == null || cameraComponent == null || !cameraComponent.orthographic)
            return position;

        Bounds bounds = mapBoundsSource.bounds;
        float halfHeight = cameraComponent.orthographicSize;
        float halfWidth = halfHeight * cameraComponent.aspect;

        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;
        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        position.x = minX > maxX ? bounds.center.x : Mathf.Clamp(position.x, minX, maxX);
        position.y = minY > maxY ? bounds.center.y : Mathf.Clamp(position.y, minY, maxY);
        return position;
    }
}
