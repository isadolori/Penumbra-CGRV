using UnityEngine;
using UnityEngine.InputSystem;

public enum GameMode { TopDown, Platformer }

public class PlayerController : MonoBehaviour
{
    public GameMode currentMode = GameMode.Platformer;

    [Header("Movimentação")]
    public float speed = 2f;
    public float grountDist = 0.21f;

    [Header("Salto")]
    public float jumpForce = 4f;
    public float groundCheckDistance = 0.2f;
    private bool isGrounded;

    [Header("Referências")]
    public LayerMask terrainLayer;
    public Rigidbody rb;
    public SpriteRenderer sr;
    public bool comLanterna;
    public Animator anim;
    public RuntimeAnimatorController animatorComLanterna; 
    private RuntimeAnimatorController animatorSemLanterna;

    void Start()
    {
        if (rb == null) 
            rb = gameObject.GetComponent<Rigidbody>();
        
        if (anim == null)
            anim = GetComponentInChildren<Animator>();
        
        rb.freezeRotation = true;

        if (anim != null)
        animatorSemLanterna = anim.runtimeAnimatorController;
   
        // if (PlayerPrefs.GetInt("TemLanterna", 0) == 1)
        // {
        //     EquiparLanterna();
        // }
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        RaycastHit hit;
        Vector3 origin = transform.position + Vector3.up * 0.1f; 

        bool groundFound = Physics.Raycast(origin, Vector3.down, out hit, groundCheckDistance + 0.1f, terrainLayer);
        isGrounded = groundFound;

        var kb = Keyboard.current;
        float x = GetAxis(kb.dKey, kb.aKey) + GetAxis(kb.rightArrowKey, kb.leftArrowKey);
        float y = GetAxis(kb.wKey, kb.sKey) + GetAxis(kb.upArrowKey, kb.downArrowKey);

        Vector3 targetVelocity = Vector3.zero;

        if (currentMode == GameMode.Platformer)
        {
            rb.useGravity = true;
            Vector3 moveDir = new Vector3(x, 0f, 0f);

            if (isGrounded)
            {
                moveDir = Vector3.ProjectOnPlane(moveDir, hit.normal).normalized;
            }

            targetVelocity = moveDir * speed;
            targetVelocity.y = rb.linearVelocity.y; 

            if (kb.spaceKey.wasPressedThisFrame && isGrounded)
            {
                targetVelocity.y = jumpForce;
            }
        }
        else if (currentMode == GameMode.TopDown)
        {
            rb.useGravity = false;
            Vector3 moveDir = new Vector3(x, 0f, y);

            if (isGrounded)
            {
                moveDir = Vector3.ProjectOnPlane(moveDir, hit.normal).normalized;
                targetVelocity = moveDir * speed;
            }
            else
            {
                targetVelocity = new Vector3(x * speed, -5f, y * speed);
            }
        }

        rb.linearVelocity = targetVelocity;

        // Vira o sprite para esquerda/direita
        if (x < 0)
        {
            sr.flipX = true;
        }
        else if (x > 0)
        {
            sr.flipX = false;
        }

        AtualizarAnimacao(x, y);
    }

    private void AtualizarAnimacao(float x, float y)
    {
        if (anim == null) return;

        bool isMoving = (currentMode == GameMode.Platformer) 
            ? Mathf.Abs(x) > 0.01f 
            : (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f);

        anim.SetBool("IsRunning", isMoving);

        // Envia a direção para a Blend Tree
        if (currentMode == GameMode.Platformer)
        {
            anim.SetFloat("MoveX", Mathf.Abs(x)); // Usa Abs pois o flipX já vira o sprite
            anim.SetFloat("MoveZ", 0f);
        }
        else if (currentMode == GameMode.TopDown)
        {
            anim.SetFloat("MoveX", Mathf.Abs(x));
            anim.SetFloat("MoveZ", y); // y positivo = costas (+Z), y negativo = frente (-Z)
        }
    }

  
    public void EquiparLanterna()
    {
        PlayerPrefs.SetInt("TemLanterna", 1);
        PlayerPrefs.Save();

        if (anim != null && animatorComLanterna != null)
        {
            anim.runtimeAnimatorController = animatorComLanterna;
        }
    }

    public void RemoverLanterna()
    {
        comLanterna = false;
        PlayerPrefs.SetInt("TemLanterna", 0);
        PlayerPrefs.Save();

        if (anim != null && animatorSemLanterna != null)
        {
            anim.runtimeAnimatorController = animatorSemLanterna;
        }
    }

    private float GetAxis(UnityEngine.InputSystem.Controls.KeyControl positiveKey, UnityEngine.InputSystem.Controls.KeyControl negativeKey)
    {
        return (positiveKey.isPressed ? 1f : 0f) - (negativeKey.isPressed ? 1f : 0f);
    }

    public void SetGameMode(GameMode mode)
    {
        currentMode = mode;
        
        if (mode == GameMode.Platformer)
        {
            Vector3 alignedPosition = transform.position;
            alignedPosition.z = 0f;
            transform.position = alignedPosition;

            if (anim != null) anim.SetFloat("MoveZ", 0f);
        }
    }
}