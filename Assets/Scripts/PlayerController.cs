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
    public Animator anim;

    void Start()
    {
        if (rb == null) 
            rb = gameObject.GetComponent<Rigidbody>();

        if (anim == null)
            anim = gameObject.GetComponent<Animator>(); 
        
        rb.freezeRotation = true;
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        RaycastHit hit;
        Vector3 origin = transform.position + Vector3.up * 0.1f; 
        float currentMoveMagnitude = 0f;
        //origin.y += 1;

        bool groundFound = Physics.Raycast(origin, Vector3.down, out hit, groundCheckDistance + 0.1f, terrainLayer);
        isGrounded = groundFound;

        var kb = Keyboard.current;
        float x = GetAxis(kb.dKey, kb.aKey) + GetAxis(kb.rightArrowKey, kb.leftArrowKey);
        float y = GetAxis(kb.wKey, kb.sKey) + GetAxis(kb.upArrowKey, kb.downArrowKey);

        Vector3 targetVelocity = Vector3.zero;

        if (currentMode == GameMode.Platformer)
        {
            //y = 0f;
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
                //rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
                targetVelocity.y = jumpForce;
            }
            currentMoveMagnitude = Mathf.Abs(x);
        }
        else if (currentMode == GameMode.TopDown)
        {
            rb.useGravity = false;
            Vector3 moveDir = new Vector3(x, 0f, y);

            //if (groundFound && hit.collider != null)
            //{
            //    Vector3 movePos = transform.position;
            //    movePos.y = hit.point.y + grountDist;
            //    transform.position = movePos;
            //}

            if (isGrounded)
            {
                moveDir = Vector3.ProjectOnPlane(moveDir, hit.normal).normalized;
                targetVelocity = moveDir * speed;
            }
            else
            {
                targetVelocity = new Vector3(x * speed, -5f, y * speed);
            }

            currentMoveMagnitude = new Vector3(x, y).magnitude;
        }

        //rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.linearVelocity = targetVelocity;

        if (x < 0)
        {
            sr.flipX = true;
        }
        else if (x > 0)
        {
            sr.flipX = false;
        }

       
        if (anim != null)
        {
            anim.SetFloat("Speed", currentMoveMagnitude);
            anim.SetBool("IsGrounded", isGrounded); 
        }

        float verticalVelocity = (currentMode == GameMode.Platformer) ? rb.linearVelocity.y : 0f;
        rb.linearVelocity = new Vector3(x * speed, verticalVelocity, y * speed);
     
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
        }
    }
}
