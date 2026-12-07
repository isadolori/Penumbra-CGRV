using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    [Header("Elementos da Interface")]
    public GameObject painelPause;
    public Slider sliderVolume;

    [Header("Configuração de Cenas")]
    public string nomeCenaTelaInicial = "SceneTelaInicial";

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

    public void PausarJogo()
    {
        painelPause.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RetomarJogo()
    {
        painelPause.SetActive(false);
        Time.timeScale = 1f;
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
        Time.timeScale = 1f;
        SceneManager.LoadScene(nomeCenaTelaInicial);
    }
}
