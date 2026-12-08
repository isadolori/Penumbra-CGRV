using UnityEngine;
using UnityEngine.SceneManagement;

public class BolinhasBrilhantes : MonoBehaviour
{
    public Transform lucy;
    public SpriteRenderer visualLucy;
    public Sprite[] lia;
    public Sprite[] mara;
    public Sprite[] iris;
    public Sprite[] nora;
    public float distancia = 0.7f;
    public float altura = 1.2f;
    public float velocidade = 6f;
    public float tamanho = 0.65f;
    private static readonly bool[] seguindo = new bool[4];
    private static BolinhasBrilhantes ativa;
    private PlayerController movimento;

    public enum Companheira { Lia, Mara, Iris, Nora }

    public static bool EstaSeguindo(Companheira companheira)
    {
        return seguindo[(int)companheira];
    }

    public static bool TodasEstaoSeguindo()
    {
        return System.Array.TrueForAll(seguindo, desbloqueada => desbloqueada);
    }

    private readonly SpriteRenderer[] bolinhas = new SpriteRenderer[4];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]

    private static void ReiniciarPartida()
    {
        ativa = null;
        System.Array.Clear(seguindo, 0, seguindo.Length);
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Additive && lucy != null) return;

        if (cena.name == "SceneTelaInicial")
            System.Array.Clear(seguindo, 0, seguindo.Length);
        movimento = null;
        foreach (GameObject raiz in cena.GetRootGameObjects())
        {
            movimento = raiz.GetComponentInChildren<PlayerController>();
            if (movimento != null) break;
        }
        lucy = movimento != null ? movimento.transform : null;
        visualLucy = movimento != null ? movimento.sr : null;
        for (int i = 0; i < bolinhas.Length; i++)
        {
            if (bolinhas[i] != null)
                Destroy(bolinhas[i].gameObject);
            bolinhas[i] = null;
            if (seguindo[i])
                CriarBolinha(i);
        }
    }

    private void Awake()
    {
        if (ativa != null && ativa != this)
        {
            Destroy(gameObject);
            return;
        }
        ativa = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDestroy()
    {
        if (ativa != this) return;
        SceneManager.sceneLoaded -= AoCarregarCena;
        ativa = null;
    }

    public void SeguindoLia() => ComecarASeguir(0);
    public void SeguindoMara() => ComecarASeguir(1);
    public void SeguindoIris() => ComecarASeguir(2);
    public void SeguindoNora() => ComecarASeguir(3);

    private void ComecarASeguir(int indice)
    {
        Desbloquear((Companheira)indice);
    }

    public static void Desbloquear(Companheira companheira)
    {
        int indice = (int)companheira;
        if (indice < 0 || indice >= seguindo.Length) return;
        seguindo[indice] = true;
        if (ativa != null)
            ativa.CriarBolinha(indice);
    }

    private void CriarBolinha(int indice)
    {
        if (lucy == null || bolinhas[indice] != null)
            return;
        Sprite[] frames = PegarFrames(indice);
        if (frames == null || frames.Length == 0)
            return;
        GameObject objeto = new GameObject("Bolinha " + Nome(indice));
        objeto.transform.SetParent(transform);
        objeto.transform.localScale = Vector3.one * tamanho;
        objeto.transform.position = lucy.position + Vector3.up * altura;
        SpriteRenderer visual = objeto.AddComponent<SpriteRenderer>();
        visual.sprite = frames[0];
        if (visualLucy != null)
        {
            visual.sortingLayerID = visualLucy.sortingLayerID;
            visual.sortingOrder = visualLucy.sortingOrder + 1;
            visual.transform.rotation = visualLucy.transform.rotation;
        }
        bolinhas[indice] = visual;
    }

    private void LateUpdate()
    {
        if (lucy == null)
            return;
        int posicao = 0;
        float lado = visualLucy != null && visualLucy.flipX ? 1f : -1f;
        for (int i = 0; i < bolinhas.Length; i++)
        {
            SpriteRenderer visual = bolinhas[i];
            if (visual == null)
                continue;
            posicao++;
            float flutuacao = Mathf.Sin(Time.unscaledTime * 3f + i) * 0.12f;
            Vector3 destino = lucy.position +
                new Vector3(lado * distancia * posicao, altura + flutuacao, 0f);
            visual.transform.position = Vector3.Lerp(
                visual.transform.position,
                destino,
                velocidade * Time.unscaledDeltaTime
            );
            if (visualLucy != null)
                visual.transform.rotation = visualLucy.transform.rotation;
            Sprite[] frames = PegarFrames(i);
            if (frames != null && frames.Length > 0)
            {
                int quadro = (int)(Time.unscaledTime * 8f) % frames.Length;
                visual.sprite = frames[quadro];
            }
        }
    }

    private Sprite[] PegarFrames(int indice)
    {
        switch (indice)
        {
            case 0: return lia;
            case 1: return mara;
            case 2: return iris;
            default: return nora;
        }
    }

    private string Nome(int indice)
    {
        switch (indice)
        {
            case 0: return "Lia";
            case 1: return "Mara";
            case 2: return "Iris";
            default: return "Nora";
        }
    }
}