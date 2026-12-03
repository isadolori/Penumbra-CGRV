using UnityEngine;
using System.Collections.Generic;

public class FloatingOrb : MonoBehaviour
{
    [Header("Alvo")]
    public Transform player;

    [Header("Posição Relativa (Offset)")]
    [Tooltip("Ex: Orb 1 (1.2, 1.8, -0.5) | Orb 2 (-1.2, 1.6, -0.5)")]
    public Vector3 offset = new Vector3(1.2f, 1.8f, -0.5f);

    [Header("Suavização de Movimento")]
    public float smoothTime = 0.3f;
    public float rotationSpeed = 5f;

    [Header("Flutuação")]
    public float floatAmplitude = 0.25f;
    public float floatFrequency = 2f;
    [Tooltip("Mudar valor entre os orbs para não flutuarem juntos (ex: 0 e 1.5)")]
    public float floatPhaseOffset = 0f;

    [Header("Separação (Evitar Colisão entre Orbs)")]
    [Tooltip("Distância mínima que os orbs mantêm um do outro")]
    public float separationRadius = 0.8f;
    [Tooltip("Força com que se repelem ao chegar perto")]
    public float separationStrength = 2.0f;

    // Lista que guarda todos os orbs ativos na cena automaticamente
    private static List<FloatingOrb> allOrbs = new List<FloatingOrb>();
    private Vector3 currentVelocity = Vector3.zero;

    void OnEnable()
    {
        if (!allOrbs.Contains(this))
            allOrbs.Add(this);
    }

    void OnDisable()
    {
        allOrbs.Remove(this);
    }

    void LateUpdate()
    {
        if (player == null) return;

        // Posição base relativa ao player
        Vector3 targetPosition = player.TransformPoint(offset);

        // Flutuação vertical com defasagem
        float hoverOffset = Mathf.Sin((Time.time * floatFrequency) + floatPhaseOffset) * floatAmplitude;
        targetPosition.y += hoverOffset;

        // Calcula repulsão de outros orbs próximos
        Vector3 separationForce = CalculateSeparation();
        targetPosition += separationForce;

        // Move suavemente ate a posição final
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref currentVelocity,
            smoothTime
        );

        // 5. Rotação alinhada ao player
        Quaternion targetRotation = Quaternion.LookRotation(player.forward);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private Vector3 CalculateSeparation()
    {
        Vector3 pushForce = Vector3.zero;

        foreach (FloatingOrb otherOrb in allOrbs)
        {
            if (otherOrb == this) continue;

            // Vetor apontando do outro orb para este
            Vector3 diff = transform.position - otherOrb.transform.position;
            float distance = diff.magnitude;

            // Se estiverem dentro do raio mínimo, aplica força de afastamento
            if (distance < separationRadius && distance > 0.001f)
            {
                // Quanto mais perto, mais forte o empurrão
                float strength = (separationRadius - distance) / separationRadius;
                pushForce += diff.normalized * strength * separationStrength;
            }
        }

        return pushForce;
    }

    // Desenha o raio de separação no Editor da Unity para facilitar o ajuste
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, separationRadius * 0.5f);
    }
}
