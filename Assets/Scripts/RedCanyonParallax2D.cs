using UnityEngine;

/// <summary>
/// Moves a Red Canyon background layer more slowly than the gameplay camera.
/// Each layer keeps its authored position and only offsets horizontally.
/// </summary>
public sealed class RedCanyonParallax2D : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float parallaxFactor = 0.15f;

    private Transform targetCamera;
    private Vector3 startPosition;
    private float startCameraX;

    private void Start()
    {
        Camera cameraToFollow = Camera.main;
        if (cameraToFollow == null)
            return;

        targetCamera = cameraToFollow.transform;
        startPosition = transform.position;
        startCameraX = targetCamera.position.x;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            return;

        Vector3 position = startPosition;
        position.x += (targetCamera.position.x - startCameraX) * parallaxFactor;
        transform.position = position;
    }
}
