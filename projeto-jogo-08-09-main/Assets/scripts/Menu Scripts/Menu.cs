using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [Header("Nomes das Cenas")]
    public string nomeCenaJogo = "Fase1";
    public string nomeCenaOpcoes = "Opcoes";

    [Header("Fade-Out ao Trocar de Cena")]
    [Tooltip("Opcional: CanvasGroup de fade na cena. Se deixar vazio, o código cria um fade preto automático.")]
    public CanvasGroup canvasGroupFade;
    [Tooltip("Duração do fade-out em segundos antes de abrir a outra cena")]
    public float duracaoFadeOut = 0.8f;

    [Header("Botão Sair (2 Cliques em até 1s)")]
    [Tooltip("Tempo máximo entre o 1º e o 2º clique para confirmar a saída")]
    public float janelaDuploCliqueSair = 1.0f;

    private bool transicaoEmAndamento = false;
    private float tempoUltimoCliqueSair = -999f;
    private int cliquesAcumuladosSair = 0;

    void Awake()
    {
        Time.timeScale = 1f;

        if (canvasGroupFade != null)
        {
            canvasGroupFade.alpha = 0f;
            canvasGroupFade.blocksRaycasts = false;
            canvasGroupFade.interactable = false;
        }
    }

    public void Jogar()
    {
        if (transicaoEmAndamento) return;
        StartCoroutine(FadeOutECarregarCena(nomeCenaJogo));
    }

    public void AbrirOpcoes()
    {
        if (transicaoEmAndamento) return;
        StartCoroutine(FadeOutECarregarCena(nomeCenaOpcoes));
    }

    public void Sair()
    {
        if (transicaoEmAndamento) return;

        float agora = Time.unscaledTime;

        if (cliquesAcumuladosSair == 0 || (agora - tempoUltimoCliqueSair) > janelaDuploCliqueSair)
        {
            cliquesAcumuladosSair = 1;
            tempoUltimoCliqueSair = agora;
            Debug.Log("Clique novamente em até 1 segundo para sair do jogo.");
            return;
        }

        cliquesAcumuladosSair = 0;
        tempoUltimoCliqueSair = -999f;
        Debug.Log("Saindo do jogo...");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private IEnumerator FadeOutECarregarCena(string nomeCena)
    {
        transicaoEmAndamento = true;
        Time.timeScale = 1f;

        if (canvasGroupFade == null)
        {
            CriarCanvasFadeAutomatico();
        }

        canvasGroupFade.gameObject.SetActive(true);
        canvasGroupFade.blocksRaycasts = true;
        canvasGroupFade.interactable = true;

        float tempo = 0f;
        float duracao = Mathf.Max(0.05f, duracaoFadeOut);
        float alphaInicial = canvasGroupFade.alpha;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            canvasGroupFade.alpha = Mathf.Lerp(alphaInicial, 1f, t);
            yield return null;
        }

        canvasGroupFade.alpha = 1f;
        SceneManager.LoadScene(nomeCena);
    }

    private void CriarCanvasFadeAutomatico()
    {
        GameObject canvasObj = new GameObject("FadeOutMenuCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        canvasGroupFade = canvasObj.AddComponent<CanvasGroup>();
        canvasGroupFade.alpha = 0f;
        canvasGroupFade.blocksRaycasts = true;
        canvasGroupFade.interactable = true;

        GameObject fundoObj = new GameObject("FundoFadePreto");
        fundoObj.transform.SetParent(canvasObj.transform, false);

        Image img = fundoObj.AddComponent<Image>();
        img.color = Color.black;

        RectTransform rect = fundoObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}