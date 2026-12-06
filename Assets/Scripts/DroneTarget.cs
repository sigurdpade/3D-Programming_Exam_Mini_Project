using UnityEngine;

[DisallowMultipleComponent]
public sealed class DroneTarget : MonoBehaviour
{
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

        targetCollider.enabled = false;
        Material appearance = targetRenderer.sharedMaterial;
        targetRenderer.sharedMaterial = dissolveMaterial;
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
