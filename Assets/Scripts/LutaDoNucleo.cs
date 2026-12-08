using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public sealed class LutaDoNucleo : MonoBehaviour
{
    enum Fase { Orbita, Descida, Solo, Retorno, Explosao, Vitoria }
    [SerializeField] Transform sombra, luzDoNucleo;
    [SerializeField] GameObject particulasFinais;
    [SerializeField] Texture2D fenda, implosao, rajada;
    [SerializeField] string cenaFinal = "SceneFinal";
    [SerializeField] UnityEvent aoConcluir = new UnityEvent();

    readonly List<Sprite> spritesTemporarios = new List<Sprite>();
    Sprite[] fendaFrames, implosaoFrames, rajadaFrames;
    SpriteRenderer corpo, portal;
    AlvoDoNucleo alvoCore, alvoSombra;
    PlayerHealth lucy;
    Vector3 centro, destino;
    Fase fase;
    int ciclo = 1, acertos;
    float angulo, tempoFase, espera, aviso, flash;
    bool golpePreparado;
    Vector3 localAvisado;
    GUIStyle legenda;

    Sprite[] Quadros(Texture2D textura, int colunas, int linhas, int quantidade)
    {
        var quadros = new Sprite[quantidade];
        float w = textura.width / (float)colunas, h = textura.height / (float)linhas;
        for (int i = 0; i < quantidade; i++)
        {
            var recorte = new Rect((i % colunas)*w, (linhas-1-i/colunas)*h, w, h);
            quadros[i] = Sprite.Create(textura, recorte, Vector2.one*.5f, h, 0, SpriteMeshType.FullRect);
            spritesTemporarios.Add(quadros[i]);
        }
        return quadros;
    }

    AlvoDoNucleo Alvo(string nome, Transform pai, float raio, float altura)
    {
        var g = new GameObject(nome);
        g.transform.SetParent(pai, false);
        var escala = pai.lossyScale;
        g.transform.localScale = new Vector3(1/escala.x, 1/escala.y, 1/escala.z);
        var c = g.AddComponent<CapsuleCollider>();
        c.radius = raio; c.height = altura; c.isTrigger = true;
        var alvo = g.AddComponent<AlvoDoNucleo>(); alvo.Luta = this;
        return alvo;
    }

    void Start()
    {
        var jogador = FindFirstObjectByType<PlayerController>();
        lucy = jogador.GetComponent<PlayerHealth>();
        jogador.SetGameMode(GameMode.TopDown);
        centro = sombra.position;
        corpo = sombra.GetComponent<SpriteRenderer>();
        luzDoNucleo.gameObject.SetActive(false);
        fendaFrames = Quadros(fenda,8,3,24);
        implosaoFrames = Quadros(implosao,8,3,21);
        rajadaFrames = Quadros(rajada,8,2,14);
        var g = new GameObject("Fenda do núcleo");
        g.transform.SetParent(transform,false);
        g.transform.position = centro;
        g.transform.localScale = Vector3.one*2.9f;
        portal = g.AddComponent<SpriteRenderer>(); portal.sprite = fendaFrames[0];
        alvoCore = Alvo("Vulnerabilidade do núcleo",g.transform,1.02f,4.2f);
        alvoSombra = Alvo("Defesa da Sombra",sombra,.80f,4.6f);
        sombra.position = Orbita();
        var barreira = new GameObject("Limite frontal da arena");
        barreira.transform.SetParent(transform,false);
        barreira.transform.localPosition = new Vector3(0,2,-4);
        barreira.AddComponent<BoxCollider>().size = new Vector3(20,5,.25f);
    }

    Vector3 Orbita() => centro + new Vector3(Mathf.Cos(angulo)*3.35f,
        .25f*Mathf.Sin(angulo*2), Mathf.Sin(angulo)*2.75f);

    void Mudar(Fase nova)
    {
        fase = nova; tempoFase = 0; acertos = 0; golpePreparado = false;
    }

    public void RegistrarAcerto(AlvoDoNucleo alvo)
    {
        if (!lucy || lucy.IsDead) return;
        if (!(fase == Fase.Orbita && alvo == alvoCore || fase == Fase.Solo && alvo == alvoSombra)) return;
        flash = .18f;
        acertos++;
        if (acertos < 3) return;
        if (fase == Fase.Orbita)
        {
            destino = sombra.position; destino.y = transform.position.y+1.28f;
            Mudar(Fase.Descida);
        }
        else if (ciclo == 3)
        {
            Mudar(Fase.Explosao);
            alvoCore.gameObject.SetActive(false); alvoSombra.gameObject.SetActive(false);
            StartCoroutine(Finalizar());
        }
        else Mudar(Fase.Retorno);
    }

    void Update()
    {
        if (!lucy || lucy.IsDead || fase >= Fase.Explosao || Time.deltaTime <= 0) return;
        float dt = Time.deltaTime;
        tempoFase += dt; flash -= dt;
        portal.sprite = fendaFrames[(int)(Time.time/.08f)%fendaFrames.Length];
        portal.color = fase == Fase.Orbita ? (flash>0 ? Color.white : new Color(.92f,.76f,1)) : new Color(.44f,.34f,.63f,.75f);
        corpo.color = fase == Fase.Solo && (flash>0 || golpePreparado) ? new Color(1,.53f,.94f) : Color.white;
        if (Camera.main) { corpo.transform.rotation = Camera.main.transform.rotation; portal.transform.rotation = corpo.transform.rotation; }
        switch (fase)
        {
            case Fase.Orbita:
                angulo += dt*(1.0f+.17f*ciclo); sombra.position = Orbita(); break;
            case Fase.Descida:
                sombra.position = Vector3.MoveTowards(sombra.position,destino,dt*4);
                if (sombra.position == destino) { Mudar(Fase.Solo); espera=.65f; }
                break;
            case Fase.Solo: Atacar(dt); break;
            case Fase.Retorno:
                sombra.position = Vector3.MoveTowards(sombra.position,Orbita(),dt*5);
                if (sombra.position == Orbita()) { ciclo++; Mudar(Fase.Orbita); }
                break;
        }
    }

    void Atacar(float dt)
    {
        var ponto = lucy.transform.position; ponto.y = sombra.position.y;
        corpo.flipX = ponto.x < sombra.position.x;
        if (golpePreparado)
        {
            aviso -= dt;
            if (aviso > 0) return;
            golpePreparado = false;
            StartCoroutine(Efeito(localAvisado, 2.8f));
            if (Vector3.Distance(ponto,localAvisado) <= 1.45f) lucy.TryTakeDamage(1);
            espera=1.05f;
            return;
        }
        espera -= dt;
        if (Vector3.Distance(ponto,sombra.position)>1.55f)
            sombra.position=Vector3.MoveTowards(sombra.position,ponto,dt*(1.6f+.3f*ciclo));
        else if (espera<=0)
        {
            golpePreparado=true; aviso=.65f; localAvisado=ponto;
            StartCoroutine(Efeito(localAvisado,.9f));
        }
    }

    IEnumerator Efeito(Vector3 pos,float escala)
    {
        var g=new GameObject("Rajada sombria");g.transform.SetParent(transform,false);
        g.transform.position=pos;g.transform.localScale=Vector3.one*escala;
        g.transform.rotation=corpo.transform.rotation;
        var r=g.AddComponent<SpriteRenderer>();r.sortingOrder=2;
        for(int i=0;i<rajadaFrames.Length;i++){r.sprite=rajadaFrames[i];yield return new WaitForSeconds(.045f);}
        Destroy(g);
    }

    IEnumerator Finalizar()
    {
        var inicio=sombra.position;
        for(int i=0;i<implosaoFrames.Length;i++)
        {
            sombra.position=Vector3.Lerp(inicio,centro,(i+1f)/implosaoFrames.Length);
            portal.color=Color.white;portal.sprite=implosaoFrames[i];yield return new WaitForSeconds(.07f);
        }
        corpo.enabled=false;portal.enabled=false;particulasFinais.SetActive(true);
        yield return Efeito(centro,5);
        fase=Fase.Vitoria;
        aoConcluir.Invoke();
        if (this && isActiveAndEnabled && !string.IsNullOrEmpty(cenaFinal) && Application.CanStreamedLevelBeLoaded(cenaFinal))
            SceneManager.LoadSceneAsync(cenaFinal);
    }

    void OnGUI()
    {
        if (!lucy || lucy.IsDead || Time.timeScale == 0f) return;
        if (legenda==null) legenda=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=16,wordWrap=true};
        string texto;
        switch(fase){
            case Fase.Orbita: texto="Acerte o núcleo";break;
            case Fase.Solo: texto=golpePreparado?"Desvie dos ataques!":"Acerte a Sombra";break;
            case Fase.Descida: texto="A Sombra está descendo";break;
            case Fase.Retorno: texto="A Sombra retorna ao núcleo";break;
            case Fase.Explosao: texto="O núcleo está ruindo";break;
            default: texto="A Sombra se dissipou";break;
        }
        if(fase==Fase.Orbita || fase==Fase.Solo) texto += "   "+acertos+"/3   ·   R para lançar";
        if(fase<Fase.Explosao) texto=""+texto;
        float w=Mathf.Min(Screen.width-16,438);
        GUI.Box(new Rect((Screen.width-w)*.5f,12,w,40),texto,legenda);
    }
    void OnDestroy(){foreach(var sprite in spritesTemporarios)if(sprite)Destroy(sprite);}
}
