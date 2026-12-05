using UnityEngine;

public class InimigoBeatEmUp : MonoBehaviour
{
    [Header("Referências")]
    public Transform player;

    [Header("Movimento e Alcance")]
    public float velocidade = 3f;
    public float distanciaAtaqueX = 1.2f; // Distância horizontal para parar e bater
    public float margemY = 0.15f;        // Tolerância de alinhamento vertical
    public float cooldownAtaque = 0.7f;  // Pausa entre golpes

    [Header("Hitboxes dos Socos (Is Trigger)")]
    public BoxCollider2D hitboxSoco1;
    public BoxCollider2D hitboxSoco2;

    [Header("Triggers do Animator")]
    public string triggerSoco1 = "soco1";
    public string triggerSoco2 = "soco2";

    [Header("Duração dos Socos e Janela Ativa")]
    public float duracaoSoco1 = 0.35f;
    public float inicioHitboxSoco1 = 0.08f;
    public float duracaoHitboxSoco1 = 0.14f;

    public float duracaoSoco2 = 0.40f;
    public float inicioHitboxSoco2 = 0.08f;
    public float duracaoHitboxSoco2 = 0.15f;

    private Rigidbody2D rb;
    private Animator animator;

    private bool estaAtacando = false;
    private float tempoFimAtaque = 0f;
    private float proximoAtaqueDisponivel = 0f;

    private BoxCollider2D hitboxAtual;
    private float tempoAtivarHitbox = -1f;
    private float tempoDesativarHitbox = -1f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        if (player == null)
        {
            GameObject jogadorObj = GameObject.FindGameObjectWithTag("Player");
            if (jogadorObj != null)
            {
                player = jogadorObj.transform;
            }
        }

        DesativarTodasHitboxes();
    }

    void Update()
    {
        AtualizarJanelaHitbox();

        if (estaAtacando && Time.time >= tempoFimAtaque)
        {
            estaAtacando = false;
            DesativarTodasHitboxes();
            proximoAtaqueDisponivel = Time.time + cooldownAtaque;
        }
    }

    void FixedUpdate()
    {
        if (player == null)
        {
            PararMovimento();
            AtualizarAnimacaoMovimento(false);
            return;
        }

        // Durante o soco, o inimigo para para não deslizar no meio da animação
        if (estaAtacando)
        {
            PararMovimento();
            AtualizarAnimacaoMovimento(false);
            return;
        }

        float diffX = player.position.x - transform.position.x;
        float diffY = player.position.y - transform.position.y;

        Vector2 direcao = Vector2.zero;

        // 1. Alinha no eixo Y (profundidade) primeiro
        if (Mathf.Abs(diffY) > margemY)
        {
            direcao.y = Mathf.Sign(diffY);
        }

        // 2. Aproxima no eixo X até chegar na distância do golpe
        if (Mathf.Abs(diffX) > distanciaAtaqueX)
        {
            direcao.x = Mathf.Sign(diffX);
        }

        if (rb != null)
        {
            rb.linearVelocity = direcao.normalized * velocidade;
        }

        bool estaAndando = direcao.sqrMagnitude > 0.001f;
        AtualizarAnimacaoMovimento(estaAndando);

        // Vira o sprite para olhar para o jogador
        if (Mathf.Abs(diffX) > 0.01f)
        {
            transform.localScale = new Vector3(Mathf.Sign(diffX), 1f, 1f);
        }

        // 3. Se está alinhado e o cooldown terminou, sorteia entre soco1 e soco2
        if (Mathf.Abs(diffX) <= distanciaAtaqueX && Mathf.Abs(diffY) <= margemY && Time.time >= proximoAtaqueDisponivel)
        {
            ExecutarSocoAleatorio();
        }
    }

    void ExecutarSocoAleatorio()
    {
        DesativarTodasHitboxes();
        PararMovimento();
        AtualizarAnimacaoMovimento(false);

        estaAtacando = true;

        // Sorteia 0 para soco1 ou 1 para soco2
        bool usarSoco1 = Random.Range(0, 2) == 0;

        string triggerAtivo = usarSoco1 ? triggerSoco1 : triggerSoco2;
        float duracao = usarSoco1 ? duracaoSoco1 : duracaoSoco2;
        float atraso = usarSoco1 ? inicioHitboxSoco1 : inicioHitboxSoco2;
        float duracaoHitbox = usarSoco1 ? duracaoHitboxSoco1 : duracaoHitboxSoco2;
        hitboxAtual = usarSoco1 ? hitboxSoco1 : hitboxSoco2;

        float agora = Time.time;
        tempoFimAtaque = agora + duracao;
        tempoAtivarHitbox = agora + atraso;
        tempoDesativarHitbox = tempoAtivarHitbox + duracaoHitbox;

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(triggerSoco1)) animator.ResetTrigger(triggerSoco1);
            if (!string.IsNullOrEmpty(triggerSoco2)) animator.ResetTrigger(triggerSoco2);
            if (!string.IsNullOrEmpty(triggerAtivo)) animator.SetTrigger(triggerAtivo);
        }
    }

    void AtualizarJanelaHitbox()
    {
        if (hitboxAtual == null) return;

        if (!hitboxAtual.enabled && tempoAtivarHitbox >= 0f && Time.time >= tempoAtivarHitbox && Time.time < tempoDesativarHitbox)
        {
            hitboxAtual.enabled = true;
        }
        else if (hitboxAtual.enabled && Time.time >= tempoDesativarHitbox)
        {
            hitboxAtual.enabled = false;
            hitboxAtual = null;
        }
    }

    void DesativarTodasHitboxes()
    {
        if (hitboxSoco1 != null) hitboxSoco1.enabled = false;
        if (hitboxSoco2 != null) hitboxSoco2.enabled = false;

        hitboxAtual = null;
        tempoAtivarHitbox = -1f;
        tempoDesativarHitbox = -1f;
    }

    void PararMovimento()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    void AtualizarAnimacaoMovimento(bool estaAndando)
    {
        if (animator == null) return;

        animator.SetBool("isWalking", estaAndando);
        animator.SetBool("idle", !estaAndando);
    }
}