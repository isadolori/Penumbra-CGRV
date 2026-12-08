using UnityEngine;
using UnityEngine.InputSystem;

public enum GameMode { TopDown, Platformer }

public class PlayerController : MonoBehaviour
{
    public GameMode currentMode = GameMode.Platformer;

    [Header("Movimentação")]
    public float speedPlataforma = 6f;
    public float speedTopDown = 4.5f;

    [Header("Rampas")]
    public float maxSlopeAngle = 50f;
    public float stickToGround = 2f;

    [Header("Salto")]
    public float jumpForce = 4f;
    public float groundCheckDistance = 0.2f;

    [Header("Referências")]
    public LayerMask terrainLayer;
    public Rigidbody rb;
    public Collider col;
    public CameraModeController cameraModeController;
    public SpriteRenderer sr;
    public bool comLanterna;
    public Animator anim;
    public RuntimeAnimatorController animatorComLanterna;
    private RuntimeAnimatorController animatorSemLanterna;
    public Vector3 DirecaoMovimento { get; private set; }
    private RuntimeAnimatorController controladorVerificado;
    private bool temMoveX, temMoveZ;
    private bool isGrounded;
    private Vector3 groundNormal = Vector3.up;
    private float groundAngle;
    private float ignoreGroundUntil;
    private float inputX, inputY;
    private bool jumpRequested;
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
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (col == null) col = GetComponent<Collider>();
        if (anim == null) anim = GetComponentInChildren<Animator>();

        rb.isKinematic = false;
        rb.freezeRotation = true;
        rb.constraints &= ~RigidbodyConstraints.FreezePositionY;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (currentMode == GameMode.Platformer)
            rb.constraints |= RigidbodyConstraints.FreezePositionZ;
        else
            rb.constraints &= ~RigidbodyConstraints.FreezePositionZ;

        if (anim != null)
            animatorSemLanterna = anim.runtimeAnimatorController;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        inputX = Mathf.Clamp(GetAxis(kb.dKey, kb.aKey) + GetAxis(kb.rightArrowKey, kb.leftArrowKey), -1f, 1f);
        inputY = Mathf.Clamp(GetAxis(kb.wKey, kb.sKey) + GetAxis(kb.upArrowKey, kb.downArrowKey), -1f, 1f);

        if (currentMode == GameMode.Platformer && kb.spaceKey.wasPressedThisFrame)
            jumpRequested = true;

        // Vira o sprite para esquerda/direita
        if (sr != null)
        {
            if (inputX < 0) sr.flipX = true;
            else if (inputX > 0) sr.flipX = false;
        }

        AtualizarAnimacao(inputX, inputY);
    }

    void FixedUpdate()
    {
        CheckGround();

        Vector3 move = GetMoveDirection();
        if (currentMode == GameMode.TopDown && move.sqrMagnitude > 0.001f)
            DirecaoMovimento = move.normalized;
        float spd = currentMode == GameMode.Platformer ? speedPlataforma : speedTopDown;
        Vector3 horizontal = move * spd;

        Vector3 target;
        bool podeAndar = isGrounded && groundAngle <= maxSlopeAngle;

        if (podeAndar)
        {
            rb.useGravity = false;
            target = AlongSlope(horizontal, groundNormal);

            if (horizontal.sqrMagnitude > 0.0001f)
                target -= groundNormal * stickToGround;

            if (jumpRequested)
            {
                target = horizontal;
                target.y = jumpForce;
                rb.useGravity = true;
                isGrounded = false;
                ignoreGroundUntil = Time.fixedTime + 0.15f;
            }
        }
        else
        {
            rb.useGravity = true;

            if (isGrounded)
            {
                Vector3 n = groundNormal; n.y = 0f;
                if (n.sqrMagnitude > 0.0001f)
                {
                    n.Normalize();
                    float d = Vector3.Dot(horizontal, n);
                    if (d < 0f) horizontal -= n * d;
                }
            }

            target = horizontal;
            target.y = rb.linearVelocity.y;
        }

        jumpRequested = false;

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
            target += push;
        }

        if (currentMode == GameMode.Platformer) target.z = 0f;
        rb.linearVelocity = target;
    }

    private void CheckGround()
    {
        isGrounded = false;
        groundNormal = Vector3.up;
        groundAngle = 0f;

        if (Time.fixedTime < ignoreGroundUntil || col == null) return;

        Bounds b = col.bounds;
        float castRadius = Mathf.Min(b.extents.x, b.extents.z) * 0.9f;
        float dist = (b.extents.y - castRadius) + groundCheckDistance;
        int mask = terrainLayer.value != 0 ? terrainLayer.value : Physics.DefaultRaycastLayers;
        if (Physics.SphereCast(b.center, castRadius, Vector3.down, out RaycastHit hit,
            dist, mask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.attachedRigidbody == rb) return;
            isGrounded = true;
            groundNormal = hit.normal;
            groundAngle = Vector3.Angle(hit.normal, Vector3.up);
        }
    }

    private static Vector3 AlongSlope(Vector3 horizontal, Vector3 n)
    {
        if (horizontal.sqrMagnitude < 0.0001f) return Vector3.zero;
        Vector3 v = horizontal;
        v.y = -(n.x * horizontal.x + n.z * horizontal.z) / Mathf.Max(n.y, 0.01f);
        return v.normalized * horizontal.magnitude;
    }

    private Vector3 GetMoveDirection()
    {
        if (currentMode == GameMode.Platformer)
            return new Vector3(inputX, 0f, 0f);

        Quaternion view = cameraModeController != null
            ? cameraModeController.MovementRotation : Quaternion.identity;
        Quaternion yaw = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
        return yaw * Vector3.ClampMagnitude(new Vector3(inputX, 0f, inputY), 1f);
    }

    private void AtualizarAnimacao(float x, float y)
    {
        if (anim == null) return;

        bool isMoving = (currentMode == GameMode.Platformer)
            ? Mathf.Abs(x) > 0.01f
            : (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f);

        anim.SetBool("IsRunning", isMoving);
        if (controladorVerificado != anim.runtimeAnimatorController)
        {
            controladorVerificado = anim.runtimeAnimatorController;
            temMoveX = temMoveZ = false;
            foreach (var parametro in anim.parameters)
            {
                if (parametro.type != AnimatorControllerParameterType.Float) continue;
                if (parametro.name == "MoveX") temMoveX = true;
                if (parametro.name == "MoveZ") temMoveZ = true;
            }
        }
        if (temMoveX) anim.SetFloat("MoveX", Mathf.Abs(x));
        if (temMoveZ) anim.SetFloat("MoveZ", currentMode == GameMode.TopDown ? y : 0f);
    }

    public void EquiparLanterna()
    {
        PlayerPrefs.SetInt("TemLanterna", 1);
        PlayerPrefs.Save();

        if (anim != null && animatorComLanterna != null)
            anim.runtimeAnimatorController = animatorComLanterna;
    }

    public void RemoverLanterna()
    {
        comLanterna = false;
        PlayerPrefs.SetInt("TemLanterna", 0);
        PlayerPrefs.Save();

        if (anim != null && animatorSemLanterna != null)
            anim.runtimeAnimatorController = animatorSemLanterna;
    }

    private float GetAxis(UnityEngine.InputSystem.Controls.KeyControl positiveKey,
                          UnityEngine.InputSystem.Controls.KeyControl negativeKey)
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