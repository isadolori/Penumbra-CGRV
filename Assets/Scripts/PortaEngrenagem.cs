using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PortaEngrenagem : MonoBehaviour
{
    [Header("UI")]
    public GameObject textoUsarEngrenagem;
    public GameObject textoSemEngrenagem;
    [Header("Ação ao Abrir")]
    public UnityEvent aoAbrirPorta;
    [SerializeField] private string cenaAoAbrir;
    private bool playerPerto = false;
    private bool portaAberta = false;

    void Start()
    {
        if (textoUsarEngrenagem != null) textoUsarEngrenagem.SetActive(false);
        if (textoSemEngrenagem != null) textoSemEngrenagem.SetActive(false);
    }

    void Update()
    {
        if (portaAberta || !playerPerto) return;

        if (EngrenagemColetavel.temEngrenagem && Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame)
        {
            AbrirPorta();
        }
    }

    private void AbrirPorta()
    {
        if (!string.IsNullOrEmpty(cenaAoAbrir) &&
            !UnityEngine.Application.CanStreamedLevelBeLoaded(cenaAoAbrir))
        {
            Debug.LogWarning($"Habilite '{cenaAoAbrir}' na lista de cenas.", this);
            return;
        }

        portaAberta = true;
        EngrenagemColetavel.temEngrenagem = false; // Usa/consome a engrenagem

        if (textoUsarEngrenagem != null)
            textoUsarEngrenagem.SetActive(false);

        aoAbrirPorta?.Invoke();
        if (!string.IsNullOrEmpty(cenaAoAbrir))
            RotaDaIris.CarregarComFade(cenaAoAbrir, this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (portaAberta || !other.CompareTag("Player")) return;

        playerPerto = true;

        if (EngrenagemColetavel.temEngrenagem)
        {
            if (textoUsarEngrenagem != null) textoUsarEngrenagem.SetActive(true);
        }
        else
        {
            if (textoSemEngrenagem != null) textoSemEngrenagem.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerPerto = false;
        if (textoUsarEngrenagem != null) textoUsarEngrenagem.SetActive(false);
        if (textoSemEngrenagem != null) textoSemEngrenagem.SetActive(false);
    }
}
