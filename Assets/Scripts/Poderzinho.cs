using UnityEngine;

public class Poderzinho : MonoBehaviour
{
    SpriteRenderer visual;
    Sprite[] quadros;
    Sprite[] quadrosImpacto;
    Transform dono;
    Vector3 velocidade;
    float duracao;
    float tempoPorQuadro;
    float tempoPorQuadroImpacto;
    float tempo;
    float raio;
    int dano;
    int camadas;
    bool repetir;
    bool deLucy;
    bool impacto;
    bool procurarSobreposicao;

    public void Iniciar(SpriteRenderer renderer, Sprite[] sprites, Vector3 deslocamento,
        float duracaoEfeito, float intervalo, bool repetirAnimacao,Transform origem,
        bool pertenceALucy, int danoDoPoder, float raioDoPoder, Sprite[] explosao, float intervaloImpacto)
    {
        visual = renderer;
        quadros = sprites;
        velocidade = deslocamento;
        tempoPorQuadro = Mathf.Max(0.01f, intervalo);
        repetir = repetirAnimacao;
        duracao = repetir ? duracaoEfeito : quadros.Length * tempoPorQuadro;
        dono = origem;
        deLucy = pertenceALucy;
        dano = danoDoPoder;
        raio = Mathf.Max(0.01f, raioDoPoder);
        quadrosImpacto = explosao;
        tempoPorQuadroImpacto = Mathf.Max(0.01f, intervaloImpacto);
        camadas = LayerMask.GetMask("Default", "Terrain", "Obstacle", "Player", "Enemy", "FadeObstacle");
        procurarSobreposicao = true;
        visual.sprite = quadros[0];
    }

    void Update()
    {
        if (visual == null || Time.deltaTime <= 0f) return;
        if (!impacto && Avancar(Mathf.Min(Time.deltaTime, duracao - tempo)))
            return;
        tempo += Time.deltaTime;
        if (tempo >= duracao)
        {
            Destroy(gameObject);
            return;
        }
        int quadro = Mathf.FloorToInt(tempo / tempoPorQuadro);
        visual.sprite = repetir
            ? quadros[quadro % quadros.Length]
            : quadros[Mathf.Min(quadro, quadros.Length - 1)];
    }

    bool Avancar(float intervalo)
    {
        Vector3 inicio = transform.position;
        Vector3 passo = velocidade * intervalo;
        if (procurarSobreposicao)
        {
            procurarSobreposicao = false;
            foreach (Collider colisor in Physics.OverlapSphere(
                         inicio, raio, camadas, QueryTriggerInteraction.Collide))
            {
                if (!IdentificarAlvo(colisor, out var lucy, out var inimigo))
                    continue;
                if (lucy == null && inimigo == null)
                    continue;
                Atingir(inicio, lucy, inimigo);
                return true;
            }
        }
        float distancia = passo.magnitude;
        if (distancia <= 0f) return false;
        RaycastHit? acerto = null;
        PlayerHealth lucyAtingida = null;
        VidaInimigo inimigoAtingido = null;
        foreach (RaycastHit hit in Physics.SphereCastAll(
                     inicio, raio, passo / distancia, distancia,
                     camadas, QueryTriggerInteraction.Collide))
        {
            if (acerto.HasValue && hit.distance >= acerto.Value.distance)
                continue;
            if (!IdentificarAlvo(hit.collider, out var lucy, out var inimigo))
                continue;
            acerto = hit;
            lucyAtingida = lucy;
            inimigoAtingido = inimigo;
        }
        if (acerto.HasValue)
        {
            Atingir(acerto.Value.point, lucyAtingida, inimigoAtingido);
            return true;
        }
        transform.position = inicio + passo;
        return false;
    }

    bool IdentificarAlvo(Collider colisor, out PlayerHealth lucy, out VidaInimigo inimigo)
    {
        lucy = null;
        inimigo = null;
        if (colisor == null || (dono != null && colisor.transform.IsChildOf(dono)))
            return false;
        lucy = colisor.GetComponentInParent<PlayerHealth>();
        if (lucy != null)
            return !deLucy && !lucy.IsDead;
        inimigo = colisor.GetComponentInParent<VidaInimigo>();
        if (inimigo != null)
            return deLucy && !inimigo.Morto;
        return !colisor.isTrigger;
    }

    void Atingir(Vector3 ponto, PlayerHealth lucy, VidaInimigo inimigo)
    {
        impacto = true;
        if (lucy != null) lucy.TryTakeDamage(dano);
        if (inimigo != null) inimigo.ReceberDano(dano);
        if (quadrosImpacto == null || quadrosImpacto.Length == 0)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = ponto;
        quadros = quadrosImpacto;
        tempoPorQuadro = tempoPorQuadroImpacto;
        duracao = tempoPorQuadro * quadros.Length;
        tempo = 0f;
        repetir = false;
        visual.sprite = quadros[0];
    }
}