using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TransicaoDeCenaFade : MonoBehaviour
{
    private Image imagem;

    public void Iniciar(string cena, string ponto, float fadeOut, float fadeIn, Color cor)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var img = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        img.transform.SetParent(transform, false);
        var rect = img.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        imagem = img.GetComponent<Image>();
        imagem.raycastTarget = false;
        imagem.color = new Color(cor.r, cor.g, cor.b, 0f);

        StartCoroutine(Rodar(cena, ponto, fadeOut, fadeIn, cor));
    }

    private IEnumerator Rodar(string cena, string ponto, float fadeOut, float fadeIn, Color cor)
    {
        yield return Fade(0f, 1f, fadeOut, cor);

        var op = SceneManager.LoadSceneAsync(cena, LoadSceneMode.Single);
        if (op == null)
        {
            Debug.LogError("Transição: a cena '" + cena + "' não está na lista de cenas do Build Profiles.");
            yield return Fade(1f, 0f, fadeIn, cor);
            Destroy(gameObject);
            yield break;
        }
        while (!op.isDone) yield return null;

        if (!string.IsNullOrEmpty(ponto))
        {
            var alvo = GameObject.Find(ponto);
            var player = FindFirstObjectByType<PlayerController>();
            if (alvo != null && player != null)
            {
                var rb = player.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.position = alvo.transform.position;
                    rb.linearVelocity = Vector3.zero;
                }
                player.transform.position = alvo.transform.position;
            }
        }

        yield return null;
        yield return Fade(1f, 0f, fadeIn, cor);
        Destroy(gameObject);
    }

    private IEnumerator Fade(float de, float para, float duracao, Color cor)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.SmoothStep(de, para, t / duracao);
            imagem.color = new Color(cor.r, cor.g, cor.b, a);
            yield return null;
        }
        imagem.color = new Color(cor.r, cor.g, cor.b, para);
    }
}
