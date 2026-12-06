using UnityEngine;

// Builds a lightweight top-down platform preview for the menu camera.
[RequireComponent(typeof(Camera))]
public sealed class PlatformPreview : MonoBehaviour
{
    [SerializeField] private Material panelMaterial;
    [SerializeField] private Material gridMaterial;
    [SerializeField, Min(0.1f)] private float tileSize = 3f;

    private Camera previewCamera;
    private Mesh platformMesh;
    private Vector2Int displayedSize;

    private void Awake()
    {
        previewCamera = GetComponent<Camera>();
        var platform = new GameObject("Platform Preview");
        // Reuse a single mesh for the glass faces and grid lines instead of creating physics tiles in the menu.
        platformMesh = new Mesh { name = "Platform Preview" };
        platformMesh.MarkDynamic();
        platform.AddComponent<MeshFilter>().sharedMesh = platformMesh;
        platform.AddComponent<MeshRenderer>().sharedMaterials = new[] { panelMaterial, gridMaterial };

        var light = new GameObject("Preview Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 2f;
        light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
    }

    public void Show(Vector2Int size, int maxTiles, Rect area)
    {
        // Rebuild geometry only when the chosen tile count changes.
        if (size != displayedSize)
        {
            displayedSize = size;
            BuildMesh(size);
        }

        // Frame the maximum grid size so smaller grids visibly grow as the sliders move.
        float shortSide = Mathf.Max(1f, Mathf.Min(area.width, area.height));
        float worldUnitsPerPixel = maxTiles * tileSize / (shortSide * 0.88f);
        float distance = Screen.height * worldUnitsPerPixel
            / (2f * Mathf.Tan(previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad));
        // Pan the camera to place the platform in the space reserved by the menu layout.
        Vector2 offset = area.center - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        transform.position = new Vector3(-offset.x * worldUnitsPerPixel, distance, offset.y * worldUnitsPerPixel);
    }

    private void BuildMesh(Vector2Int size)
    {
        // Reserve four vertices and two triangles per glass panel, plus two vertices per grid line.
        int tileCount = size.x * size.y;
        int lineCount = size.x + size.y + 2;
        var vertices = new Vector3[tileCount * 4 + lineCount * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[tileCount * 6];
        var grid = new int[lineCount * 2];
        float halfWidth = size.x * tileSize * 0.5f;
        float halfDepth = size.y * tileSize * 0.5f;
        float inset = tileSize * 0.01f;
        int tile = 0;

        for (int row = 0; row < size.y; row++)
        {
            for (int column = 0; column < size.x; column++, tile++)
            {
                float x = column * tileSize - halfWidth;
                float z = row * tileSize - halfDepth;
                int vertex = tile * 4;
                vertices[vertex] = new Vector3(x + inset, 0f, z + inset);
                vertices[vertex + 1] = new Vector3(x + inset, 0f, z + tileSize - inset);
                vertices[vertex + 2] = new Vector3(x + tileSize - inset, 0f, z + tileSize - inset);
                vertices[vertex + 3] = new Vector3(x + tileSize - inset, 0f, z + inset);
                uv[vertex + 1] = Vector2.up;
                uv[vertex + 2] = Vector2.one;
                uv[vertex + 3] = Vector2.right;
                int triangle = tile * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 2;
                triangles[triangle + 3] = vertex;
                triangles[triangle + 4] = vertex + 2;
                triangles[triangle + 5] = vertex + 3;
            }
        }

        // Make full-length grid lines in both directions, raised slightly above the glass faces.
        for (int i = 0; i < lineCount; i++)
        {
            int index = tileCount * 4 + i * 2;
            if (i <= size.x)
            {
                float x = i * tileSize - halfWidth;
                vertices[index] = new Vector3(x, 0.01f, -halfDepth);
                vertices[index + 1] = new Vector3(x, 0.01f, halfDepth);
            }
            else
            {
                float z = (i - size.x - 1) * tileSize - halfDepth;
                vertices[index] = new Vector3(-halfWidth, 0.01f, z);
                vertices[index + 1] = new Vector3(halfWidth, 0.01f, z);
            }
            grid[i * 2] = index;
            grid[i * 2 + 1] = index + 1;
        }

        platformMesh.Clear();
        platformMesh.vertices = vertices;
        platformMesh.uv = uv;
        platformMesh.subMeshCount = 1;
        platformMesh.SetTriangles(triangles, 0);
        platformMesh.RecalculateNormals();
        platformMesh.RecalculateTangents();
        // The grid lines use the renderer's second material slot.
        platformMesh.subMeshCount = 2;
        platformMesh.SetIndices(grid, MeshTopology.Lines, 1);
    }

    private void OnDestroy()
    {
        // Release the runtime-created mesh when leaving the menu.
        Destroy(platformMesh);
    }
}
