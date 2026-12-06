using UnityEngine;
using UnityEngine.InputSystem;

public class EngrenagemColetavel : MonoBehaviour
{
    
    public static bool temEngrenagem = false;
    [Header("UI")]
    public GameObject textoInteracao;

    private bool playerPerto = false;

    void Start()
    {
        if (textoInteracao != null)
            textoInteracao.SetActive(false);
        temEngrenagem = false;
    }

    void Update()
    {
        if (playerPerto && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Coletar();
        }
    }

    private void Coletar()
    {
        temEngrenagem = true;

        if (textoInteracao != null)
            textoInteracao.SetActive(false);

        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerPerto = true;
            if (textoInteracao != null)
                textoInteracao.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerPerto = false;
            if (textoInteracao != null)
                textoInteracao.SetActive(false);
        }
    }
}