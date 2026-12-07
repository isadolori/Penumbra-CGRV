using UnityEngine;
using UnityEngine.SceneManagement;

public class GerenciadorMusica : MonoBehaviour
{
    public static GerenciadorMusica instancia;
    private AudioSource audioSource;

    [System.Serializable]
    public struct MusicaDaCena
    {
        public string nomeDaCena;
        public AudioClip musica;
    }

    [Header("Lista de Músicas por Cena")]
    public MusicaDaCena[] listaDeMusicas;

    void Awake()
    {
        if (instancia == null)
        {
            instancia = this;
            DontDestroyOnLoad(gameObject);
            audioSource = GetComponent<AudioSource>();

            if (audioSource != null)
            {
                audioSource.spatialBlend = 0f;
                audioSource.loop = true;
                
                audioSource.volume = PlayerPrefs.GetFloat("VolumeMusica", 1f);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (audioSource == null) return;

        foreach (var item in listaDeMusicas)
        {
            if (item.nomeDaCena == cena.name)
            {
                if (audioSource.clip == item.musica && audioSource.isPlaying)
                    return;

                audioSource.clip = item.musica;
                if (item.musica != null)
                    audioSource.Play();
                return;
            }
        }
    }

    // alterar volume no menu
    public void AjustarVolume(float novoVolume)
    {
        if (audioSource != null)
        {
            audioSource.volume = novoVolume;
            PlayerPrefs.SetFloat("VolumeMusica", novoVolume); // salva a escolha
        }
    }
}
