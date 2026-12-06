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
        if (lancando || !isActiveAndEnabled || Time.timeScale <= 0f) return;
        if (visual == null || mao == null || poses == null || poses.Length == 0 ||
            efeito == null || efeito.Length == 0)
        {
            Debug.LogWarning("Preencha Visual, Mao, Poses e Efeito no Lancar Feitico.", this);
            return;
        }

        StartCoroutine(Sequencia());
    }

    IEnumerator Sequencia()
    {
        lancando = true;
        visualEstavaLigado = visual.enabled;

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

        visualFeitico.sprite = poses[poses.Length - 1];
        visualFeitico.flipX = visual.flipX;
        Vector3 ponto = visual.transform.InverseTransformPoint(mao.position);
        if (visual.flipX) ponto.x = -ponto.x;

        var objetoEfeito = new GameObject("Poderzinho");
        objetoEfeito.transform.SetPositionAndRotation(visual.transform.TransformPoint(ponto), visual.transform.rotation);
        objetoEfeito.transform.localScale = Vector3.one * tamanhoDoEfeito;
        var rendererEfeito = objetoEfeito.AddComponent<SpriteRenderer>();
        rendererEfeito.sharedMaterial = visual.sharedMaterial;
        rendererEfeito.sortingLayerID = visual.sortingLayerID;
        rendererEfeito.sortingOrder = visual.sortingOrder + 1;

        float sinal = visual.flipX ? -1f : 1f;
        Vector3 direcao = visual.transform.TransformVector(Vector3.right * sinal).normalized;
        rendererEfeito.flipX = Vector3.Dot(direcao, objetoEfeito.transform.right) < 0f;
        objetoEfeito.AddComponent<Poderzinho>().Iniciar(
            rendererEfeito, efeito, direcao * velocidade, duracao, tempoPorQuadro, repetirEfeito);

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
