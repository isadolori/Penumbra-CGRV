using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Penumbra.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class LiaDialoguePrototype : MonoBehaviour
    {
        [Header("Arraste o Player da cena para este campo")]
        public Transform player;
        [SerializeField] private BolinhasBrilhantes bolinhas;
        [SerializeField] private string cenaDepoisDaLia = "SceneEstrada-2";
        [Min(0.1f)] public float interactionDistance = 2f;
        [Header("Visual da Lia")]
        public SpriteRenderer visual;
        public bool faceCamera = true;
        [Header("Apresentação")]
        [Min(1f)] public float lettersPerSecond = 35f;
        public bool pauseWorldDuringDialogue = true;
        public string objective = "Encontre a peça da lanterna perto da passagem vigiada.";
        [SerializeField] private UnityEvent aoIniciarMissao = new UnityEvent();
        private bool lanternaConsertada;
        [SerializeField] private Sprite molduraDialogo;
        [SerializeField] private UnityEvent aoEntregarLanterna = new UnityEvent();
        private bool lanternaEntregue;
        [SerializeField] private PlayableDirector diretorCutscene;
        private bool emCutscene;
        
        private static readonly string[] Speakers = {
            "Lucy", "Lia", "Lucy", "Lia", "Lucy",
            "Lia", "Lucy", "Lia", "Lucy", "Lia",
            "Lucy", "Lia", "Lucy", "Lia", "Lucy"
        };

        private static readonly string[] Lines = {
            "Ei… tem alguém aí?",
            "Fala baixo. Os Sentinelas passaram por aqui agora.",
            "Eles não vão ver essa luz?",
            "Vão. Mas alguém também pode.",
            "Eu sou Lucy.",
            "Lia.",
            "Você está esperando alguém?",
            "Estava começando a achar que ninguém vinha.",
            "Eu voltei pro vilarejo. Chamei pela minha mãe, procurei nas casas… não tinha ninguém.",
            "Eu vi os Sentinelas levando pessoas por ali. Pode ser que alguém de lá ainda esteja vivo.",
            "Você consegue me mostrar?",
            "Consigo. Mas não quero voltar sozinha.",
            "Eu também não.",
            "Antes de ir, preciso achar minha lanterna quebrada. Perdi perto da passagem.",
            "Então a gente procura juntas."
        };

        private static readonly string[] SpeakersAposConserto =
        {
            "Lucy", "Lia", "Lia"
        };

        private static readonly string[] LinesAposConserto =
        {
            "Lia… olha a folha.",
            "Ela voltou a ficar dourada.",
            "Conheço um abrigo. A Mara recebe quem consegue escapar. Posso te levar até lá."
        };

        private string[] FalasAtuais => lanternaConsertada ? LinesAposConserto : Lines;
        private string[] NomesAtuais => lanternaConsertada ? SpeakersAposConserto : Speakers;

        private Canvas canvas;
        private GameObject panel;
        private Text speakerText, lineText, hintText, promptText, goalText;
        private Coroutine typing;
        private int lineIndex;
        private bool isOpen, isTyping, completed, paused;
        private float previousTimeScale;
        private readonly List<Behaviour> suspended = new List<Behaviour>();

        private void Start()
        {
            BuildInterface();
            ProcurarPlayer();
        }

        private void ProcurarPlayer()
        {
            if (player != null && player.gameObject.scene.IsValid()) return;
            var pc = FindFirstObjectByType<PlayerController>();
            player = pc != null ? pc.transform : null;
            if (player == null)
                Debug.LogWarning("Lia: nenhum Player encontrado na cena.", this);
        }

        private void Update()
        {
            if (canvas == null) return;
            if (canvas == null || emCutscene) return;
            var keyboard = Keyboard.current;
            if (isOpen)
            {
                if (keyboard == null) return;
                if (keyboard.escapeKey.wasPressedThisFrame) { CloseDialogue(false); return; }
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    if (isTyping) RevealLine();
                    else if (lineIndex + 1 < FalasAtuais.Length) { lineIndex++; ShowLine(); }
                    else CloseDialogue(true);
                }
                return;
            }
            if (player == null) ProcurarPlayer();
            bool nearby = false;
            if (player != null)
            {
                Vector3 difference = player.position - transform.position;
                difference.y = 0f;
                nearby = difference.sqrMagnitude <= interactionDistance * interactionDistance;
            }
          bool podeConversar = nearby && (!completed || lanternaConsertada);
            bool podeEntregar = nearby && lanternaConsertada && !lanternaEntregue;
            promptText.gameObject.SetActive(podeConversar || podeEntregar);
            if (podeEntregar)
            {
                promptText.text = "E - falar com Lia sobre a lanterna\n\nX - para dar a lanterna para Lia";
            }
            else if (lanternaConsertada)
            {
                promptText.text = "E - falar com Lia sobre a lanterna";
            }
            else
            {
                promptText.text = "E - conversar com Lia";
            }
            if (keyboard != null)
            {
                if (podeConversar && keyboard.eKey.wasPressedThisFrame)
                {
                    OpenDialogue();
                }
                else if (podeEntregar && keyboard.xKey.wasPressedThisFrame)
                {
                    lanternaEntregue = true;
                    aoEntregarLanterna.Invoke();
                    IniciarCutscene();
                }
            }
        }

        private void LateUpdate()
        {
            if (!faceCamera || visual == null) return;
            Camera activeCamera = Camera.main;
            if (activeCamera == null)
            {
                foreach (var camera in Camera.allCameras)
                    if (camera.isActiveAndEnabled) { activeCamera = camera; break; }
            }
            if (activeCamera != null) visual.transform.rotation = activeCamera.transform.rotation;
        }

        private void OpenDialogue()
        {
            if (isOpen) return;
            isOpen = true;
            lineIndex = 0;
            promptText.gameObject.SetActive(false);
            panel.SetActive(true);
            suspended.Clear();
            if (player != null)
            {
                var animadorLucy = player.GetComponentInChildren<Animator>();
                if (animadorLucy != null)
                    animadorLucy.SetBool("IsRunning", false);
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
            speakerText.text = NomesAtuais[lineIndex];
            speakerText.color = NomesAtuais[lineIndex] == "Lucy"
                ? new Color(0.76f, 0.84f, 1f) : new Color(1f, 0.82f, 0.49f);
            hintText.text = "E / Enter - revelar fala  |  Esc - fechar";
            typing = StartCoroutine(TypeLine(FalasAtuais[lineIndex]));
        }

        private IEnumerator TypeLine(string text)
        {
            isTyping = true;
            lineText.text = "";
            float visible = 0f;
            while (visible < text.Length)
            {
                visible += Time.unscaledDeltaTime * Mathf.Max(1f, lettersPerSecond);
                lineText.text = text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(visible)));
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
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            isOpen = false;
            if (panel != null) panel.SetActive(false);
            RestoreWorld();
            if (reachedEnd && !completed)
            {
                completed = true;
                if (goalText != null)
                {
                    goalText.text = "Objetivo: " + objective;
                    goalText.gameObject.SetActive(true);

                }
                aoIniciarMissao.Invoke();          
            }
        }
            
        public void LiberarDialogoAposConserto()
        {
            lanternaConsertada = true;
            if (goalText != null)
                goalText.gameObject.SetActive(false);
        }

        private void IniciarCutscene(){
            if (diretorCutscene == null) return;
            emCutscene = true;
            promptText.gameObject.SetActive(false);
            // Trava o movimento do jogador
            suspended.Clear();
            if (player != null)
            {
                var animadorLucy = player.GetComponentInChildren<Animator>();
                if (animadorLucy != null)
                    animadorLucy.SetBool("IsRunning", false);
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
            diretorCutscene.stopped -= AoTerminarCutscene;
            diretorCutscene.stopped += AoTerminarCutscene;
            diretorCutscene.extrapolationMode = DirectorWrapMode.None;
            diretorCutscene.time = 0;
            diretorCutscene.Play();
        }

        private void AoTerminarCutscene(PlayableDirector director)
        {
            diretorCutscene.stopped -= AoTerminarCutscene;
            if (diretorCutscene != null && diretorCutscene.transform.parent != null)
            diretorCutscene.transform.parent.gameObject.SetActive(false);            
            StartCoroutine(MostrarAvisoDaLia());
        }

        private IEnumerator MostrarAvisoDaLia()
        {
            if (bolinhas != null)
                bolinhas.SeguindoLia();
            if (goalText != null)
            {
                goalText.text = "Lia está te seguindo.";
                goalText.gameObject.SetActive(true);
            }
            yield return new WaitForSecondsRealtime(6f);
            if (goalText != null)
                goalText.gameObject.SetActive(false);
            emCutscene = false;
            RestoreWorld();                        
            if (!string.IsNullOrWhiteSpace(cenaDepoisDaLia))
                SceneManager.LoadScene(cenaDepoisDaLia);
        }

        private void RestoreWorld()
        {
            foreach (var behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
            suspended.Clear();
            if (paused) { Time.timeScale = previousTimeScale; paused = false; }
        }

        private void OnDisable()
        {
            if (diretorCutscene != null) diretorCutscene.stopped -= AoTerminarCutscene;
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
            var root = new GameObject("UI_Dialogo_Lia", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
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
            RectTransform rect = panel.GetComponent<RectTransform>();
            SetRect(rect, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.32f));
            var image = panel.GetComponent<Image>();
            image.color = new Color(0.055f, 0.047f, 0.075f, 0.96f);
            if (molduraDialogo != null)
            {
                image.sprite = molduraDialogo;
                image.color = Color.white;
            }
            image.raycastTarget = false;
            speakerText = MakeText("Nome", panel.transform, 30, TextAnchor.MiddleCenter,
            new Vector2(0.075f, 0.75f), new Vector2(0.26f, 0.89f));
            lineText = MakeText("Fala", panel.transform, 30, TextAnchor.UpperLeft,
            new Vector2(0.075f, 0.32f), new Vector2(0.925f, 0.63f));
            hintText = MakeText("Instrucoes", panel.transform, 22, TextAnchor.MiddleRight,
            new Vector2(0.075f, 0.16f), new Vector2(0.925f, 0.31f));
            hintText.color = new Color(0.75f, 0.72f, 0.82f);
            promptText = MakeText("Interagir", root.transform, 28, TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.31f), new Vector2(0.85f, 0.37f));
            goalText = MakeText("Objetivo", root.transform, 26, TextAnchor.UpperLeft,
                new Vector2(0.035f, 0.85f), new Vector2(0.8f, 0.95f));
            goalText.text = "";
            panel.SetActive(false);
            promptText.gameObject.SetActive(false);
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
            Gizmos.color = new Color(1f, 0.82f, 0.49f);
            Gizmos.DrawWireSphere(transform.position, interactionDistance);
        }
    }
}