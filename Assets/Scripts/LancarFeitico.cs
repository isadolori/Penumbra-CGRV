using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class LancarFeitico : MonoBehaviour
{
    [SerializeField] SpriteRenderer visual;
    [SerializeField] Transform mao;
    [SerializeField] Sprite[] poses;
    [SerializeField] Sprite[] efeito;
    [SerializeField] bool usarTeclaR;
    [SerializeField] Behaviour controle;
    [SerializeField, Min(0f)] float velocidade = 7f;
    [SerializeField, Min(0.1f)] float tamanhoDoEfeito = 2f;
    [SerializeField, Min(0.01f)] float duracao = 0.8f;
    [SerializeField, Min(0.01f)] float tempoPorQuadro = 0.07f;
    [SerializeField] bool repetirEfeito = true;
    [SerializeField] Sprite[] explosao;
    [SerializeField, Min(0.01f)] float tempoPorQuadroImpacto = 0.07f;
    [SerializeField, Min(1)] int dano = 1;
    [SerializeField, Min(0.01f)] float raioAcerto = 0.22f;
    PlayerController jogador;
    PlayerHealth vidaLucy;
    VidaInimigo vidaInimigo;

    public bool EmAtaque => lancando;
    public bool Configurado => visual != null && mao != null &&
        poses != null && poses.Length > 0 && poses[0] != null && poses[poses.Length - 1] != null &&
        efeito != null && efeito.Length > 0 && efeito[0] != null;

    void Awake()
    {
        jogador = GetComponentInParent<PlayerController>();
        vidaLucy = GetComponentInParent<PlayerHealth>();
        vidaInimigo = GetComponentInParent<VidaInimigo>();
    }

    SpriteRenderer visualFeitico;
    bool lancando;
    bool visualEstavaLigado;

    void Update()
    {
        if (!usarTeclaR || (controle != null && !controle.isActiveAndEnabled)) return;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Lancar();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.R))
            Lancar();
#endif
    }

    public void Lancar()
    {
        if (!PodeLancar()) return;

        if (!Configurado)
        {
            Debug.LogWarning("Preencha Visual, Mao, Poses e Efeito no Lancar Feitico.", this);
            return;
        }
        StartCoroutine(Sequencia(null));
    }

    public bool LancarContra(PlayerHealth alvo)
    {
        if (alvo == null || alvo.IsDead || !PodeLancar() || !Configurado) return false;
        StartCoroutine(Sequencia(alvo));
        return true;
    }

    bool PodeLancar()
    {
        return !lancando && isActiveAndEnabled && Time.timeScale > 0f &&
            (controle == null || controle.isActiveAndEnabled) &&
            (vidaLucy == null || !vidaLucy.IsDead) && (vidaInimigo == null || !vidaInimigo.Morto);
    }

    IEnumerator Sequencia(PlayerHealth alvo)
    {
        lancando = true;
        visualEstavaLigado = visual.enabled;
        bool mirando = alvo != null;
        if (mirando)
            visual.flipX = Vector3.Dot(alvo.transform.position - visual.transform.position, visual.transform.right) < 0f;
        if (visualFeitico == null)
        {
            var objeto = new GameObject("Pose de luta");
            objeto.transform.SetParent(visual.transform, false);
            visualFeitico = objeto.AddComponent<SpriteRenderer>();
        }
        visualFeitico.sharedMaterial = visual.sharedMaterial;
        visualFeitico.color = visual.color;
        visualFeitico.sortingLayerID = visual.sortingLayerID;
        visualFeitico.sortingOrder = visual.sortingOrder;
        visualFeitico.flipY = visual.flipY;
        visualFeitico.sprite = poses[0];
        visualFeitico.flipX = visual.flipX;
        visual.enabled = false;
        visualFeitico.enabled = true;
        yield return new WaitForSeconds(0.08f);
        if ((controle != null && !controle.isActiveAndEnabled) || (vidaLucy != null && vidaLucy.IsDead) ||
            (mirando && (alvo == null || alvo.IsDead)))
        {
            RestaurarPose();
            yield break;
        }
        visualFeitico.sprite = poses[poses.Length - 1];
        visualFeitico.flipX = visual.flipX;
        Vector3 ponto = visual.transform.InverseTransformPoint(mao.position);
        if (visual.flipX) ponto.x = -ponto.x;
        var objetoEfeito = new GameObject("Poderzinho");
        Vector3 origem = visual.transform.TransformPoint(ponto);
        float sinal = visual.flipX ? -1f : 1f;
        Vector3 direcao = visual.transform.TransformVector(Vector3.right * sinal).normalized;
        if (mirando)
        {
            Vector3 ateAlvo = alvo.CentroAlvo - origem;
            if (ateAlvo.sqrMagnitude > 0.0001f) direcao = ateAlvo.normalized;
        }
        else if (jogador != null && jogador.currentMode == GameMode.TopDown &&
                 jogador.DirecaoMovimento.sqrMagnitude > 0.001f)
        {
            direcao = jogador.DirecaoMovimento;
        }
        objetoEfeito.transform.SetPositionAndRotation(origem, visual.transform.rotation);
        objetoEfeito.transform.localScale = Vector3.one * tamanhoDoEfeito;
        var rendererEfeito = objetoEfeito.AddComponent<SpriteRenderer>();
        rendererEfeito.sharedMaterial = visual.sharedMaterial;
        rendererEfeito.sortingLayerID = visual.sortingLayerID;
        rendererEfeito.sortingOrder = visual.sortingOrder + 1;                
        rendererEfeito.flipX = Vector3.Dot(direcao, objetoEfeito.transform.right) < 0f;
        objetoEfeito.AddComponent<Poderzinho>().Iniciar(
            rendererEfeito, efeito, direcao * velocidade, duracao, tempoPorQuadro, repetirEfeito,
            vidaInimigo != null ? vidaInimigo.transform : (jogador != null ? jogador.transform : transform),
            jogador != null || vidaLucy != null, dano, raioAcerto, explosao, tempoPorQuadroImpacto);
        yield return new WaitForSeconds(0.18f);
        RestaurarPose();
    }

    void RestaurarPose()
    {
        if (!lancando) return;
        if (visual != null) visual.enabled = visualEstavaLigado;
        if (visualFeitico != null) visualFeitico.enabled = false;
        lancando = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        RestaurarPose();
    }
}