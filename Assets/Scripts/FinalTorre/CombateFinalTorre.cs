using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class CombateFinalTorre : MonoBehaviour
{
    [SerializeField] private CenasFinalTorre cenas;
    [SerializeField] private GameObject prefabSombra;
    [SerializeField] private VidaInimigo prefabNucleo;
    [SerializeField] private Sprite spriteNucleo;
    [SerializeField] private Sprite[] luzLucy;
    [SerializeField] private Sprite[] impactoLucy;
    [SerializeField] private Sprite[] luzSombra;
    [SerializeField] private Sprite[] impactoSombra;
    [SerializeField] private GameObject explosaoDaSala;
    [SerializeField] private Vector2 raioDaRota = new Vector2(3f, 3f);
    [SerializeField, Min(.25f)] private float intervaloAtaque = 1.55f;
    [SerializeField] private string cenaAposFinal = "SceneTelaInicial";

    private PlayerHealth vidaLucy;
    private PlayerController lucy;
    private LancarFeitico feiticoLucy;
    private VidaInimigo nucleo;
    private VidaInimigo sombra;
    private Transform maoSombra;
    private SpriteRenderer visualNucleo;
    private SpriteRenderer visualSombra;
    private Vector3 centro;
    private float angulo;
    private float proximoTiroLucy;
    private float proximoTiroSombra;
    private bool combateAtivo;

    private void Start()
    {
        vidaLucy = FindAnyObjectByType<PlayerHealth>();
        if (vidaLucy != null) lucy = vidaLucy.GetComponentInParent<PlayerController>();
        if (lucy == null || prefabSombra == null || prefabNucleo == null || spriteNucleo == null || cenas == null ||
            !cenas.FinalPronto || !TemDisparo(luzLucy) || !TemDisparo(luzSombra) ||
            !Application.CanStreamedLevelBeLoaded(cenaAposFinal))
        {
            Debug.LogError("Confira a Lucy, os assets do combate e a cena de menu na Scene List.", this);
            return;
        }

        feiticoLucy = lucy.GetComponentInChildren<LancarFeitico>();
        centro = transform.position;
        CriarNucleo();
        CriarSombra();
        proximoTiroSombra = Time.time + 1.2f;
        combateAtivo = true;
    }

    private void CriarNucleo()
    {
        nucleo = Instantiate(prefabNucleo, centro + Vector3.up * .95f, Quaternion.identity);
        nucleo.gameObject.name = "Núcleo (alvo da Lucy)";

        var sprite = new GameObject("Cristal");
        sprite.transform.SetParent(nucleo.transform, false);
        sprite.transform.localScale = Vector3.one * (1.25f / spriteNucleo.bounds.size.x);
        visualNucleo = sprite.AddComponent<SpriteRenderer>();
        visualNucleo.sprite = spriteNucleo;
        visualNucleo.color = new Color(.9f, .5f, 1f);
    }

    private void CriarSombra()
    {
        GameObject objeto = Instantiate(prefabSombra, PontoDaRota(0f), Quaternion.identity);
        var patrulha = objeto.GetComponent<InimigoNavMesh>();
        if (patrulha != null) patrulha.enabled = false;

        var contato = objeto.GetComponentInChildren<DamageOnCollision>();
        if (contato != null) contato.enabled = false;

        sombra = objeto.GetComponent<VidaInimigo>();
        maoSombra = objeto.transform.Find("MaoFeitico");
        visualSombra = objeto.GetComponentInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        if (!combateAtivo || vidaLucy == null || vidaLucy.IsDead || Time.timeScale <= 0f)
            return;

        if (nucleo == null || nucleo.Morto)
        {
            combateAtivo = false;
            StartCoroutine(EncerrarCombate());
            return;
        }

        if (Camera.main != null)
        {
            visualNucleo.transform.rotation = Camera.main.transform.rotation;
            if (visualSombra != null) visualSombra.transform.rotation = Camera.main.transform.rotation;
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && Time.time >= proximoTiroLucy)
            AtirarComLucy();

        if (sombra == null || sombra.Morto) return;

        angulo += Time.deltaTime * .7f;
        sombra.transform.position = PontoDaRota(angulo);
        if (Time.time >= proximoTiroSombra)
        {
            proximoTiroSombra = Time.time + intervaloAtaque;
            Vector3 origem = maoSombra != null ? maoSombra.position : sombra.transform.position + Vector3.up;
            Vector3 direcao = vidaLucy.CentroAlvo - origem;
            Atirar(origem, direcao, sombra.transform, visualSombra, false, luzSombra, impactoSombra, 5.5f);
        }
    }

    private void AtirarComLucy()
    {
        proximoTiroLucy = Time.time + .28f;
        if (feiticoLucy != null && feiticoLucy.isActiveAndEnabled && feiticoLucy.Configurado)
        {
            feiticoLucy.Lancar();
            return;
        }

        Vector3 direcao = lucy.DirecaoMovimento;
        if (direcao.sqrMagnitude < .001f)
            direcao = lucy.sr != null && lucy.sr.flipX ? Vector3.left : Vector3.right;
        Vector3 origem = vidaLucy.CentroAlvo + direcao.normalized * .3f;
        Atirar(origem, direcao, vidaLucy.transform, lucy.sr, true, luzLucy, impactoLucy, 7f);
    }

    private Vector3 PontoDaRota(float fase)
    {
        return centro + new Vector3(Mathf.Cos(fase) * raioDaRota.x, 0f,
            Mathf.Sin(fase) * raioDaRota.y);
    }

    private static bool TemDisparo(Sprite[] quadros)
    {
        return quadros != null && quadros.Length > 0 && quadros[0] != null;
    }

    private void Atirar(Vector3 origem, Vector3 direcao, Transform dono, SpriteRenderer referencia,
        bool deLucy, Sprite[] quadros, Sprite[] impacto, float velocidade)
    {
        if (direcao.sqrMagnitude < .0001f) return;

        var poder = new GameObject(deLucy ? "Luz da Lucy" : "Disparo da Sombra");
        poder.transform.SetParent(transform, true);
        Quaternion rotacao = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
        poder.transform.SetPositionAndRotation(origem, rotacao);
        poder.transform.localScale = Vector3.one * 1.7f;
        var sprite = poder.AddComponent<SpriteRenderer>();
        if (referencia != null)
        {
            sprite.sortingLayerID = referencia.sortingLayerID;
            sprite.sortingOrder = referencia.sortingOrder + 1;
        }
        sprite.flipX = Vector3.Dot(poder.transform.right, direcao) < 0f;
        poder.AddComponent<Poderzinho>().Iniciar(sprite, quadros, direcao.normalized * velocidade,
            1.45f, .07f, true, dono, deLucy, 1, .24f, impacto, .065f);
    }

    private IEnumerator EncerrarCombate()
    {
        if (sombra != null) Destroy(sombra.gameObject);
        if (feiticoLucy != null) feiticoLucy.enabled = false;
        foreach (Poderzinho poder in FindObjectsByType<Poderzinho>(FindObjectsSortMode.None))
        {
            poder.enabled = false;
            Destroy(poder.gameObject);
        }
        if (explosaoDaSala != null)
        {
            explosaoDaSala.SetActive(true);
            var particulas = explosaoDaSala.GetComponentInChildren<ParticleSystem>();
            if (particulas != null) particulas.Play();
            yield return new WaitForSeconds(.65f);
        }

        yield return cenas.MostrarFinal();
        SceneManager.LoadScene(cenaAposFinal);
    }
}
