using UnityEngine;

[DisallowMultipleComponent]
public class FadeableWall : MonoBehaviour
{
    public Renderer wallRenderer;
    [Tooltip("One transparent material variant for each material slot, in the same order.")]
    public Material[] transparentMaterials;
    private Material[] originals, runtimeMaterials;
    private Color[] colors;
    private int[] colorIds;
    private bool ready, usingFade;
    private float alpha = 1f;
    public bool IsReady => ready;

    void Awake()
    {
        if (!wallRenderer) wallRenderer = GetComponent<Renderer>();
        if (!wallRenderer) { Debug.LogWarning("FadeableWall: missing Renderer", this); return; }
        originals = wallRenderer.sharedMaterials;
        if (transparentMaterials == null || transparentMaterials.Length != originals.Length || originals.Length == 0)
        { Debug.LogWarning("FadeableWall: configure one transparent material per slot.", this); return; }
        colorIds = new int[originals.Length];
        colors = new Color[originals.Length];
        runtimeMaterials = new Material[originals.Length];
        for (int i = 0; i < originals.Length; i++)
        {
            Material m = transparentMaterials[i];
            if (!m || (!m.HasProperty("_BaseColor") && !m.HasProperty("_Color")))
            { Debug.LogWarning("FadeableWall: invalid transparent material.", this); return; }
            colorIds[i] = Shader.PropertyToID(m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color");
        }
        for (int i = 0; i < originals.Length; i++)
        {
            runtimeMaterials[i] = new Material(transparentMaterials[i]);
            colors[i] = runtimeMaterials[i].GetColor(colorIds[i]);
        }
        ready = true;
    }

    public bool TickFade(float target, float speed, float dt)
    {
        if (!ready || !isActiveAndEnabled || !wallRenderer) return true;
        alpha = Mathf.MoveTowards(alpha, Mathf.Clamp01(target), speed * dt);
        if (alpha >= 0.9999f && target >= 1f) { Restore(); return true; }
        if (!usingFade) { wallRenderer.sharedMaterials = runtimeMaterials; usingFade = true; }
        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            Color c = colors[i]; c.a *= alpha;
            runtimeMaterials[i].SetColor(colorIds[i], c);
        }
        return false;
    }

    public void Restore()
    {
        if (usingFade && wallRenderer) wallRenderer.sharedMaterials = originals;
        usingFade = false; alpha = 1f;
    }
    void OnDisable() { Restore(); }
    void OnDestroy()
    {
        Restore();
        if (runtimeMaterials != null)
            foreach (Material m in runtimeMaterials) if (m) Destroy(m);
    }
}
