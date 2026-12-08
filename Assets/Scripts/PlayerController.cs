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
    public Vector3 DirecaoMovimento { get; private set;}
    [Header("Referências")]
    public LayerMask terrainLayer;
    public Rigidbody rb;
    public CameraModeController cameraModeController;
    public SpriteRenderer sr;
    public bool comLanterna;
    public Animator anim;
    public RuntimeAnimatorController animatorComLanterna; 
    private RuntimeAnimatorController animatorSemLanterna;
    private Vector3 knockback;
    private float knockbackUntil;
    private float knockbackStart;

    public void ApplyKnockback(Vector3 direction, float force, float duration)
    {
        direction.y = 0f;
        if (currentMode == GameMode.Platformer) direction.z = 0f;
        knockback = direction.normalized * force;
        knockbackStart = Time.time;
        knockbackUntil = Time.time + Mathf.Max(0.01f, duration);
    }

    void Start()
    {
        if (rb == null) 
            rb = gameObject.GetComponent<Rigidbody>();        
        if (anim == null)
            anim = GetComponentInChildren<Animator>();        
        rb.freezeRotation = true;
        if (currentMode == GameMode.Platformer)
            rb.constraints |= RigidbodyConstraints.FreezePositionZ;
        else
            rb.constraints &= ~RigidbodyConstraints.FreezePositionZ;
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
            speed = 6f;
            if (kb.spaceKey.wasPressedThisFrame && isGrounded)
            {
                targetVelocity.y = jumpForce;
            }
        }
        else if (currentMode == GameMode.TopDown)
        {
            rb.useGravity = false;
            Quaternion view = cameraModeController != null
                ? cameraModeController.MovementRotation : Quaternion.identity;
            Quaternion yaw = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            Vector3 moveDir = yaw * Vector3.ClampMagnitude(new Vector3(x, 0f, y), 1f);
            if (moveDir.sqrMagnitude > 0.001f) DirecaoMovimento = moveDir.normalized;
            speed = 4.5f;
            if (isGrounded)
            {
                moveDir = Vector3.ProjectOnPlane(moveDir, hit.normal).normalized;
                targetVelocity = moveDir * speed;
            }
            else
            {
                targetVelocity = moveDir * speed + Vector3.down * 5f;
            }
        }

        if (Time.time < knockbackUntil)
        {
            float factor = Mathf.InverseLerp(knockbackUntil, knockbackStart, Time.time);
            Vector3 push = knockback * factor;
            // Sweep the real Rigidbody shape before adding the impulse.
            if (push.sqrMagnitude > 0.0001f && rb.SweepTest(push.normalized,
                out RaycastHit wall, push.magnitude * Time.fixedDeltaTime + 0.05f,
                QueryTriggerInteraction.Ignore))
            {
                push = Vector3.ProjectOnPlane(push, wall.normal);
                push.y = 0f;
                }
            if (currentMode == GameMode.Platformer) push.z = 0f;
            targetVelocity += push;
        }
        rb.linearVelocity = targetVelocity;
        // Vira o sprite para esquerda/direita
        if (sr != null && x < 0)
        {
            sr.flipX = true;
        }
        else if (sr != null && x > 0)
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
        if (currentMode == GameMode.Platformer)
        {
            anim.SetFloat("MoveX", Mathf.Abs(x)); 
            anim.SetFloat("MoveZ", 0f);
        }
        else if (currentMode == GameMode.TopDown)
        {
            anim.SetFloat("MoveX", Mathf.Abs(x));
            anim.SetFloat("MoveZ", y); 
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
        if (currentMode == mode) return;
        currentMode = mode;
        DirecaoMovimento = Vector3.zero;
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb == null) return;
        // Lock the lateral plane at the current depth, never teleport to Z = 0.
        if (mode == GameMode.Platformer)
        {
            rb.constraints |= RigidbodyConstraints.FreezePositionZ;
            Vector3 velocity = rb.linearVelocity;
            velocity.z = 0f;
            rb.linearVelocity = velocity;
            knockback.z = 0f;
        }
        else
        {
            rb.constraints &= ~RigidbodyConstraints.FreezePositionZ;
        }
    }
}