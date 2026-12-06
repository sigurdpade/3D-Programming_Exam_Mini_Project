using UnityEngine;

// Turns a single static glass panel into a falling physics object when movement code calls StartFalling.
[DisallowMultipleComponent]
public sealed class FallingFloorTile : MonoBehaviour
{
    private float deactivateBelowY;

    public void Initialize(float cutoffY)
    {
        deactivateBelowY = cutoffY;
        // Intact tiles skip Update and use only their existing box collider.
        enabled = false;
    }

    public void StartFalling()
    {
        if (enabled)
            return;

        // Add a Rigidbody on demand so the generated grid starts without thousands of simulated bodies.
        var body = gameObject.AddComponent<Rigidbody>();
        body.useGravity = true;
        enabled = true;
    }

    private void Update()
    {
        // Deactivate the panel below the world-space cutoff, removing both its renderer and collider.
        if (transform.position.y < deactivateBelowY)
            gameObject.SetActive(false);
    }
}
