using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Penumbra.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class MaraDialogue : MonoBehaviour
    {
        public Transform player;
        public float interactionDistance = 2f;
        public SpriteRenderer visual;
        public bool faceCamera;
        public bool interacaoPorProximidade = true;
        public bool liberadoAoIniciar = true;
        public float lettersPerSecond = 35f;
        public bool pauseWorldDuringDialogue = true;
        public string textoInteracao = "E - conversar com Mara";
        [SerializeField] private int etapaInicial;
        [SerializeField] private Sprite molduraDialogo;
        [SerializeField] private Sprite[] quadrosDescansando;
        [SerializeField, Min(0.05f)] private float tempoPorQuadroDescanso = 0.45f;
        [SerializeField] private UnityEvent aoConcluir = new UnityEvent();
        [SerializeField] private UnityEvent aoConcluirArquivo = new UnityEvent();
        private const int EtapaArquivo = 6;
        [SerializeField] private Transform pontoDescanso;
        private const int EtapaAbrigo = 2;

        private static readonly string[][] Speakers =
        {
            new[] { "Mara", "Lucy", "Mara", "Lia", "Mara" },
            new[] { "Lucy", "Mara", "Mara" },
            new[] { "Lucy", "Mara", "Lucy", "Mara", "Lia", "Lucy", "Mara" },
            new[] { "Mara", "Lucy", "Mara" },
            new[] { "Íris", "Mara", "Nora", "Lia" },
            new[] { "Mara", "Lucy", "Mara", "Lucy", "Mara" },
            new[] { "Lucy", "Nora", "Lucy", "Nora", "Lucy" },
            new[] { "Mara", "Lucy", "Mara", "Lucy" },
        };

        private static readonly string[][] Lines =
        {
            new[]
            {
                "Parem aí. Tem Sentinelas passando pela entrada.",
                "A Lia disse que você ajuda quem consegue escapar.",
                "Ajudo. Mas a porta travou quando a engrenagem caiu entre os escombros.",
                "A gente procura. Você fica de olho no caminho?",
                "Fico. Voltem assim que encontrarem a peça.",
            },
            new[]
            {
                "É esta a engrenagem?",
                "É. Me ajudem a encaixar... pronto, podemos entrar.",
                "Depressa. Tem gente precisando de um lugar seguro.",
            },
            new[]
            {
                "Oi… você é a Mara? A Lia me contou do abrigo.",
                "Sou eu. Entrem. Aqui dentro dá pra respirar um pouco.",
                "Você pode ajudar a gente a encontrar quem os Sentinelas levaram?",
                "Posso. Mas dessa vez vou precisar de ajuda também.",
                "Toma, Mara. Enchi seu copo.",
                "Pode descansar. Eu fico de olho na entrada.",
                "Só por um instante... obrigada.",
            },
            new[]
            {
                "Ouvi falar de uma mensageira presa no posto de vigilância. O nome dela é Íris.",
                "Ela sabe por onde levaram as pessoas?",
                "Conhece as rotas dos Sentinelas. Se ainda estiver lá, talvez possa ajudar vocês.",
            },
            new[]
            {
                "Vou levar as pessoas pelo caminho menos vigiado quando os portões abrirem.",
                "Eu fico deste lado para receber quem sair.",
                "Lucy, lembre dos desenhos da torre.",
                "Eu vou com ela.",
            },
            new[]
            {
                "Lucy! Por aqui!",
                "Os portões abriram?",
                "Abriram. A Íris está guiando as pessoas para fora.",
                "A Lia ficou no corredor.",
                "Vem cá. Você não precisa passar por isso sozinha.",
            },
            new[]
            {
                "Nora? A Mara disse que você podia ajudar a gente.",
                "Vem ver. Eu encontrei o registro da revolta. Naquela noite, abriram uma passagem pra tirar você e outras pessoas do caminho dos Sentinelas.",
                "Eu lembro da passagem. Eu nunca soube quem tinha aberto.",
                "O livro também guarda os planos da torre. Olha, essa marca aqui é o núcleo. É dali que a luz pode voltar.",
                "Me dá os planos, Nora. Eu vou até lá.",
            },
            new[]
            {
                "Lucy! Vocês conseguiram sair do posto?",
                "Sim. A Íris marcou o caminho com pedrinhas. Foi assim que a gente voltou.",
                "Ainda bem. Procura a Nora no arquivo antigo. Se alguém sabe onde estão os desenhos da torre, é ela.",
                "Tá. A gente vai direto pra lá.",
            },
        };

        private int etapa;
        private int lineIndex;
        private bool liberada;
        private bool isOpen;
        private bool isTyping;
        private bool completed;
        private bool esperandoLucySair;
        private bool animandoDescanso;
        private float inicioDescanso;
        private bool paused;
        private float previousTimeScale;
        private Canvas canvas;
        private GameObject panel;
        private Text speakerText;
        private Text lineText;
        private Text hintText;
        private Text promptText;
        private Text avisoSeguindo;
        private Coroutine typing;
        private readonly List<Behaviour> suspended = new List<Behaviour>();

        private string[] FalasAtuais => Lines[etapa];
        private string[] NomesAtuais => Speakers[etapa];

        public void Entrada() => LiberarEtapa(0);
        public void PortaAberta() => LiberarEtapa(1);
        public void Abrigo() => LiberarEtapa(EtapaAbrigo);
        public void DepoisDoDescanso() => LiberarEtapa(3);
        public void PortoesDaTorre() => LiberarEtapa(4);
        public void SaidaDaTorre() => LiberarEtapa(5);

        public void LiberarEtapa(int numero)
        {
            if (numero < 0 || numero >= Lines.Length) return;
            etapa = numero;
            completed = false;
            liberada = true;
        }

        public void BloquearConversa()
        {
            liberada = false;
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (player == null)
            {
                PlayerController lucy = FindFirstObjectByType<PlayerController>();
                if (lucy != null) player = lucy.transform;
            }
            etapa = Mathf.Clamp(etapaInicial, 0, Lines.Length - 1);
            liberada = liberadoAoIniciar;
            BuildInterface();
        }

        private void Update()
        {
            if (canvas == null) return;
            var keyboard = Keyboard.current;
            if (isOpen)
            {
                if (keyboard == null) return;
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    CloseDialogue(false);
                    return;
                }
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    if (isTyping) RevealLine();
                    else if (lineIndex + 1 < FalasAtuais.Length)
                    {
                        lineIndex++;
                        ShowLine();
                    }
                    else CloseDialogue(true);
                }
                return;
            }
            bool nearby = false;
            if (player != null)
            {
                Vector3 difference = player.position - transform.position;
                difference.y = 0f;
                nearby = difference.sqrMagnitude <= interactionDistance * interactionDistance;
                if (esperandoLucySair && !nearby)
                {
                    esperandoLucySair = false;
                    BolinhasBrilhantes.Desbloquear(BolinhasBrilhantes.Companheira.Mara);
                    StartCoroutine(MostrarAvisoDaMara());
                }
            }
            bool podeConversar = interacaoPorProximidade && liberada && !completed && nearby;
            promptText.gameObject.SetActive(podeConversar);
            promptText.text = textoInteracao;
            if (podeConversar && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                ConversarAgora();
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            if (animandoDescanso)
            {
                int quadro = Mathf.FloorToInt((Time.time - inicioDescanso) / tempoPorQuadroDescanso);
                Sprite sprite = quadrosDescansando[quadro % quadrosDescansando.Length];
                if (sprite != null) visual.sprite = sprite;
            }
            if (!faceCamera || visual == null) return;
            Camera activeCamera = Camera.main;
            if (activeCamera != null) visual.transform.rotation = activeCamera.transform.rotation;
        }

        public void ConversarAgora()
        {
            if (isOpen || !liberada || completed || panel == null) return;
            isOpen = true;
            lineIndex = 0;
            promptText.gameObject.SetActive(false);
            panel.SetActive(true);
            suspended.Clear();
            if (player != null)
            {
                Animator animadorLucy = player.GetComponentInChildren<Animator>();
                if (animadorLucy != null) animadorLucy.SetBool("IsRunning", false);
                foreach (MonoBehaviour behaviour in player.GetComponentsInChildren<MonoBehaviour>())
                {
                    if (behaviour == null || !behaviour.enabled) continue;
                    string typeName = behaviour.GetType().Name;
                    if (typeName != "PlayerController" && typeName != "PlayerControllerTeste") continue;
                    suspended.Add(behaviour);
                    behaviour.enabled = false;
                }
                Rigidbody corpo = player.GetComponent<Rigidbody>();
                if (corpo != null)
                    corpo.linearVelocity = new Vector3(0f, corpo.linearVelocity.y, 0f);
            }
            if (pauseWorldDuringDialogue)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                paused = true;
            }
            ShowLine();
        }

        private void ShowLine()
        {
            if (typing != null) StopCoroutine(typing);
            speakerText.text = NomesAtuais[lineIndex];
            speakerText.color = speakerText.text == "Lucy"
                ? new Color(.76f, .84f, 1f) : new Color(1f, .82f, .49f);
            hintText.text = "E / Enter - revelar fala  |  Esc - fechar";
            typing = StartCoroutine(TypeLine(FalasAtuais[lineIndex]));
        }

        private IEnumerator TypeLine(string phrase)
        {
            isTyping = true;
            lineText.text = "";
            float visible = 0f;
            while (visible < phrase.Length)
            {
                visible += Time.unscaledDeltaTime * Mathf.Max(1f, lettersPerSecond);
                lineText.text = phrase.Substring(0, Mathf.Min(phrase.Length, Mathf.FloorToInt(visible)));
                yield return null;
            }
            lineText.text = phrase;
            isTyping = false;
            typing = null;
            UpdateHint();
        }

        private void RevealLine()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            lineText.text = FalasAtuais[lineIndex];
            UpdateHint();
        }

        private void UpdateHint()
        {
            hintText.text = lineIndex == FalasAtuais.Length - 1
                ? "E / Enter - concluir  |  Esc - fechar"
                : "E / Enter - próxima fala  |  Esc - fechar";
        }

        private void CloseDialogue(bool reachedEnd)
        {
            if (!isOpen) return;
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            isOpen = false;
            if (panel != null) panel.SetActive(false);
            RestoreWorld();
            if (reachedEnd)
            {
                completed = true;

                if (etapa == EtapaAbrigo)
                    Descansar();

                if (etapa == EtapaArquivo)
                    aoConcluirArquivo.Invoke();
                else
                    aoConcluir.Invoke();
            }
        }

        private void Descansar()
        {
            esperandoLucySair = true;
            if (visual == null || quadrosDescansando == null ||
                quadrosDescansando.Length == 0 || quadrosDescansando[0] == null) return;
            Animator animador = GetComponentInChildren<Animator>();
            if (animador != null) animador.enabled = false;
            if (pontoDescanso != null)
                visual.transform.position = pontoDescanso.position;
            visual.sprite = quadrosDescansando[0];
            animandoDescanso = true;
            inicioDescanso = Time.time;
        }

        private IEnumerator MostrarAvisoDaMara()
        {
            if (avisoSeguindo == null) yield break;
            avisoSeguindo.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(6f);
            avisoSeguindo.gameObject.SetActive(false);
        }

        private void RestoreWorld()
        {
            foreach (Behaviour behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
            suspended.Clear();
            if (paused)
            {
                Time.timeScale = previousTimeScale;
                paused = false;
            }
        }

        private void OnDisable()
        {
            CloseDialogue(false);
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (canvas != null) canvas.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            RestoreWorld();
            if (canvas != null) Destroy(canvas.gameObject);
        }

        private void BuildInterface()
        {
            GameObject root = new GameObject("UI_Dialogo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            panel = new GameObject("CaixaDialogo", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            SetRect(panel.GetComponent<RectTransform>(), new Vector2(.06f, .04f), new Vector2(.94f, .32f));
            Image image = panel.GetComponent<Image>();
            image.color = new Color(.19f, .12f, .09f, .96f);
            if (molduraDialogo != null)
            {
                image.sprite = molduraDialogo;
                image.color = Color.white;
            }
            image.raycastTarget = false;
            speakerText = MakeText("Nome", panel.transform, 30, TextAnchor.MiddleCenter,
                new Vector2(.075f, .75f), new Vector2(.26f, .89f));
            lineText = MakeText("Fala", panel.transform, 30, TextAnchor.UpperLeft,
                new Vector2(.075f, .32f), new Vector2(.925f, .63f));
            hintText = MakeText("Instrucoes", panel.transform, 22, TextAnchor.MiddleRight,
                new Vector2(.075f, .16f), new Vector2(.925f, .31f));
            hintText.color = new Color(.82f, .77f, .74f);
            promptText = MakeText("Interagir", root.transform, 28, TextAnchor.MiddleCenter,
                new Vector2(.15f, .31f), new Vector2(.85f, .37f));
            avisoSeguindo = MakeText("AvisoMara", root.transform, 26, TextAnchor.UpperLeft,
                new Vector2(.035f, .85f), new Vector2(.8f, .95f));
            avisoSeguindo.text = "Mara está te seguindo.";
            avisoSeguindo.gameObject.SetActive(false);
            panel.SetActive(false);
            promptText.gameObject.SetActive(false);
        }

        private static Text MakeText(string name, Transform parent, int size, TextAnchor alignment,
            Vector2 min, Vector2 max)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            obj.transform.SetParent(parent, false);
            SetRect(obj.GetComponent<RectTransform>(), min, max);
            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = new Color(.97f, .95f, .93f);
            text.alignment = alignment;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            obj.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .75f);
            return text;
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, .82f, .49f);
            Gizmos.DrawWireSphere(transform.position, interactionDistance);
        }
    }
}