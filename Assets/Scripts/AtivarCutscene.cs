using UnityEngine;
using UnityEngine.Playables;

public class AtivarCutscene : MonoBehaviour
{
    public PlayableDirector timeline;

    public void IniciarJogo()
    {
        if (timeline != null) timeline.Play();
    }
}