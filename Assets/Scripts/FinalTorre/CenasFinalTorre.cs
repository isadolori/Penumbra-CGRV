using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CenasFinalTorre : MonoBehaviour
{
    [SerializeField] private Texture2D[] quadrosCorredor;
    [SerializeField] private Texture2D[] quadrosCeu;
    [SerializeField] private Sprite molduraDialogo;
    [SerializeField, Min(.1f)] private float duracaoTransicao = .45f;

    private static readonly (string nome, string texto)[] FalasCorredor =
    {
        ("Lucy", "A Nora marcou o núcleo na planta. É ali que eu preciso acertar."),
        ("Lia", "A grade está cedendo. Eu seguro daqui. Quando eu abrir espaço, corre."),
        ("Lucy", "Eu não vou te deixar aqui."),
        ("Lia", "Lucy, olha pra mim. Quando a luz voltar, elas vão conseguir sair. Vai."),
        ("Lucy", "Lia... eu vou acender essa luz."),
        ("Narração", "A grade caiu entre as duas. Lucy atravessou com a lanterna na mão.")
    };

    private static readonly (string nome, string texto)[] FalasFim =
    {
        ("Narração", "O núcleo se partiu. A Sombra sumiu, e as luzes da torre voltaram a acender."),
        ("Lucy", "Saí com a lanterna na mão. A Mara me abraçou antes mesmo que eu conseguisse falar."),
        ("Mara", "A Íris tirou todo mundo de lá, Lucy. Vocês conseguiram."),
        ("", ""),
        ("Lucy", "Fiquei olhando pro céu. Fazia tempo que eu não via uma estrela."),
        ("", ""),
        ("Lucy", "Uma a uma, elas voltaram a aparecer."),
        ("Lucy", "Olhei pra mais brilhante. Lia... você viu? A gente conseguiu.")
    };

    private Canvas tela;
    private RawImage imagem;
    private RawImage imagemAnterior;
    private CanvasGroup cartinha;
    private Image fundo;
    private Text nomeDaFala;
    private Text legenda;
    private Text instrucao;
    private float tempoAnterior;
    private bool pausado;

    public bool CorredorPronto => TemQuadros(quadrosCorredor, 4);
    public bool FinalPronto => TemQuadros(quadrosCeu, 5);

    public IEnumerator MostrarCorredor()
    {
        Abrir();
        for (int i = 0; i < FalasCorredor.Length; i++)
        {
            int quadro = i - 2;
            Texture2D arte = quadro >= 0 ? quadrosCorredor[quadro] : null;
            Rect recorte = quadro == 3 ? new Rect(54, 1020, 1093, 532)
                                       : new Rect(54, 472, 1093, 531);
            yield return Mostrar(arte, FalasCorredor[i], recorte, "E / Enter · avançar");
            yield return AguardarAvanco(0.25f);
        }
        Fechar();
    }

    public void ExibirFinalDaTorre()
    {
        if (!pausado && FinalPronto)
            StartCoroutine(VoltarAoInicio());
        else if (!FinalPronto)
            Debug.LogError("Preencha os cinco quadros do encerramento da torre.", this);
    }

    private IEnumerator VoltarAoInicio()
    {
        yield return MostrarFinal();
        if (Application.CanStreamedLevelBeLoaded("SceneTelaInicial"))
            SceneManager.LoadScene("SceneTelaInicial");
        else
            Debug.LogError("Habilite SceneTelaInicial na lista de cenas.", this);
    }

    public IEnumerator MostrarFinal()
    {
        Abrir();
        for (int i = 0; i < FalasFim.Length; i++)
        {
            int quadro = i - 3;
            yield return Mostrar(quadro >= 0 ? quadrosCeu[quadro] : null,
                FalasFim[i], default, "E / Enter · avançar");

            if (string.IsNullOrEmpty(FalasFim[i].texto))
                yield return new WaitForSecondsRealtime(1.25f);
            else
                yield return AguardarAvanco(0.25f);
        }
        yield return MostrarAgradecimento();
        Fechar();
    }

    private IEnumerator MostrarAgradecimento()
    {
        cartinha.alpha = 0f;
        imagem.gameObject.SetActive(false);
        imagemAnterior.gameObject.SetActive(false);
        fundo.color = Color.black;
        Text mensagem = CriarTexto("Agradecimento", tela.transform, 52, TextAnchor.MiddleCenter,
            new Vector2(.12f, .35f), new Vector2(.88f, .65f));
        mensagem.text = "Obrigada por jogar!";
        yield return new WaitForSecondsRealtime(3f);
    }

    private static bool TemQuadros(Texture2D[] quadros, int quantidade)
    {
        if (quadros == null || quadros.Length != quantidade) return false;
        foreach (Texture2D quadro in quadros)
            if (quadro == null) return false;
        return true;
    }

    private void Abrir()
    {
        tempoAnterior = Time.timeScale;
        pausado = true;
        Time.timeScale = 0f;

        var objeto = new GameObject("Cutscene da torre", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        tela = objeto.GetComponent<Canvas>();
        tela.renderMode = RenderMode.ScreenSpaceOverlay;
        tela.sortingOrder = 950;
        CanvasScaler escala = objeto.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.matchWidthOrHeight = .5f;

        fundo = Criar<Image>("Fundo", tela.transform, Vector2.zero, Vector2.one);
        fundo.color = Color.clear;
        var moldura = new GameObject("Área da ilustração", typeof(RectTransform));
        moldura.transform.SetParent(tela.transform, false);
        Ajustar(moldura.GetComponent<RectTransform>(), new Vector2(.015f, .32f), new Vector2(.985f, .995f));
        imagem = CriarQuadro("Ilustração", moldura.transform);
        imagemAnterior = CriarQuadro("Ilustração anterior", moldura.transform);

        Image caixa = Criar<Image>("CaixaDialogo", tela.transform,
            new Vector2(.06f, .04f), new Vector2(.94f, .32f));
        caixa.sprite = molduraDialogo;
        caixa.color = molduraDialogo != null ? Color.white : new Color(.19f, .12f, .09f, .96f);
        cartinha = caixa.gameObject.AddComponent<CanvasGroup>();
        cartinha.alpha = 0f;
        cartinha.blocksRaycasts = false;

        nomeDaFala = CriarTexto("Nome", caixa.transform, 30, TextAnchor.MiddleCenter,
            new Vector2(.075f, .75f), new Vector2(.26f, .89f));
        legenda = CriarTexto("Fala", caixa.transform, 30, TextAnchor.UpperLeft,
            new Vector2(.075f, .32f), new Vector2(.925f, .63f));
        instrucao = CriarTexto("Instrucoes", caixa.transform, 22, TextAnchor.MiddleRight,
            new Vector2(.075f, .16f), new Vector2(.925f, .31f));
        instrucao.color = new Color(.82f, .77f, .74f);
    }

    private static RawImage CriarQuadro(string nome, Transform pai)
    {
        RawImage quadro = Criar<RawImage>(nome, pai, Vector2.zero, Vector2.one);
        quadro.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        quadro.gameObject.SetActive(false);
        return quadro;
    }

    private IEnumerator Mostrar(Texture2D arte, (string nome, string texto) fala, Rect recorte, string comando)
    {
        bool trocarQuadro = arte != null && imagem.texture != arte;
        bool temAnterior = trocarQuadro && imagem.texture != null;
        if (temAnterior)
        {
            imagemAnterior.texture = imagem.texture;
            imagemAnterior.uvRect = imagem.uvRect;
            imagemAnterior.GetComponent<AspectRatioFitter>().aspectRatio =
                imagem.GetComponent<AspectRatioFitter>().aspectRatio;
            imagemAnterior.color = Color.white;
            imagemAnterior.gameObject.SetActive(true);
        }

        if (trocarQuadro)
        {
            if (recorte.width == 0f)
                recorte = new Rect(0, 0, arte.width, arte.height);
            imagem.texture = arte;
            imagem.uvRect = new Rect(recorte.x / arte.width, recorte.y / arte.height,
                recorte.width / arte.width, recorte.height / arte.height);
            imagem.GetComponent<AspectRatioFitter>().aspectRatio = recorte.width / recorte.height;
            imagem.color = temAnterior ? Color.white : Color.clear;
            imagem.gameObject.SetActive(true);
        }

        bool temFala = !string.IsNullOrEmpty(fala.texto);
        float alfaInicial = temFala ? .18f * cartinha.alpha : cartinha.alpha;
        float alfaFinal = temFala ? 1f : 0f;
        float fundoInicial = fundo.color.a;
        float fundoFinal = arte != null ? 1f : 0f;
        if (temFala)
        {
            nomeDaFala.text = fala.nome;
            nomeDaFala.color = fala.nome == "Lucy"
                ? new Color(.76f, .84f, 1f)
                : new Color(1f, .82f, .49f);
            legenda.text = fala.texto;
            instrucao.text = comando;
        }

        for (float tempo = 0f; tempo < duracaoTransicao; tempo += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, tempo / duracaoTransicao);
            cartinha.alpha = Mathf.Lerp(alfaInicial, alfaFinal, t);
            cartinha.transform.localScale = Vector3.one * (temFala ? Mathf.Lerp(.965f, 1f, t) : 1f);
            fundo.color = new Color(0f, 0f, 0f, Mathf.Lerp(fundoInicial, fundoFinal, t));
            if (temAnterior)
                imagemAnterior.color = new Color(1f, 1f, 1f, 1f - t);
            else if (trocarQuadro)
                imagem.color = new Color(1f, 1f, 1f, t);

            yield return null;
        }

        cartinha.alpha = alfaFinal;
        cartinha.transform.localScale = Vector3.one;
        fundo.color = new Color(0f, 0f, 0f, fundoFinal);
        if (arte != null) imagem.color = Color.white;
        imagemAnterior.gameObject.SetActive(false);
    }

    private static IEnumerator AguardarAvanco(float atraso)
    {
        yield return new WaitForSecondsRealtime(atraso);
        while (true)
        {
            var teclado = Keyboard.current;
            if (teclado != null && (teclado.eKey.wasPressedThisFrame ||
                teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
                yield break;
            yield return null;
        }
    }

    private void Fechar()
    {
        if (tela != null) Destroy(tela.gameObject);
        tela = null;
        if (!pausado) return;
        Time.timeScale = tempoAnterior;
        pausado = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Fechar();
    }

    private static T Criar<T>(string nome, Transform pai, Vector2 min, Vector2 max) where T : Graphic
    {
        var objeto = new GameObject(nome, typeof(RectTransform));
        objeto.transform.SetParent(pai, false);
        Ajustar(objeto.GetComponent<RectTransform>(), min, max);
        T componente = objeto.AddComponent<T>();
        componente.raycastTarget = false;
        return componente;
    }

    private static void Ajustar(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Text CriarTexto(string nome, Transform pai, int tamanho, TextAnchor alinhamento,
        Vector2 min, Vector2 max)
    {
        Text texto = Criar<Text>(nome, pai, min, max);
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.fontSize = tamanho;
        texto.color = new Color(.97f, .95f, .93f);
        texto.alignment = alinhamento;
        texto.supportRichText = false;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .75f);
        return texto;
    }
}
