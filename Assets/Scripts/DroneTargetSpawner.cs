using UnityEngine;
using UnityEngine.Serialization;

// Spawns stationary Scout Drones relative to the generated floor.
[DisallowMultipleComponent]
[RequireComponent(typeof(FallingTileFloor))]
public sealed class DroneTargetSpawner : MonoBehaviour
{
    [SerializeField] private GameObject scoutDronePrefab;
    [SerializeField] private Material scoutDroneMaterial;
    [SerializeField, Min(0.1f)] private float spawnInterval = 2f;
    [FormerlySerializedAs("targetDiameter")]
    [SerializeField, Min(0.1f)] private float targetSize = 1.5f;
    [SerializeField, Min(0f)] private float minimumVerticalOffset = 5f;
    [SerializeField] private Material dissolveMaterial;
    [SerializeField, Min(0.01f)] private float dissolveDuration = 0.45f;

    private FallingTileFloor floor;
    private Transform targets;
    private float elapsed;

    private void Start()
    {
        // The floor applies the menu dimensions in Awake, before this Start method runs.
        floor = GetComponent<FallingTileFloor>();
        targets = new GameObject("Scout Drone Targets").transform;
        targets.SetParent(transform, false);
        if (scoutDronePrefab == null || scoutDroneMaterial == null)
        {
            enabled = false;
            return;
        }
        Spawn();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed < spawnInterval)
            return;

        elapsed = 0f;
        Spawn();
    }

    private void Spawn()
    {
        Vector2Int counts = floor.TileCounts;
        // Use the shorter floor dimension as the radius. A radius smaller than the vertical clearance leaves no spawn space.
        float radius = Mathf.Min(counts.x, counts.y);
        if (radius < minimumVerticalOffset)
            return;

        float size = Mathf.Min(targetSize, radius);
        // Choose a vertical distance first, then choose above or below the floor with equal probability.
        float height = Random.Range(minimumVerticalOffset, radius);
        if (Random.value < 0.5f)
            height = -height;

        // At that height, sample the disk that fits inside the sphere around the floor center.
        float horizontalRadius = Mathf.Sqrt(Mathf.Max(0f, radius * radius - height * height));
        Vector2 horizontalOffset = Random.insideUnitCircle * horizontalRadius;
        var offset = new Vector3(horizontalOffset.x, height, horizontalOffset.y);

        // Face the drone toward the center in yaw while keeping it upright.
        Vector3 position = floor.Center + offset;
        Quaternion rotation = Quaternion.Euler(0f, Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg, 0f);
        GameObject target = Instantiate(scoutDronePrefab, position, rotation, targets);
        target.name = "Scout Drone";
        target.layer = LayerMask.NameToLayer("Targets");
        var renderer = target.GetComponent<MeshRenderer>();
        // Normalize by the largest mesh dimension and correct for any offset between the prefab pivot and visible mesh.
        Vector3 meshSize = renderer.localBounds.size;
        float largestSide = Mathf.Max(meshSize.x, meshSize.y, meshSize.z);
        target.transform.localScale = Vector3.one * (size / largestSide);
        target.transform.position += position - renderer.bounds.center;
        renderer.sharedMaterial = scoutDroneMaterial;
        target.AddComponent<DroneTarget>().Initialize(dissolveMaterial, dissolveDuration);
    }
}
