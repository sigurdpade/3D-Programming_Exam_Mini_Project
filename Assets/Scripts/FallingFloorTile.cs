using UnityEngine;

[DisallowMultipleComponent]
public sealed class FallingFloorTile : MonoBehaviour
{
    private float deactivateBelowY;

    public void Initialize(float cutoffY)
    {
        deactivateBelowY = cutoffY;
        enabled = false;
    }

    public void StartFalling()
    {
        if (enabled)
            return;

        var body = gameObject.AddComponent<Rigidbody>();
        body.useGravity = true;
        enabled = true;
    }

    private void Update()
    {
        if (transform.position.y < deactivateBelowY)
            gameObject.SetActive(false);
    }
}
