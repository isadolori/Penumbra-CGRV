using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class LampPuzzle : MonoBehaviour
{
   
    public RotatablePiece[] pieces;
    public GameObject completedLamp;
    public UnityEvent onPuzzleSolved;
    public Image lampBackground;
    public Sprite[] stageSprites;
    public float delayAfterSolved = 3.0f;

    [HideInInspector] public bool isSolved = false;
    private int currentIndex = 0;

    void OnEnable()
    {
        isSolved = false;
        currentIndex = 0;
        if (completedLamp) completedLamp.SetActive(false);

       
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] != null)
                pieces[i].gameObject.SetActive(i == 0);
        }
        
        UpdateBackground();
    }

    public void UpdateBackground()
    {
        if (lampBackground == null || stageSprites == null || stageSprites.Length == 0)
            return;

        int index = Mathf.Clamp(currentIndex, 0, stageSprites.Length - 1);
        lampBackground.sprite = stageSprites[index];
    }

    
    public void PieceCompleted(RotatablePiece piece)
    {
        if (isSolved) return;

        currentIndex++;
        UpdateBackground();

        if (piece != null)
            Destroy(piece.gameObject);

        if (currentIndex >= pieces.Length)
            OnSolved();
        else if (pieces[currentIndex] != null)
            pieces[currentIndex].gameObject.SetActive(true);
    }

    void OnSolved()
    {
        isSolved = true;
        Debug.Log("Lâmpada consertada!");

        if (completedLamp) completedLamp.SetActive(true);
        StartCoroutine(WaitAndTriggerSolved());
    }

    IEnumerator WaitAndTriggerSolved()
    {
        yield return new WaitForSeconds(delayAfterSolved);
        onPuzzleSolved?.Invoke();
    }
    
}