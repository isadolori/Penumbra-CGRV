using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class AtivarCutscene : MonoBehaviour
{
    public PlayableDirector timeline;
    public string nomeDaProximaCena = "SceneVilarejo";
    public GameObject botaoSkip;

    private void OnEnable()
    {
        if (timeline != null)
            timeline.stopped += OnCutsceneTerminou;
    }

    private void OnDisable()
    {
        if (timeline != null)
            timeline.stopped -= OnCutsceneTerminou;
    }

    public void IniciarJogo()
    {
        if (botaoSkip != null)
            botaoSkip.SetActive(true);

        if (timeline != null)
            timeline.Play();
    }

    public void PularCutscene()
    {
        if (timeline != null)
            timeline.Stop();
    }

    private void OnCutsceneTerminou(PlayableDirector director)
    {
        if (botaoSkip != null)
            botaoSkip.SetActive(false);

        Time.timeScale = 1f;
        SceneManager.LoadScene(nomeDaProximaCena);
    }
}
