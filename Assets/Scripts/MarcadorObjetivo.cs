using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public sealed class MarcadorObjetivo : MonoBehaviour
{
    [Header("Aparência")]
    [ColorUsage(false, true)] public Color corBrilho = new Color(6f, 4.6f, 2.2f);
    [Min(0.01f)] public float tamanhoNucleo = 0.35f;
    [Min(0.01f)] public float tamanhoHalo = 1.4f;
    [Range(0f, 1f)] public float forcaHalo = 0.3f;
    public float alturaDoChao = 0.6f;
    public Material materialBrilho;

    [Header("Animação")]
    public float velocidadePulso = 2.5f;
    [Range(0f, 1f)] public float intensidadePulso = 0.3f;
    public float flutuacao = 0.12f;

    [Header("Luz no chão")]
    public bool usarLuz = true;
    [Min(0.1f)] public float alcanceLuz = 1.5f;
    [Min(0f)] public float intensidadeLuz = 1.5f;

    [Header("Ao chegar")]
    public Transform player;
    public bool sumirQuandoChegar = true;
    [Min(0.1f)] public float distanciaChegada = 1.5f;
    public UnityEvent aoChegar = new UnityEvent();

    private Transform pivo, nucleo, halo;
    private Material matNucleo, matHalo;
    private Light luz;
    private Texture2D textura;
    private float fator = 1f;
    private bool chegou;

    private void Start()
    {
        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        textura = CriarTextura(64);

        pivo = new GameObject("Brilho").transform;
        pivo.SetParent(transform, false);

        matHalo = CriarMaterial();
        halo = CriarQuad("Halo", matHalo, tamanhoHalo);
        matNucleo = CriarMaterial();
        nucleo = CriarQuad("Nucleo", matNucleo, tamanhoNucleo);

        if (usarLuz)
        {
            var obj = new GameObject("Luz");
            obj.transform.SetParent(pivo, false);
            luz = obj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = alcanceLuz;
            luz.intensity = intensidadeLuz;
            float max = Mathf.Max(corBrilho.r, corBrilho.g, corBrilho.b, 0.001f);
            luz.color = new Color(corBrilho.r / max, corBrilho.g / max, corBrilho.b / max);
            luz.shadows = LightShadows.None;
        }
    }

    private void Update()
    {
        if (pivo == null) return;

        float onda = Mathf.Sin(Time.time * velocidadePulso);
        float pulso = 1f + onda * intensidadePulso;

        pivo.localPosition = Vector3.up * (alturaDoChao + onda * flutuacao);
        nucleo.localScale = Vector3.one * tamanhoNucleo * pulso;
        halo.localScale = Vector3.one * tamanhoHalo * (1f + onda * intensidadePulso * 0.5f);

        SetCor(matNucleo, corBrilho * pulso * fator);
        SetCor(matHalo, corBrilho * forcaHalo * pulso * fator);
        if (luz != null) luz.intensity = intensidadeLuz * pulso * fator;

        if (!chegou && sumirQuandoChegar && player != null)
        {
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude <= distanciaChegada * distanciaChegada)
            {
                chegou = true;
                aoChegar.Invoke();
                StartCoroutine(Sumir());
            }
        }
    }

    private void LateUpdate()
    {
        if (pivo == null) return;
        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in Camera.allCameras)
                if (c.isActiveAndEnabled) { cam = c; break; }
        }
        if (cam != null) pivo.rotation = cam.transform.rotation;
    }

    public void Mostrar()
    {
        chegou = false;
        fator = 1f;
        gameObject.SetActive(true);
    }

    private IEnumerator Sumir()
    {
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            fator = 1f - t / 0.6f;
            yield return null;
        }
        fator = 0f;
        gameObject.SetActive(false);
    }

    private Transform CriarQuad(string nome, Material mat, float tamanho)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        obj.name = nome;
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pivo, false);
        obj.transform.localScale = Vector3.one * tamanho;
        var r = obj.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return obj.transform;
    }

    private Material CriarMaterial()
    {
        Material m;
        if (materialBrilho != null)
        {
            m = new Material(materialBrilho);
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Legacy Shaders/Particles/Additive");
            if (s == null) s = Shader.Find("Sprites/Default");
            m = new Material(s);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 2f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            m.renderQueue = 3100;
        }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", textura);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", textura);
        return m;
    }

    private static void SetCor(Material m, Color c)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c);
    }

    private static Texture2D CriarTextura(int tamanho)
    {
        var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float meio = (tamanho - 1) * 0.5f;
        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float dx = (x - meio) / meio;
                float dy = (y - meio) / meio;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float v = Mathf.Pow(1f - r, 2.5f);
                tex.SetPixel(x, y, new Color(v, v, v, v));
            }
        }
        tex.Apply();
        return tex;
    }

    private void OnDestroy()
    {
        if (matNucleo != null) Destroy(matNucleo);
        if (matHalo != null) Destroy(matHalo);
        if (textura != null) Destroy(textura);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * alturaDoChao, tamanhoNucleo);
        Gizmos.color = new Color(1f, 0.8f, 0.4f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, distanciaChegada);
    }
}