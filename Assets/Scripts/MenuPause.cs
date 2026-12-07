using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; //trocar de cena

public class MenuPause : MonoBehaviour
{
    [Header("Elementos da Interface")]
    public GameObject painelPause;
    public Slider sliderVolume;

    [Header("Configuração de Cenas")]
    public string nomeCenaTelaInicial = "SceneTelaInicial"; 

    private bool jogoPausado = false;

    void Start()
    {
        painelPause.SetActive(false);
        Time.timeScale = 1f;

        if (sliderVolume != null)
        {
            sliderVolume.value = PlayerPrefs.GetFloat("VolumeMusica", 1f);
            sliderVolume.onValueChanged.AddListener(MudarVolumeMusica);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (jogoPausado)
                RetomarJogo();
            else
                PausarJogo();
        }
    }

    public void PausarJogo()
    {
        painelPause.SetActive(true);
        Time.timeScale = 0f;
        jogoPausado = true;
    }

    public void RetomarJogo()
    {
        painelPause.SetActive(false);
        Time.timeScale = 1f;
        jogoPausado = false;
    }

    public void MudarVolumeMusica(float valor)
    {
        if (GerenciadorMusica.instancia != null)
        {
            GerenciadorMusica.instancia.AjustarVolume(valor);
        }
    }

    public void VoltarParaTelaInicial()
    {
        Time.timeScale = 1f; //descongela o jogo antes de sair da cena
        SceneManager.LoadScene(nomeCenaTelaInicial);
    }
}
