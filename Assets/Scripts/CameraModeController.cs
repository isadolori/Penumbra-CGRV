using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraModeController : MonoBehaviour
{
    public Transform player;
    public float topDownYaw = 90f;
    public float transitionDuration = 0.6f;
    public Vector3 topDownOffset = new Vector3(0, 3, -6);
    public bool useCustomOffset;
    public bool useCustomPitch;
    public float topDownPitch = 25f;
    [Header("TopDown")]
    public float extraHeight = 2f;
    public float extraDistance = 1f;
    [Header("Colisão da câmera")]
    public bool enableCollision = true;
    public LayerMask collisionMask;
    [Min(0.01f)] public float cameraRadius = 0.25f;
    [Min(0f)] public float collisionPadding = 0.1f;
    public float targetHeight = 0.8f;
    [Min(0f)] public float returnSpeed = 5f;
    private float resolvedDistance = -1f;
    private Vector3 normalOffset, fromOffset, toOffset, currentOffset;
    private Quaternion normalRotation, fromRotation, toRotation;
    private float elapsed;
    public Quaternion MovementRotation { get; private set; }

    void Awake()
    {
        if (!player) { enabled = false; return; }
        normalOffset = currentOffset = fromOffset = toOffset = transform.position - player.position;
        normalRotation = fromRotation = toRotation = transform.rotation;
        MovementRotation = normalRotation;
        elapsed = transitionDuration;
    }

    public void SetMode(GameMode mode)
    {
        if (!player) return;
        fromOffset = currentOffset;
        fromRotation = transform.rotation;
        bool top = mode == GameMode.TopDown;
        Quaternion turn = Quaternion.AngleAxis(topDownYaw, Vector3.up);
        toOffset = top ? (useCustomOffset ? topDownOffset : turn * normalOffset) : normalOffset;
        toRotation = top ? turn * normalRotation : normalRotation;
        if (top)
        {
            if (!useCustomOffset)
            {
                Vector3 horizontal = Vector3.ProjectOnPlane(toOffset, Vector3.up);
                toOffset += Vector3.up * extraHeight + horizontal.normalized * extraDistance;
            }
            if (useCustomPitch)
                toRotation = Quaternion.Euler(topDownPitch, toRotation.eulerAngles.y, 0);
            else
            {
                Vector3 look = Vector3.up * targetHeight - toOffset;
                if (look.sqrMagnitude > 0.0001f)
                    toRotation = Quaternion.LookRotation(look, Vector3.up);
            }
        }
        MovementRotation = toRotation;
        elapsed = 0;
    }

    void LateUpdate()
    {
        elapsed += Time.deltaTime;
        float t = transitionDuration <= 0 ? 1 : Mathf.Clamp01(elapsed / transitionDuration);
        t = t * t * (3 - 2 * t);
        // Rotate the offset around the player rather than moving through them.
        currentOffset = Vector3.Slerp(fromOffset, toOffset, t);
        Vector3 desired = player.position + currentOffset;
        Vector3 pivot = player.position + Vector3.up * targetHeight;
        Vector3 delta = desired - pivot;
        float distance = delta.magnitude;
        Vector3 position = desired;
        if (enableCollision && distance > 0.001f)
        {
            Vector3 direction = delta / distance;
            float allowed = distance;
            if (Physics.SphereCast(pivot, cameraRadius, direction, out RaycastHit hit,
                distance, collisionMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0f, hit.distance - collisionPadding);
            if (resolvedDistance < 0f || allowed < resolvedDistance)
                resolvedDistance = allowed;
            else
                resolvedDistance = Mathf.MoveTowards(resolvedDistance, allowed,
                    returnSpeed * Time.deltaTime);
            position = pivot + direction * resolvedDistance;
        }
        else resolvedDistance = -1f;
        transform.SetPositionAndRotation(position,
            Quaternion.Slerp(fromRotation, toRotation, t));
    }
}
