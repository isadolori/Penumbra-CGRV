using UnityEngine;

[DisallowMultipleComponent]
public class VidaInimigo : MonoBehaviour
{
    [SerializeField, Min(1)] int vidaMaxima = 3;
    int vida;
    public bool Morto => vida <= 0;

    protected virtual void Awake()
    {
        vida = Mathf.Max(1, vidaMaxima);
    }

    public virtual void ReceberDano(int dano)
    {
        if (Morto || dano <= 0) return;
        vida = Mathf.Max(0, vida - dano);
        if (Morto)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
