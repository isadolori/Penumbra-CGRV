using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class WallOcclusionFade : MonoBehaviour
{
    public PlayerController player;
    public LayerMask occlusionMask;
    public bool onlyTopDown = true;
    [Range(0.05f, 0.95f)] public float fadedAlpha = 0.25f;
    [Min(0.01f)] public float fadeSpeed = 5f;
    [Min(0f)] public float probeRadius = 0.12f;
    public Vector3 targetOffset = new Vector3(0, 0.8f, 0);
    private readonly HashSet<FadeableWall> hitWalls = new HashSet<FadeableWall>();
    private readonly HashSet<FadeableWall> tracked = new HashSet<FadeableWall>();
    private readonly List<FadeableWall> remove = new List<FadeableWall>();

    void LateUpdate()
    {
        hitWalls.Clear();
        if (player && (!onlyTopDown || player.currentMode == GameMode.TopDown))
        {
            Vector3 origin = transform.position;
            Vector3 delta = player.transform.position + targetOffset - origin;
            float distance = delta.magnitude;
            if (distance > 0.001f)
            {
                RaycastHit[] hits = probeRadius > 0f
                    ? Physics.SphereCastAll(origin, probeRadius, delta / distance, distance, occlusionMask, QueryTriggerInteraction.Ignore)
                    : Physics.RaycastAll(origin, delta / distance, distance, occlusionMask, QueryTriggerInteraction.Ignore);
                foreach (RaycastHit hit in hits) Register(hit.collider);
                if (probeRadius > 0f)
                    foreach (Collider c in Physics.OverlapSphere(origin, probeRadius, occlusionMask, QueryTriggerInteraction.Ignore)) Register(c);
            }
        }
        tracked.UnionWith(hitWalls);
        remove.Clear();
        foreach (FadeableWall wall in tracked)
        {
            if (!wall || !wall.isActiveAndEnabled) { remove.Add(wall); continue; }
            bool blocked = hitWalls.Contains(wall);
            bool restored = wall.TickFade(blocked ? fadedAlpha : 1f, fadeSpeed, Time.deltaTime);
            if (!blocked && restored) remove.Add(wall);
        }
        foreach (FadeableWall wall in remove) tracked.Remove(wall);
    }
    void Register(Collider c)
    {
        if (!c) return;
        FadeableWall wall = c.GetComponentInParent<FadeableWall>();
        if (wall && wall.IsReady && wall.isActiveAndEnabled) hitWalls.Add(wall);
    }
    void OnDisable()
    {
        foreach (FadeableWall wall in tracked) if (wall) wall.Restore();
        tracked.Clear(); hitWalls.Clear(); remove.Clear();
    }
}
