using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjetilAreaBoss : MonoBehaviour
{
    [Header("Animação do Projétil")]
    [Tooltip("Nome do trigger ou estado opcional ao atingir o chão")]
    public string triggerImpacto = "impacto";
    public float duracaoAnimacaoImpacto = 0.25f;

    [Header("Trajetória e Área de Impacto")]
    [Tooltip("Tempo em segundos que o projétil leva para cair no ponto demarcado")]
    public float tempoQueda = 0.85f;
    [Tooltip("Altura extra do arco/queda no eixo Y durante o trajeto")]
    public float alturaArco = 2.2f;
    [Tooltip("Raio/distância ao redor do ponto de impacto que acerta o Player")]
    public float raioDanoImpacto = 1.15f;
    public int danoImpacto = 35;
    public float knockbackImpacto = 8f;

    private Vector3 posicaoInicial;
    private Vector3 alvoChao;
    private GameObject demarcacaoAssociada;
    private Animator animator;
    private bool jaConfigurado = false;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void ConfigurarTrajetoria(
        Vector3 inicio,
        Vector3 destinoChao,
        GameObject demarcacao,
        int dano,
        float knockback,
        float tempoDeQueda = -1f)
    {
        posicaoInicial = inicio;
        alvoChao = destinoChao;
        demarcacaoAssociada = demarcacao;
        danoImpacto = dano;
        knockbackImpacto = knockback;
        if (tempoDeQueda > 0.05f)
        {
            tempoQueda = tempoDeQueda;
        }

        transform.position = posicaoInicial;
        jaConfigurado = true;
        StartCoroutine(ExecutarQueda());
    }

    IEnumerator ExecutarQueda()
    {
        if (!jaConfigurado) yield break;

        float decorrido = 0f;
        float duracao = Mathf.Max(0.1f, tempoQueda);

        while (decorrido < duracao)
        {
            decorrido += Time.deltaTime;
            float t = Mathf.Clamp01(decorrido / duracao);

            // Interpolação linear entre o ponto de saída e o alvo no chão
            Vector3 basePos = Vector3.Lerp(posicaoInicial, alvoChao, t);

            // Arco parabólico no eixo Y para dar sensação de lançamento e queda
            float arco = 4f * t * (1f - t) * alturaArco;
            transform.position = new Vector3(basePos.x, basePos.y + arco, basePos.z);

            yield return null;
        }

        transform.position = alvoChao;
        AplicarDanoNaArea();

        if (demarcacaoAssociada != null)
        {
            Destroy(demarcacaoAssociada);
            demarcacaoAssociada = null;
        }

        if (animator != null && !string.IsNullOrEmpty(triggerImpacto))
        {
            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.name == triggerImpacto && param.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.ResetTrigger(triggerImpacto);
                    animator.SetTrigger(triggerImpacto);
                    yield return new WaitForSeconds(duracaoAnimacaoImpacto);
                    break;
                }
            }
        }

        Destroy(gameObject);
    }

    void AplicarDanoNaArea()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        float distancia = Vector2.Distance(playerObj.transform.position, alvoChao);
        if (distancia <= raioDanoImpacto)
        {
            PlayerMovement2D playerMov = playerObj.GetComponent<PlayerMovement2D>();
            if (playerMov == null) playerMov = playerObj.GetComponentInParent<PlayerMovement2D>();
            if (playerMov == null) playerMov = playerObj.GetComponentInChildren<PlayerMovement2D>();

            if (playerMov != null)
            {
                int dirKnockback = playerObj.transform.position.x >= alvoChao.x ? 1 : -1;
                playerMov.ReceberDano(danoImpacto, knockbackImpacto, dirKnockback);
            }
        }
    }

    void OnDestroy()
    {
        if (demarcacaoAssociada != null)
        {
            Destroy(demarcacaoAssociada);
        }
    }
}