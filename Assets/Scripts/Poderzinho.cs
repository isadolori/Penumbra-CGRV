using UnityEngine;

public class Poderzinho : MonoBehaviour
{
    SpriteRenderer visual;
    Sprite[] quadros;
    Vector3 velocidade;
    float duracao;
    float tempoPorQuadro;
    float tempo;
    bool repetir;

    public void Iniciar(SpriteRenderer renderer, Sprite[] sprites, Vector3 deslocamento,
        float duracaoEfeito, float intervalo, bool repetirAnimacao)
    {
        visual = renderer;
        quadros = sprites;
        velocidade = deslocamento;
        tempoPorQuadro = Mathf.Max(0.01f, intervalo);
        repetir = repetirAnimacao;
        duracao = repetir ? duracaoEfeito : quadros.Length * tempoPorQuadro;
        visual.sprite = quadros[0];
    }

    void Update()
    {
        if (visual == null) return;
        tempo += Time.deltaTime;
        if (tempo >= duracao)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += velocidade * Time.deltaTime;
        int quadro = Mathf.FloorToInt(tempo / tempoPorQuadro);
        visual.sprite = repetir ? quadros[quadro % quadros.Length] : quadros[Mathf.Min(quadro, quadros.Length - 1)];
    }
}
