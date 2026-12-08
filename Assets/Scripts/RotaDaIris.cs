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
        if (gameObject.scene.name != CenaAbrigo || !chegandoAoAbrigo)
            yield break;

        chegandoAoAbrigo = false;
        yield return null;

        if (mara != null)
            mara.BloquearConversa();

        if (irisNoAbrigo != null)
            irisNoAbrigo.gameObject.SetActive(true);

        BolinhasBrilhantes.Desbloquear(BolinhasBrilhantes.Companheira.Iris);

        Canvas canvas = CriarCanvas("Aviso da Íris");
        Text aviso = CriarElemento<Text>(canvas.transform, "Aviso da Íris",
    new Vector2(.10f, .14f), new Vector2(.90f, .23f));
        aviso.text = "Íris está te seguindo.";
        aviso.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aviso.fontSize = 26;
        aviso.color = Color.white;
        aviso.alignment = TextAnchor.MiddleCenter;
        aviso.gameObject.AddComponent<Outline>();

        yield return new WaitForSecondsRealtime(6f);
        Destroy(canvas.gameObject);

        if (irisNoAbrigo != null)
            irisNoAbrigo.VoltaAoAbrigo();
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

    public void IrAoArquivo()
    {
        if (string.IsNullOrWhiteSpace(cenaDoArquivo) ||
            !Application.CanStreamedLevelBeLoaded(cenaDoArquivo))
        {
            Debug.LogWarning("Preencha Cena Do Arquivo com uma cena habilitada na Scene List.", this);
            return;
        }

        SceneManager.LoadScene(cenaDoArquivo);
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
