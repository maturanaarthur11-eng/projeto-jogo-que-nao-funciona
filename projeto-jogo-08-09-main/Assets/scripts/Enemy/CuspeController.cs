using System.Collections;
using UnityEngine;

public class ProjetilAreaBoss : MonoBehaviour
{
    [Header("Animação do Projétil")]
    [Tooltip("Nome do Trigger no Animator do projétil para mudar para 'esparramado no chão'")]
    public string triggerEsparramado = "esparramar";
    [Tooltip("Tempo que o projétil fica esparramado no chão antes de sumir")]
    public float duracaoEsparramadoNoChao = 0.45f;

    [Header("Tamanho da Zona de Aviso = Projétil Esparramado")]
    [Tooltip("Se marcado, ajusta a zona de aviso no chão para ter o mesmo tamanho do projétil esparramado")]
    public bool igualarTamanhoAoProjetilEsparramado = true;
    [Tooltip("Multiplicador do tamanho do projétil esparramado na zona de aviso (1 = tamanho exato)")]
    public Vector2 multiplicadorTamanhoAviso = Vector2.one;

    [Header("Trajetória e Área de Impacto")]
    public float tempoQueda = 0.85f;
    public float alturaArco = 2.2f;
    [Tooltip("Distância horizontal máxima do centro do impacto até o Player")]
    public float raioDanoImpacto = 1.15f;
    [Tooltip("Altura da faixa inferior (pés e pernas) a partir da base do Player que sofre dano")]
    public float alturaFaixaPesPernas = 0.48f;
    public int danoImpacto = 35;
    public float knockbackImpacto = 8f;

    private Vector3 posicaoInicial;
    private Vector3 alvoChao;
    private GameObject demarcacaoAssociada;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private bool jaConfigurado = false;

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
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

            Vector3 basePos = Vector3.Lerp(posicaoInicial, alvoChao, t);
            float arco = 4f * t * (1f - t) * alturaArco;
            transform.position = new Vector3(basePos.x, basePos.y + arco, basePos.z);

            yield return null;
        }

        transform.position = alvoChao;

        if (animator != null && !string.IsNullOrEmpty(triggerEsparramado))
        {
            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.name == triggerEsparramado && param.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.ResetTrigger(triggerEsparramado);
                    animator.SetTrigger(triggerEsparramado);
                    break;
                }
            }
        }

        // Espera 1 frame para o Animator aplicar o sprite/tamanho do projétil esparramado
        yield return null;

        if (igualarTamanhoAoProjetilEsparramado && demarcacaoAssociada != null)
        {
            AjustarDemarcacaoAoTamanhoDoProjetil(demarcacaoAssociada);
        }

        AplicarDanoNaArea();

        if (demarcacaoAssociada != null)
        {
            Destroy(demarcacaoAssociada);
            demarcacaoAssociada = null;
        }

        yield return new WaitForSeconds(Mathf.Max(0.05f, duracaoEsparramadoNoChao));
        Destroy(gameObject);
    }

    void AjustarDemarcacaoAoTamanhoDoProjetil(GameObject marc)
    {
        if (marc == null) return;

        Vector2 tamanhoEsparramado = ObterTamanhoAtualProjetil();
        float larguraAlvo = Mathf.Max(0.1f, tamanhoEsparramado.x * multiplicadorTamanhoAviso.x);
        float alturaAlvo = Mathf.Max(0.1f, tamanhoEsparramado.y * multiplicadorTamanhoAviso.y);

        SpriteRenderer srMarc = marc.GetComponent<SpriteRenderer>();
        if (srMarc == null)
        {
            srMarc = marc.GetComponentInChildren<SpriteRenderer>();
        }

        if (srMarc != null && srMarc.sprite != null)
        {
            Vector2 spriteSize = srMarc.sprite.bounds.size;
            if (spriteSize.x > 0.0001f && spriteSize.y > 0.0001f)
            {
                marc.transform.localScale = new Vector3(
                    larguraAlvo / spriteSize.x,
                    alturaAlvo / spriteSize.y,
                    marc.transform.localScale.z
                );
                return;
            }
        }

        marc.transform.localScale = new Vector3(larguraAlvo, alturaAlvo, marc.transform.localScale.z);
    }

    Vector2 ObterTamanhoAtualProjetil()
    {
        if (spriteRenderer != null)
        {
            Bounds b = spriteRenderer.bounds;
            if (b.size.x > 0.0001f && b.size.y > 0.0001f)
            {
                return new Vector2(b.size.x, b.size.y);
            }

            if (spriteRenderer.sprite != null)
            {
                Vector2 s = spriteRenderer.sprite.bounds.size;
                Vector3 lossy = spriteRenderer.transform.lossyScale;
                return new Vector2(Mathf.Abs(s.x * lossy.x), Mathf.Abs(s.y * lossy.y));
            }
        }

        return new Vector2(raioDanoImpacto * 2f, alturaFaixaPesPernas);
    }

    void AplicarDanoNaArea()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        Collider2D colPlayer = ObterColisorBasePlayer(playerObj);
        float baseY = colPlayer != null ? colPlayer.bounds.min.y : playerObj.transform.position.y;
        float topoFaixaInferiorY = baseY + Mathf.Max(0.1f, alturaFaixaPesPernas);
        float centroXPlayer = colPlayer != null ? colPlayer.bounds.center.x : playerObj.transform.position.x;

        float distHorizontal = Mathf.Abs(centroXPlayer - alvoChao.x);
        bool dentroLargura = distHorizontal <= raioDanoImpacto;
        bool encostouNosPesOuPernas = alvoChao.y >= (baseY - 0.35f) && alvoChao.y <= topoFaixaInferiorY;

        if (dentroLargura && encostouNosPesOuPernas)
        {
            PlayerMovement2D playerMov = playerObj.GetComponent<PlayerMovement2D>();
            if (playerMov == null) playerMov = playerObj.GetComponentInParent<PlayerMovement2D>();
            if (playerMov == null) playerMov = playerObj.GetComponentInChildren<PlayerMovement2D>();

            if (playerMov != null)
            {
                int dirKnockback = centroXPlayer >= alvoChao.x ? 1 : -1;
                playerMov.ReceberDano(danoImpacto, knockbackImpacto, dirKnockback);
            }
        }
    }

    Collider2D ObterColisorBasePlayer(GameObject playerObj)
    {
        Collider2D[] colliders = playerObj.GetComponentsInChildren<Collider2D>(true);
        Collider2D melhorColisor = null;
        float menorBaseY = float.PositiveInfinity;

        foreach (Collider2D col in colliders)
        {
            if (col == null || !col.enabled || col.isTrigger) continue;

            if (col.bounds.min.y < menorBaseY)
            {
                menorBaseY = col.bounds.min.y;
                melhorColisor = col;
            }
        }

        return melhorColisor;
    }

    void OnDestroy()
    {
        if (demarcacaoAssociada != null)
        {
            Destroy(demarcacaoAssociada);
        }
    }
}