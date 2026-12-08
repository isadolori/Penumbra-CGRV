using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public sealed class TransicaoDeCena : MonoBehaviour
{
    [Header("Cena de destino")]
    public string nomeDaCena = "SceneEstrada";

    [Header("Ponto de chegada na nova cena")]
    public string pontoDeChegada = "";

    [Header("Fade")]
    [Min(0.05f)] public float duracaoFadeOut = 1f;
    [Min(0.05f)] public float duracaoFadeIn = 1f;
    public Color corDoFade = Color.black;

    private bool ativado;

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || ativado) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        if (string.IsNullOrWhiteSpace(nomeDaCena) || !Application.CanStreamedLevelBeLoaded(nomeDaCena))
        {
            Debug.LogWarning($"Habilite '{nomeDaCena}' na lista de cenas.", this);
            return;
        }

        ativado = true;

        var rb = player.GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = Vector3.zero;
        var anim = player.GetComponentInChildren<Animator>();
        if (anim != null) anim.SetBool("IsRunning", false);
        player.enabled = false;

        var obj = new GameObject("TransicaoDeCena_Fade");
        DontDestroyOnLoad(obj);
        var fade = obj.AddComponent<TransicaoDeCenaFade>();
        fade.Iniciar(nomeDaCena, pontoDeChegada, duracaoFadeOut, duracaoFadeIn, corDoFade);
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.25f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
