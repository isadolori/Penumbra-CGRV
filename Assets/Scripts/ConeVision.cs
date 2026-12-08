using UnityEngine;

public class ConeVision : MonoBehaviour
{
    [Min(0.1f)] public float radius = 5f;
    [Range(1f, 180f)] public float angle = 90f;
    [Min(0f)] public float verticalTolerance = 1.5f;
    public Transform eyes;
    public LayerMask obstacleMask;
    public LayerMask playerMask;
    public MeshFilter coneMesh;
    [Range(8, 180)] public int segments = 64;
    public float floorOffset = 0.05f;
    private Mesh mesh;
    private Vector3[] vertices;
    private int[] triangles;
    private Vector3 EyePosition => eyes ? eyes.position : transform.position + Vector3.up * 0.8f;

    public bool CanSee(PlayerHealth player, bool ignorarAngulo = false)
    {
        if (!player || player.IsDead) return false;
        Collider target = player.ColisorAlvo;
        if (!target) return false;
        if ((playerMask.value & (1 << target.gameObject.layer)) == 0) return false;
        Vector3 delta = target.bounds.center - EyePosition;
        Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
        if (Mathf.Abs(delta.y) > verticalTolerance || flat.sqrMagnitude > radius * radius) return false;
        if (!ignorarAngulo && flat.sqrMagnitude > 0.00001f && Vector3.Angle(transform.forward, flat) > angle * 0.5f) return false;
        return !Physics.Linecast(EyePosition, target.bounds.center, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    void Start()
    {
        if (!coneMesh) return;
        segments = Mathf.Clamp(segments, 8, 180);
        mesh = new Mesh { name = "Runtime Vision Cone" };
        mesh.MarkDynamic();
        coneMesh.sharedMesh = mesh;
        vertices = new Vector3[segments + 2];
        triangles = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }
    }

    void LateUpdate()
    {
        if (!mesh || !coneMesh) return;
        Vector3 origin = EyePosition;
        Vector3 floor = new Vector3(origin.x, transform.position.y + floorOffset, origin.z);
        vertices[0] = coneMesh.transform.InverseTransformPoint(floor);
        int count = vertices.Length - 2;
        for (int i = 0; i <= count; i++)
        {
            float a = Mathf.Lerp(-angle * 0.5f, angle * 0.5f, (float)i / count);
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * transform.forward;
            dir.y = 0f; dir.Normalize();
            float distance = radius;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, radius, obstacleMask, QueryTriggerInteraction.Ignore))
                distance = hit.distance;
            vertices[i + 1] = coneMesh.transform.InverseTransformPoint(floor + dir * distance);
        }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void OnDestroy() { if (mesh) Destroy(mesh); }
}