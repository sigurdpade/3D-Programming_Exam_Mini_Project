using Fragsurf.Movement;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    public Vector3 Center => transform.TransformPoint(new Vector3(columns * 0.5f, 0f, rows * 0.5f) * tileSize);
    public Vector2Int TileCounts => new Vector2Int(columns, rows);

    private void Awake()
    {
        if (StartMenu.HasRunSettings)
        {
            columns = StartMenu.FloorSize.x;
            rows = StartMenu.FloorSize.y;
            if (playerToCenter != null && playerToCenter.TryGetComponent(out SurfCharacter player))
                player.moveConfig.autoBhop = StartMenu.AutoBhop;
        }

        if (playerToCenter != null)
            playerToCenter.position = Center + Vector3.up * 2f;

        float tileWidth = tileSize * 0.98f;
        var size = new Vector3(tileWidth, tileThickness, tileWidth);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"Tile ({column}, {row})";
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
            enabled = false;
            SceneManager.LoadScene(StartMenu.SceneName);
        }
    }
}
