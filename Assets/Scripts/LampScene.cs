using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class LampScene : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Drag the 'Press E to pick up the lamp' text from the Canvas")]
    public GameObject interactionText;

    [Header("Quest Event")]
    [Tooltip("What happens when the player picks up the lamp (e.g., open minigame or start quest)")]
    public UnityEvent onPickUpLamp;

    private bool isPlayerNear = false;

    void Start()
    {
        if (interactionText != null)
            interactionText.SetActive(false);
    }

    void Update()
    {
        if (isPlayerNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            PickUpLamp();
        }
    }

    private void PickUpLamp()
    {
        if (interactionText != null)
            interactionText.SetActive(false);

        
        onPickUpLamp?.Invoke();

      
        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            if (interactionText != null)
                interactionText.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
            if (interactionText != null)
                interactionText.SetActive(false);
        }
    }
}