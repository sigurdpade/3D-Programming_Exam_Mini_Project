using Fragsurf.Movement;
using UnityEngine;

[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ShoulderCamera : MonoBehaviour
{
    [SerializeField] private Vector3 shoulderOffset = new Vector3(0.85f, 0.35f, -3.1f);
    [SerializeField, Min(0.01f)] private float clearance = 0.15f;
    [SerializeField, Range(1f, 179f)] private float zoomFieldOfView = 50f;

    private int obstructionLayers;
    private Camera shoulderCamera;
    private SurfCharacter player;
    private float normalFieldOfView;
    private float previousTimeScale;
    private bool zooming;
    private bool zoomBlockedUntilRelease;

    private void Awake()
    {
        shoulderCamera = GetComponent<Camera>();
        player = GetComponentInParent<SurfCharacter>();
        normalFieldOfView = shoulderCamera.fieldOfView;
        obstructionLayers = LayerMask.GetMask("Default", "Ground", "Player clip", "Glass Floor");
    }

    private void LateUpdate()
    {
        UpdateAirZoom(Input.GetMouseButton(1));

        Transform pivot = transform.parent;
        if (pivot == null)
            return;

        Vector3 offset = pivot.TransformVector(shoulderOffset);
        float distance = offset.magnitude;
        Vector3 direction = offset.normalized;
        if (distance > 0f && Physics.SphereCast(pivot.position, clearance, direction,
                out RaycastHit obstruction, distance, obstructionLayers, QueryTriggerInteraction.Ignore))
        {
            distance = Mathf.Max(0f, obstruction.distance - clearance);
        }

        transform.position = pivot.position + direction * distance;
    }

    private void UpdateAirZoom(bool zoomHeld)
    {
        bool touchingGround = player != null && player.groundObject != null;
        if (!zoomHeld)
            zoomBlockedUntilRelease = false;
        else if (zooming && touchingGround)
            zoomBlockedUntilRelease = true;

        bool wantsZoom = player != null && !touchingGround && zoomHeld && !zoomBlockedUntilRelease
            && Time.timeScale > 0f;
        if (wantsZoom && !zooming)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0.5f;
            shoulderCamera.fieldOfView = Mathf.Min(normalFieldOfView, zoomFieldOfView);
            zooming = true;
        }
        else if (!wantsZoom && zooming)
        {
            EndZoom();
        }

        if (zooming)
            player.RecordAirZoom();
    }

    private void OnDisable()
    {
        if (zooming)
            EndZoom();
        zoomBlockedUntilRelease = false;
    }

    private void EndZoom()
    {
        shoulderCamera.fieldOfView = normalFieldOfView;
        if (Time.timeScale == 0.5f)
            Time.timeScale = previousTimeScale;
        zooming = false;
    }
}
