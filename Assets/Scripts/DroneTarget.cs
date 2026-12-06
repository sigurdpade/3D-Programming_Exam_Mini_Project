using UnityEngine;

// Handles the hit and dissolve lifecycle of a single drone spawned by DroneTargetSpawner.
[DisallowMultipleComponent]
public sealed class DroneTarget : MonoBehaviour
{
    // Cache shader property IDs so the dissolve update can use them each frame.
    private static readonly int DissolveAmount = Shader.PropertyToID("_DissolveAmount");
    private static readonly int DissolveWidth = Shader.PropertyToID("_DissolveWidth");
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int DissolveBaseColor = Shader.PropertyToID("_Color");

    private Renderer targetRenderer;
    private Collider targetCollider;
    private Material dissolveMaterial;
    private MaterialPropertyBlock dissolveProperties;
    private float dissolveDuration;
    private float elapsed;

    public void Initialize(Material material, float duration)
    {
        targetRenderer = GetComponent<Renderer>();
        targetCollider = GetComponent<Collider>();
        dissolveMaterial = material;
        dissolveDuration = duration;
        // An untouched drone needs no Update calls. Hit enables this component when the effect starts.
        enabled = false;
    }

    public void Hit()
    {
        if (dissolveMaterial == null || dissolveDuration <= 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        if (!targetCollider.enabled)
            return;

        // Remove the drone from raycasts immediately so it cannot award points twice during the dissolve.
        targetCollider.enabled = false;
        Material appearance = targetRenderer.sharedMaterial;
        targetRenderer.sharedMaterial = dissolveMaterial;
        // Keep the drone's albedo and animation progress on this renderer, leaving the shared material available to other drones.
        dissolveProperties = new MaterialPropertyBlock();
        dissolveProperties.SetFloat(DissolveAmount, 0f);
        dissolveProperties.SetFloat(DissolveWidth, 0.045f);
        dissolveProperties.SetTexture(MainTexture, appearance.GetTexture(BaseMap) ?? Texture2D.whiteTexture);
        dissolveProperties.SetColor(DissolveBaseColor, appearance.GetColor(BaseColor));
        targetRenderer.SetPropertyBlock(dissolveProperties);
        enabled = true;
    }

    private void Update()
    {
        // Use game time so the dissolve slows down with air zoom.
        elapsed += Time.deltaTime;
        if (elapsed >= dissolveDuration)
        {
            gameObject.SetActive(false);
            return;
        }

        dissolveProperties.SetFloat(DissolveAmount, elapsed / dissolveDuration);
        targetRenderer.SetPropertyBlock(dissolveProperties);
    }
}
