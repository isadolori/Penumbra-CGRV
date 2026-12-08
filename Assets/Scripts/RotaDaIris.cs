using System.Collections;
using Penumbra.Dialogue;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RotaDaIris : MonoBehaviour
{
    private const string CenaAbrigo = "SceneAbrigoMara";
    private static bool chegandoAoAbrigo;

    [SerializeField] private Sprite mapaDePedrinhas;
    [SerializeField, Min(1f)] private float tempoDoMapa = 5f;
    [SerializeField] private IrisDialogue irisNoAbrigo;
    [SerializeField] private MaraDialogue mara;
    [SerializeField] private string cenaDoArquivo;

    private bool mostrandoMapa;
    private float tempoAntesDoMapa;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarPartida()
    {
        chegandoAoAbrigo = false;
    }

    private IEnumerator Start()
    {
        string cenaAtual = gameObject.scene.name;

        if (cenaAtual == "ScenePatioDaTorre")
        {
            yield return AvisosDoPatio();
            yield break;
        }

        if (cenaAtual != CenaAbrigo || !chegandoAoAbrigo)
            yield break;

        chegandoAoAbrigo = false;
        yield return null;

        if (mara != null)
            mara.BloquearConversa();

        if (irisNoAbrigo != null)
            irisNoAbrigo.gameObject.SetActive(true);

        BolinhasBrilhantes.Desbloquear(BolinhasBrilhantes.Companheira.Iris);
        yield return MostrarAviso("Íris está te seguindo.", 6f);

        if (mara != null)
            mara.LiberarEtapa(6);

        if (irisNoAbrigo != null)
            irisNoAbrigo.VoltaAoAbrigo();
    }

    private IEnumerator AvisosDoPatio()
    {
        PlayerController lucy = FindAnyObjectByType<PlayerController>();
        Vector3 inicio = lucy != null ? lucy.transform.position : Vector3.zero;

        if (BolinhasBrilhantes.EstaSeguindo(BolinhasBrilhantes.Companheira.Nora))
            yield return MostrarAviso("Nora está te seguindo.", 2.5f);

        if (lucy == null || !BolinhasBrilhantes.TodasEstaoSeguindo())
            yield break;

        while (lucy != null)
        {
            Vector3 deslocamento = lucy.transform.position - inicio;
            deslocamento.y = 0f;

            if (deslocamento.sqrMagnitude >= 2.25f)
                break;

            yield return null;
        }

        if (lucy != null)
            yield return MostrarAviso(
                "Continue correndo, todas as mulheres estão com você.", 5f);
    }

    private IEnumerator MostrarAviso(string mensagem, float segundos)
    {
        Canvas canvas = CriarCanvas("Aviso das companheiras");
        Text aviso = CriarElemento<Text>(canvas.transform, "Mensagem",
            new Vector2(.10f, .14f), new Vector2(.90f, .23f));

        aviso.text = mensagem;
        aviso.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aviso.fontSize = 26;
        aviso.color = Color.white;
        aviso.alignment = TextAnchor.MiddleCenter;
        aviso.gameObject.AddComponent<Outline>();

        yield return new WaitForSecondsRealtime(segundos);
        Destroy(canvas.gameObject);
    }

    public void MostrarMapa()
    {
        if (mostrandoMapa) return;

        if (mapaDePedrinhas == null || !Application.CanStreamedLevelBeLoaded(CenaAbrigo))
        {
            Debug.LogWarning("Confira o sprite do mapa e habilite SceneAbrigoMara na Scene List.", this);
            return;
        }

        StartCoroutine(VoltarAoAbrigo());
    }

    private IEnumerator VoltarAoAbrigo()
    {
        Canvas canvas = CriarCanvas("Mapa de pedrinhas");
        Image fundo = CriarElemento<Image>(canvas.transform, "Fundo", Vector2.zero, Vector2.one);
        fundo.color = Color.black;
        Image mapa = CriarElemento<Image>(canvas.transform, "Mapa",
            new Vector2(.04f, .05f), new Vector2(.96f, .95f));
        mapa.sprite = mapaDePedrinhas;
        mapa.preserveAspect = true;

        tempoAntesDoMapa = Time.timeScale;
        mostrandoMapa = true;
        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(tempoDoMapa);

        RestaurarTempo();
        chegandoAoAbrigo = true;
        SceneManager.LoadScene(CenaAbrigo);
    }

    public void IrAoArquivo() => CarregarComFade(cenaDoArquivo, this);

    public static void CarregarComFade(string destino, Object origem)
    {
        if (string.IsNullOrWhiteSpace(destino) || !Application.CanStreamedLevelBeLoaded(destino))
        {
            Debug.LogWarning($"Confira '{destino}' na Scene List.", origem);
            return;
        }

        var transicao = new GameObject("Transição de cena");
        DontDestroyOnLoad(transicao);

        var fade = transicao.AddComponent<TransicaoDeCenaFade>();
        fade.Iniciar(destino, "", 0.5f, 0.5f, Color.black);
    }

    private Canvas CriarCanvas(string nome)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        objeto.transform.SetParent(transform, false);
        Canvas canvas = objeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler escala = objeto.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        return canvas;
    }

    private static T CriarElemento<T>(Transform pai, string nome, Vector2 minimo, Vector2 maximo)
        where T : Graphic
    {
        var objeto = new GameObject(nome, typeof(RectTransform));
        objeto.transform.SetParent(pai, false);
        var rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = minimo;
        rect.anchorMax = maximo;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        T elemento = objeto.AddComponent<T>();
        elemento.raycastTarget = false;
        return elemento;
    }

    private void OnDisable()
    {
        RestaurarTempo();
    }

    private void RestaurarTempo()
    {
        if (!mostrandoMapa) return;
        Time.timeScale = tempoAntesDoMapa;
        mostrandoMapa = false;
    }
}
