using Fragsurf.Movement;
using UnityEngine;

// Positions the third-person camera before TargetShooter uses it to aim in LateUpdate.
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

        // Keep the offset relative to the look pivot so it rotates with aim.
        Vector3 offset = pivot.TransformVector(shoulderOffset);
        float distance = offset.magnitude;
        Vector3 direction = offset.normalized;
        // Sweep a sphere toward the desired camera position and pull the camera inward when geometry blocks it.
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
        // Landing cancels zoom. Releasing right-click clears the lockout before another jump can zoom.
        if (!zoomHeld)
            zoomBlockedUntilRelease = false;
        else if (zooming && touchingGround)
            zoomBlockedUntilRelease = true;

        bool wantsZoom = player != null && !touchingGround && zoomHeld && !zoomBlockedUntilRelease
            && Time.timeScale > 0f;
        if (wantsZoom && !zooming)
        {
            // Save the current game speed and narrow the field of view while right-click zoom is active.
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0.5f;
            shoulderCamera.fieldOfView = Mathf.Min(normalFieldOfView, zoomFieldOfView);
            zooming = true;
        }
        else if (!wantsZoom && zooming)
        {
            EndZoom();
        }

        // Tell the movement controller that zoom was used so it can include it in the trick-shot multiplier.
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
        // Restore the old speed only if the game is still at the zoom speed. A pause can override it.
        if (Time.timeScale == 0.5f)
            Time.timeScale = previousTimeScale;
        zooming = false;
    }
}
