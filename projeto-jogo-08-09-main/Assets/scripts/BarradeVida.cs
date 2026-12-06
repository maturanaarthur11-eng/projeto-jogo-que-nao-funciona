using UnityEngine;
using UnityEngine.UI;

public class BarraDeVidaSlider : MonoBehaviour
{
    [Header("Referência do Slider")]
    public Slider sliderVida;

    [Header("Suavização Visual")]
    [Tooltip("Se marcado, a barra desce suavemente; se desmarcado, desce na hora exata do golpe")]
    public bool suavizarMovimento = true;
    public float velocidadeSuavizacao = 12f;

    private float valorAlvoNormalizado = 1f;

    void Awake()
    {
        if (sliderVida == null)
        {
            sliderVida = GetComponent<Slider>();
        }

        if (sliderVida != null)
        {
            sliderVida.minValue = 0f;
            sliderVida.maxValue = 1f;
            sliderVida.value = 1f;
        }
    }

    void Update()
    {
        if (sliderVida == null) return;

        if (suavizarMovimento)
        {
            // Usa unscaledDeltaTime para continuar funcionando mesmo se Time.timeScale virar 0 na morte
            sliderVida.value = Mathf.MoveTowards(
                sliderVida.value,
                valorAlvoNormalizado,
                velocidadeSuavizacao * Time.unscaledDeltaTime
            );
        }
        else
        {
            sliderVida.value = valorAlvoNormalizado;
        }
    }

    public void AtualizarPorcentagemVida(float vidaAtual, float vidaMaxima)
    {
        if (sliderVida == null || vidaMaxima <= 0f) return;

        // Ex.: 90 de 100 = 0.90 (90%); 50 de 100 = 0.50 (50%)
        valorAlvoNormalizado = Mathf.Clamp01(vidaAtual / vidaMaxima);

        if (!suavizarMovimento)
        {
            sliderVida.value = valorAlvoNormalizado;
        }
    }

    public void DefinirValorImediato(float vidaAtual, float vidaMaxima)
    {
        if (sliderVida == null || vidaMaxima <= 0f) return;

        valorAlvoNormalizado = Mathf.Clamp01(vidaAtual / vidaMaxima);
        sliderVida.value = valorAlvoNormalizado;
    }
}