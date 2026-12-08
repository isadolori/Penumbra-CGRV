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
        if (instancia == this)
            SceneManager.sceneLoaded += AoCarregarCena;
    }

    void Start()
    {
        if (instancia == this)
            AoCarregarCena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (audioSource == null || modo == LoadSceneMode.Additive || listaDeMusicas == null)
            return;

        AudioClip musica = audioSource.clip;
        foreach (var item in listaDeMusicas)
        {
            if (item.musica == null) continue;
            if (musica == null) musica = item.musica;
            if (item.nomeDaCena != cena.name) continue;
            musica = item.musica;
            break;
        }

        if (musica == null || (audioSource.clip == musica && audioSource.isPlaying))
            return;

        audioSource.clip = musica;
        audioSource.Play();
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
