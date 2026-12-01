using UnityEngine;
using UnityEngine.EventSystems;

public class RotatablePiece : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Encaixe")]
    public RectTransform slot;          // onde a peça deve ficar
    public float snapDistance = 60f;    // distância para encaixar

    [Header("Rotação")]
    public float correctAngle = 0f;     // ângulo certo (0, 90, 180, 270)
    public float rotationStep = 90f;
    public bool randomizeOnStart = true;

    public LampPuzzle puzzle;

    private RectTransform rect;
    private Canvas canvas;
    private CanvasGroup group;
    private Vector2 startPos;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        startPos = rect.anchoredPosition;
    }

    void OnEnable()
    {
        rect.anchoredPosition = startPos;
        group.alpha = 1f;

        if (randomizeOnStart)
        {
            
            int turns = Random.Range(1, 4);
            rect.localRotation = Quaternion.Euler(0, 0, correctAngle - rotationStep * turns);
        }
    }

    bool RotationIsCorrect()
    {
        float z = rect.localEulerAngles.z;
        return Mathf.Abs(Mathf.DeltaAngle(z, correctAngle)) < 1f;
    }

    bool Locked => puzzle != null && puzzle.isSolved;

   
    public void OnPointerClick(PointerEventData e)
    {
        if (Locked) return;
        rect.Rotate(0, 0, -rotationStep);
    }

   
    public void OnBeginDrag(PointerEventData e)
    {
        if (Locked) return;
        group.alpha = 0.8f;
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData e)
    {
        if (Locked) return;
        rect.anchoredPosition += e.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (Locked) return;
        group.alpha = 1f;

        float dist = Vector2.Distance(rect.position, slot.position);
        float limite = snapDistance * canvas.scaleFactor;

        bool pertoDoSlot = dist <= limite;

        if (pertoDoSlot && RotationIsCorrect())
        {
            rect.position = slot.position;
            if (puzzle != null) puzzle.PieceCompleted(this);
        }
        else
        {
            
            rect.anchoredPosition = startPos;
        }
    }
}