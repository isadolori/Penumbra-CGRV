using UnityEngine;

// Participa da mesma resolução de impacto dos demais alvos de Poderzinho.
public sealed class AlvoDoNucleo : VidaInimigo
{
    public LutaDoNucleo Luta { private get; set; }

    public override void ReceberDano(int dano)
    {
        if (dano > 0 && Luta != null) Luta.RegistrarAcerto(this);
    }
}
