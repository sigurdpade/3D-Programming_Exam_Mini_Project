using Fragsurf.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Generates the playable glass grid, centers the player, and returns to the menu after a fall.
[DisallowMultipleComponent]
public sealed class FallingTileFloor : MonoBehaviour
{
    [SerializeField, Min(1)] private int columns = 50;
    [SerializeField, Min(1)] private int rows = 50;
    [SerializeField, Min(0.1f)] private float tileSize = 3f;
    [SerializeField, Min(0.01f)] private float tileThickness = 0.35f;
    [SerializeField] private float deactivateBelowY = -10f;
    [SerializeField] private Transform playerToCenter;
    [SerializeField] private Material panelMaterial;

    // The floor transform is the grid origin. Convert the center from local coordinates so spawners can use it in world space.
    public Vector3 Center => transform.TransformPoint(new Vector3(columns * 0.5f, 0f, rows * 0.5f) * tileSize);
    public Vector2Int TileCounts => new Vector2Int(columns, rows);

    private void Awake()
    {
        // Apply menu settings when a run was started there. The Inspector values also support opening this scene directly.
        if (StartMenu.HasRunSettings)
        {
            columns = StartMenu.FloorSize.x;
            rows = StartMenu.FloorSize.y;
            if (playerToCenter != null && playerToCenter.TryGetComponent(out SurfCharacter player))
                player.moveConfig.autoBhop = StartMenu.AutoBhop;
        }

        // Start slightly above the platform so gravity settles the player onto it.
        if (playerToCenter != null)
            playerToCenter.position = Center + Vector3.up * 2f;

        // Leave a small gap around each panel. Its center is placed half a thickness below the floor surface.
        float tileWidth = tileSize * 0.98f;
        var size = new Vector3(tileWidth, tileThickness, tileWidth);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"Tile ({column}, {row})";
                // Inherit the glass floor layer so movement can stand on panels and shooting can filter them out.
                tile.layer = gameObject.layer;
                tile.transform.SetParent(transform, false);
                tile.transform.localPosition = new Vector3(
                    (column + 0.5f) * tileSize, -tileThickness * 0.5f, (row + 0.5f) * tileSize);
                tile.transform.localScale = size;
                if (panelMaterial != null)
                    tile.GetComponent<Renderer>().sharedMaterial = panelMaterial;

                tile.AddComponent<FallingFloorTile>().Initialize(deactivateBelowY);
            }
        }
    }

    private void LateUpdate()
    {
        if (playerToCenter != null && playerToCenter.position.y <= -10f)
        {
            // Stop checking for death once the scene transition begins.
            enabled = false;
            SceneManager.LoadScene(StartMenu.SceneName);
        }
    }
}
