using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MenuPause : MonoBehaviour
{
    [Header("Elementos da Interface")]
    public GameObject painelPause;
    public Slider sliderVolume;
    [SerializeField] private GameObject botaoAbrir;

    [Header("Configuração de Cenas")]
    public string nomeCenaTelaInicial = "SceneTelaInicial";

    void Start()
    {
        painelPause.SetActive(false);

        if (sliderVolume != null)
        {
            sliderVolume.value = PlayerPrefs.GetFloat("VolumeMusica", 1f);
            sliderVolume.onValueChanged.AddListener(MudarVolumeMusica);
        }
    }

    void Update()
    {
        var teclado = UnityEngine.InputSystem.Keyboard.current;
        if (teclado == null || !teclado.escapeKey.wasPressedThisFrame) return;
        if (painelPause.activeSelf) RetomarJogo();
        else PausarJogo();
    }

    public void PausarJogo()
    {
        if (Time.timeScale == 0f) return;
        painelPause.SetActive(true);
        if (botaoAbrir != null) botaoAbrir.SetActive(false);
        Time.timeScale = 0f;
    }

    public void RetomarJogo()
    {
        if (!painelPause.activeSelf) return;
        painelPause.SetActive(false);
        if (botaoAbrir != null) botaoAbrir.SetActive(true);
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
