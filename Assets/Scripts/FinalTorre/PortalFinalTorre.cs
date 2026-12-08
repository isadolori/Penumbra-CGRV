using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public sealed class PortalFinalTorre : MonoBehaviour
{
    [SerializeField] private CenasFinalTorre cenas;
    [SerializeField] private string cenaDoNucleo = "SceneTorreNucleo";

    public static bool LiaFicouNoPortao { get; private set; }

    private bool iniciado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarPartida()
    {
        LiaFicouNoPortao = false;
    }

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (iniciado || outro.GetComponentInParent<PlayerController>() == null)
            return;

        PlayerHealth vida = outro.GetComponentInParent<PlayerHealth>();
        if (vida != null && vida.IsDead)
            return;

        if (cenas == null || !cenas.CorredorPronto ||
            !Application.CanStreamedLevelBeLoaded(cenaDoNucleo))
        {
            Debug.LogWarning("Confira os quatro quadros e SceneTorreNucleo na Scene List.", this);
            return;
        }

        iniciado = true;
        StartCoroutine(AbrirNucleo());
    }

    private IEnumerator AbrirNucleo()
    {
        yield return cenas.MostrarCorredor();
        LiaFicouNoPortao = true;

        PlayerController lucy = FindAnyObjectByType<PlayerController>();
        if (lucy != null)
        {
            if (lucy.TryGetComponent<Rigidbody>(out var corpo))
                corpo.linearVelocity = Vector3.zero;
            lucy.enabled = false;
        }

        var transicao = new GameObject("Transição para o núcleo");
        DontDestroyOnLoad(transicao);
        transicao.AddComponent<TransicaoDeCenaFade>().Iniciar(cenaDoNucleo, "", .5f, .5f, Color.black);
    }
}
