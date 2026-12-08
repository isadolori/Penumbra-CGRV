using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Penumbra.Dialogue
{
    [System.Serializable]
    public struct Fala
    {
        public string personagem;
        [TextArea(2, 4)] public string texto;
        public bool italico;
        public bool negrito;
    }

    [DisallowMultipleComponent]
    public sealed class Interacao : MonoBehaviour
    {
        [Header("Player")]
        public Transform player;
        [Header("Ponto de interação")]
        public Transform pontoInteracao;
        [Min(0.1f)] public float interactionDistance = 2.5f;

        [Header("Texto do aviso")]
        public string textoInteragir = "Aperte E para interagir";

        [Header("Falas")]
        public string personagemPadrao = "Lucy";
        public Fala[] falas = { new Fala { personagem = "Lucy", texto = "Não tem ninguém aqui." } };

        [Header("Falas a partir da 2ª vez (opcional)")]
        public Fala[] falasRepetidas = new Fala[0];

        [Header("Regras")]
        public bool apenasUmaVez = false;

        [Header("Cores dos nomes")]
        public Color corLucy = new Color(0.76f, 0.84f, 1f);
        public Color corOutros = new Color(1f, 0.82f, 0.49f);

        [Header("Apresentação")]
        [SerializeField] private Sprite molduraDialogo;
        [Min(1f)] public float lettersPerSecond = 35f;
        public bool pauseWorldDuringDialogue = true;

        [Header("Eventos")]
        public UnityEvent aoInteragir = new UnityEvent();
        public UnityEvent aoTerminarDialogo = new UnityEvent();

        private static readonly List<Interacao> todos = new List<Interacao>();
        private static Interacao aberto;

        private Canvas canvas;
        private GameObject panel;
        private Image painelImagem;
        private Text speakerText, lineText, hintText, promptText;
        private Coroutine typing;
        private int lineIndex;
        private int vezesInteragido;
        private bool isOpen, isTyping, paused;
        private float previousTimeScale;
        private Collider[] colliders;
        private Fala[] atuais;
        private readonly List<Behaviour> suspended = new List<Behaviour>();

        public void MudarFalas(string texto)
        {
            falas = new[] { new Fala { personagem = personagemPadrao, texto = texto } };
            falasRepetidas = new Fala[0];
        }

        public void MudarTextoInteragir(string texto)
        {
            textoInteragir = texto;
            if (promptText != null) promptText.text = texto;
        }

        public void Reativar()
        {
            vezesInteragido = 0;
        }

        private void Start()
        {
            if (player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) player = pc.transform;
            }
            colliders = GetComponentsInChildren<Collider>();
            BuildInterface();
        }

        private void Update()
        {
            if (canvas == null) return;
            var keyboard = Keyboard.current;

            if (isOpen)
            {
                if (keyboard == null) return;
                if (keyboard.escapeKey.wasPressedThisFrame) { CloseDialogue(true); return; }
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    if (isTyping) RevealLine();
                    else if (lineIndex + 1 < atuais.Length) { lineIndex++; ShowLine(); }
                    else CloseDialogue(true);
                }
                return;
            }

            bool podeInteragir = aberto == null
                && Time.timeScale > 0f
                && !(apenasUmaVez && vezesInteragido > 0)
                && EhOMaisProximo();

            promptText.gameObject.SetActive(podeInteragir);
            if (podeInteragir) promptText.text = textoInteragir;

            if (podeInteragir && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                OpenDialogue();
        }

        private bool EhOMaisProximo()
        {
            float minha = DistanciaAoPlayer();
            if (minha > interactionDistance) return false;

            foreach (var outro in todos)
            {
                if (outro == this || outro == null || !outro.isActiveAndEnabled) continue;
                if (outro.apenasUmaVez && outro.vezesInteragido > 0) continue;
                float d = outro.DistanciaAoPlayer();
                if (d <= outro.interactionDistance && d < minha) return false;
            }
            return true;
        }

        private float DistanciaAoPlayer()
        {
            if (player == null) return float.MaxValue;

            Vector3 alvo = transform.position;
            if (pontoInteracao != null)
            {
                alvo = pontoInteracao.position;
            }
            else if (colliders != null && colliders.Length > 0)
            {
                float melhor = float.MaxValue;
                foreach (var c in colliders)
                {
                    if (c == null || !c.enabled) continue;
                    Vector3 p = c.bounds.ClosestPoint(player.position);
                    float d = (p - player.position).sqrMagnitude;
                    if (d < melhor) { melhor = d; alvo = p; }
                }
            }

            Vector3 difference = player.position - alvo;
            difference.y = 0f;
            return difference.magnitude;
        }

        private void OpenDialogue()
        {
            if (isOpen) return;

            atuais = (vezesInteragido > 0 && falasRepetidas != null && falasRepetidas.Length > 0)
                ? falasRepetidas : falas;

            vezesInteragido++;
            aoInteragir.Invoke();

            if (atuais == null || atuais.Length == 0)
            {
                aoTerminarDialogo.Invoke();
                return;
            }

            isOpen = true;
            aberto = this;
            lineIndex = 0;
            AplicarMoldura();
            promptText.gameObject.SetActive(false);
            panel.SetActive(true);
            suspended.Clear();
            if (player != null)
            {
                var animador = player.GetComponentInChildren<Animator>();
                if (animador != null)
                    animador.SetBool("IsRunning", false);

                var rb = player.GetComponent<Rigidbody>();
                if (rb != null)
                    rb.linearVelocity = Vector3.zero;

                foreach (var behaviour in player.GetComponentsInChildren<MonoBehaviour>())
                {
                    if (behaviour == null || !behaviour.enabled) continue;
                    string typeName = behaviour.GetType().Name;
                    if (typeName != "PlayerController" && typeName != "PlayerControllerTeste") continue;
                    suspended.Add(behaviour);
                    behaviour.enabled = false;
                }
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
            string nome = string.IsNullOrEmpty(atuais[lineIndex].personagem)
                ? personagemPadrao : atuais[lineIndex].personagem;
            speakerText.text = nome;
            speakerText.gameObject.SetActive(!string.IsNullOrEmpty(nome));
            speakerText.color = nome == "Lucy" ? corLucy : corOutros;
            hintText.text = "E / Enter - revelar fala  |  Esc - fechar";
            typing = StartCoroutine(TypeLine(Formatar(atuais[lineIndex])));
        }

        private static string Formatar(Fala f)
        {
            string t = f.texto ?? "";
            if (f.italico) t = "<i>" + t + "</i>";
            if (f.negrito) t = "<b>" + t + "</b>";
            return t;
        }

        private IEnumerator TypeLine(string text)
        {
            isTyping = true;
            lineText.text = "";
            int total = ContarVisiveis(text);
            float visible = 0f;
            while (visible < total)
            {
                visible += Time.unscaledDeltaTime * Mathf.Max(1f, lettersPerSecond);
                lineText.text = CortarRich(text, Mathf.Min(total, Mathf.FloorToInt(visible)));
                yield return null;
            }
            lineText.text = text;
            isTyping = false;
            typing = null;
            UpdateHint();
        }

        private void RevealLine()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            lineText.text = Formatar(atuais[lineIndex]);
            UpdateHint();
        }

        private static bool LerTag(string s, int i, out int fim, out string nome, out bool fecha)
        {
            fim = -1; nome = null; fecha = false;
            if (s[i] != '<') return false;
            int j = s.IndexOf('>', i + 1);
            if (j < 0) return false;
            string conteudo = s.Substring(i + 1, j - i - 1);
            fecha = conteudo.StartsWith("/");
            string corpo = fecha ? conteudo.Substring(1) : conteudo;
            int eq = corpo.IndexOf('=');
            nome = (eq >= 0 ? corpo.Substring(0, eq) : corpo).Trim().ToLowerInvariant();
            if (nome != "i" && nome != "b" && nome != "color" && nome != "size") return false;
            fim = j;
            return true;
        }

        private static int ContarVisiveis(string s)
        {
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (LerTag(s, i, out int fim, out _, out _)) { i = fim; continue; }
                n++;
            }
            return n;
        }

        private static string CortarRich(string s, int visiveis)
        {
            var sb = new System.Text.StringBuilder();
            var abertas = new List<string>();
            int n = 0;
            for (int i = 0; i < s.Length && n < visiveis; i++)
            {
                if (LerTag(s, i, out int fim, out string nome, out bool fecha))
                {
                    sb.Append(s, i, fim - i + 1);
                    if (fecha)
                    {
                        int k = abertas.LastIndexOf(nome);
                        if (k >= 0) abertas.RemoveAt(k);
                    }
                    else abertas.Add(nome);
                    i = fim;
                    continue;
                }
                sb.Append(s[i]);
                n++;
            }
            for (int k = abertas.Count - 1; k >= 0; k--)
                sb.Append("</").Append(abertas[k]).Append('>');
            return sb.ToString();
        }

        private void UpdateHint()
        {
            hintText.text = lineIndex == atuais.Length - 1
                ? "E / Enter - concluir  |  Esc - fechar"
                : "E / Enter - próxima fala  |  Esc - fechar";
        }

        private void CloseDialogue(bool disparaEvento)
        {
            bool estavaAberto = isOpen;
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            isOpen = false;
            if (aberto == this) aberto = null;
            if (panel != null) panel.SetActive(false);
            RestoreWorld();
            if (estavaAberto && disparaEvento) aoTerminarDialogo.Invoke();
        }

        private void RestoreWorld()
        {
            foreach (var behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
            suspended.Clear();
            if (paused) { Time.timeScale = previousTimeScale; paused = false; }
        }

        private void OnEnable()
        {
            if (!todos.Contains(this)) todos.Add(this);
            if (canvas != null) canvas.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            todos.Remove(this);
            CloseDialogue(false);
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            todos.Remove(this);
            if (aberto == this) aberto = null;
            RestoreWorld();
            if (canvas != null) Destroy(canvas.gameObject);
        }

        private void BuildInterface()
        {
            var root = new GameObject("UI_Interacao", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            panel = new GameObject("CaixaDialogo", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.32f));
            painelImagem = panel.GetComponent<Image>();
            painelImagem.raycastTarget = false;
            AplicarMoldura();

            speakerText = MakeText("Nome", panel.transform, 30, TextAnchor.MiddleCenter,
                new Vector2(0.075f, 0.75f), new Vector2(0.26f, 0.89f));
            lineText = MakeText("Fala", panel.transform, 30, TextAnchor.UpperLeft,
                new Vector2(0.075f, 0.32f), new Vector2(0.925f, 0.63f));
            lineText.supportRichText = true;
            hintText = MakeText("Instrucoes", panel.transform, 22, TextAnchor.MiddleRight,
                new Vector2(0.075f, 0.16f), new Vector2(0.925f, 0.31f));
            hintText.color = new Color(0.75f, 0.72f, 0.82f);
            promptText = MakeText("Interagir", root.transform, 28, TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.31f), new Vector2(0.85f, 0.37f));
            promptText.text = textoInteragir;

            panel.SetActive(false);
            promptText.gameObject.SetActive(false);
        }

        private void AplicarMoldura()
        {
            if (painelImagem == null) return;
            Sprite s = molduraDialogo;
            if (s != null)
            {
                painelImagem.sprite = s;
                painelImagem.type = s.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                painelImagem.color = Color.white;
            }
            else
            {
                painelImagem.sprite = null;
                painelImagem.type = Image.Type.Simple;
                painelImagem.color = new Color(0.055f, 0.047f, 0.075f, 0.96f);
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying) AplicarMoldura();
        }

        private static Text MakeText(string name, Transform parent, int size, TextAnchor alignment,
            Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            obj.transform.SetParent(parent, false);
            SetRect(obj.GetComponent<RectTransform>(), min, max);
            var text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = new Color(0.97f, 0.95f, 0.99f);
            text.alignment = alignment;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            obj.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.75f);
            return text;
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.76f, 0.84f, 1f);
            Vector3 centro = pontoInteracao != null ? pontoInteracao.position : transform.position;
            Gizmos.DrawWireSphere(centro, interactionDistance);
        }
    }
}