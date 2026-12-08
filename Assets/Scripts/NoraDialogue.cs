using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Penumbra.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class NoraDialogue : MonoBehaviour
    {
        public Transform player;
        public float interactionDistance = 2f;
        public SpriteRenderer visual;
        public bool faceCamera;
        public bool interacaoPorProximidade = true;
        public bool liberadoAoIniciar = true;
        public float lettersPerSecond = 35f;
        public bool pauseWorldDuringDialogue = true;
        public string textoInteracao = "E - conversar com Nora";
        [SerializeField] private int etapaInicial;
        [SerializeField] private Sprite molduraDialogo;
        [SerializeField] private UnityEvent aoConcluir = new UnityEvent();

        private static readonly string[][] Speakers =
        {
            new[] { "Nora", "Lucy", "Nora", "Lia", "Nora" },
            new[] { "Nora", "Lucy", "Nora", "Lucy", "Lia", "Nora" },
            new[] { "Nora", "Lucy", "Nora" },
            new[] { "Nora", "Íris", "Mara", "Lucy" },
            new[] { "Lucy", "Nora", "Lucy", "Nora", "Lucy" },
        };

        private static readonly string[][] Lines =
        {
            new[]
            {
                "Cuidado com as páginas. São os nomes e as histórias de quem foi levado.",
                "Você reuniu tudo isso?",
                "O que consegui salvar. Algumas folhas se espalharam pelas salas.",
                "Vamos ajudar a encontrá-las.",
                "Quando estiverem juntas, vocês vão entender o que aconteceu na noite da revolta.",
            },
            new[]
            {
                "Estas são as páginas que faltavam.",
                "Aqui diz que abriram uma passagem para eu fugir...",
                "Para tirar você e outras pessoas do caminho dos Sentinelas.",
                "Enquanto elas ficaram para trás.",
                "Lucy, estou aqui com você.",
                "O livro também guarda os desenhos antigos da torre. Talvez mostrem como acender sua luz de novo.",
            },
            new[]
            {
                "A luz da torre depende dos controles internos e do núcleo.",
                "Você consegue me mostrar por onde começar?",
                "Consigo. Guardem estes desenhos; lá dentro, talvez não haja tempo de procurar de novo.",
            },
            new[]
            {
                "Conseguimos trazer de volta os nomes que tentaram apagar.",
                "E as pessoas estão voltando para a praça.",
                "Ainda tem muito o que reconstruir.",
                "A gente faz isso juntas.",
            },
            new[]
            {
                "Nora? A Mara disse que você podia ajudar a gente.",
                "Vem ver. Eu encontrei o registro da revolta. Naquela noite, abriram uma passagem pra tirar você e outras pessoas do caminho dos Sentinelas.",
                "Eu lembro da passagem. Eu nunca soube quem tinha aberto.",
                "O livro também guarda os planos da torre. Olha, essa marca aqui é o núcleo. É dali que a luz pode voltar.",
                "Me dá os planos, Nora. Eu vou até lá.",
            },
        };

        private int etapa;
        private int lineIndex;
        private bool liberada;
        private bool isOpen;
        private bool isTyping;
        private bool completed;
        private bool paused;
        private float previousTimeScale;
        private Canvas canvas;
        private GameObject panel;
        private Text speakerText;
        private Text lineText;
        private Text hintText;
        private Text promptText;
        private Coroutine typing;
        private readonly List<Behaviour> suspended = new List<Behaviour>();

        private string[] FalasAtuais => Lines[etapa];
        private string[] NomesAtuais => Speakers[etapa];

        public void Arquivo() => LiberarEtapa(0);
        public void Paginas() => LiberarEtapa(1);
        public void PlantaDaTorre() => LiberarEtapa(2);
        public void Vilarejo() => LiberarEtapa(3);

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
            }
            bool podeConversar = interacaoPorProximidade && liberada && !completed && nearby;
            promptText.gameObject.SetActive(podeConversar);
            promptText.text = textoInteracao;
            if (podeConversar && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                ConversarAgora();
        }

        private void LateUpdate()
        {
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

                if (etapa == 4)
                    BolinhasBrilhantes.Desbloquear(BolinhasBrilhantes.Companheira.Nora);

                aoConcluir.Invoke();
            }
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