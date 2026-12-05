using UnityEngine;

public class PlayerMovement2D : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("Hitboxes dos Ataques (Is Trigger)")]
    public BoxCollider2D hitboxSoco1;
    public BoxCollider2D hitboxSoco2;
    public BoxCollider2D hitboxChute;

    [Header("Duração dos Golpes e Janela Ativa")]
    public float duracaoSoco1 = 0.35f;
    public float inicioHitboxSoco1 = 0.08f;
    public float duracaoHitboxSoco1 = 0.14f;

    public float duracaoSoco2 = 0.40f;
    public float inicioHitboxSoco2 = 0.08f;
    public float duracaoHitboxSoco2 = 0.15f;

    public float duracaoChute = 0.45f;
    public float inicioHitboxChute = 0.10f;
    public float duracaoHitboxChute = 0.18f;

    [Tooltip("Tempo máximo após o fim de um golpe para ainda engatar o próximo")]
    public float janelaCombo = 0.25f;

    private Rigidbody2D rb;
    private Animator animator;

    private Vector2 movement;
    private bool facingRight = true;

    private bool estaAtacando = false;
    private float tempoFimAtaque = 0f;
    private float limiteJanelaCombo = 0f;

    private int etapaCombo = 0;
    private bool proximoGolpeNaFila = false;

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
        }

        DesativarTodasHitboxes();
    }

    void Update()
    {
        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        AtualizarJanelaHitbox();

        // Verifica se o golpe atual chegou ao fim
        if (estaAtacando && Time.time >= tempoFimAtaque)
        {
            estaAtacando = false;
            DesativarTodasHitboxes();

            if (proximoGolpeNaFila && etapaCombo < 3)
            {
                proximoGolpeNaFila = false;
                AvancarCombo();
            }
            else if (etapaCombo < 3)
            {
                limiteJanelaCombo = Time.time + janelaCombo;
            }
            else
            {
                ResetarCombo();
            }
        }

        // Reseta o combo se passou do tempo da janela sem novo clique
        if (!estaAtacando && etapaCombo > 0 && Time.time > limiteJanelaCombo)
        {
            ResetarCombo();
        }

        // Entrada na tecla J
        if (Input.GetKeyDown(KeyCode.J))
        {
            if (!estaAtacando)
            {
                if (etapaCombo > 0 && etapaCombo < 3 && Time.time <= limiteJanelaCombo)
                {
                    AvancarCombo();
                }
                else
                {
                    ExecutarGolpe(1);
                }
            }
            else if (etapaCombo < 3)
            {
                proximoGolpeNaFila = true;
            }
        }

        if (animator != null)
        {
            bool isWalking = !estaAtacando && movement.magnitude > 0;
            animator.SetBool("isWalk", isWalking);
        }

        if (!estaAtacando)
        {
            if (movement.x > 0 && !facingRight)
            {
                Flip();
            }
            else if (movement.x < 0 && facingRight)
            {
                Flip();
            }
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

    void AvancarCombo()
    {
        int proximaEtapa = etapaCombo + 1;
        if (proximaEtapa <= 3)
        {
            ExecutarGolpe(proximaEtapa);
        }
        else
        {
            ResetarCombo();
        }
    }

    void ExecutarGolpe(int etapa)
    {
        DesativarTodasHitboxes();

        estaAtacando = true;
        etapaCombo = etapa;
        proximoGolpeNaFila = false;

        string triggerAtivo = "isSoco";
        float duracao = duracaoSoco1;
        float atraso = inicioHitboxSoco1;
        float duracaoHitbox = duracaoHitboxSoco1;
        hitboxAtual = hitboxSoco1;

        if (etapa == 2)
        {
            triggerAtivo = "isSoco2";
            duracao = duracaoSoco2;
            atraso = inicioHitboxSoco2;
            duracaoHitbox = duracaoHitboxSoco2;
            hitboxAtual = hitboxSoco2;
        }
        else if (etapa == 3)
        {
            triggerAtivo = "isChute";
            duracao = duracaoChute;
            atraso = inicioHitboxChute;
            duracaoHitbox = duracaoHitboxChute;
            hitboxAtual = hitboxChute;
        }

        float agora = Time.time;
        tempoFimAtaque = agora + duracao;
        tempoAtivarHitbox = agora + atraso;
        tempoDesativarHitbox = tempoAtivarHitbox + duracaoHitbox;

        if (animator != null)
        {
            animator.ResetTrigger("isSoco");
            animator.ResetTrigger("isSoco2");
            animator.ResetTrigger("isChute");
            animator.SetTrigger(triggerAtivo);
        }
    }

    void DesativarTodasHitboxes()
    {
        if (hitboxSoco1 != null) hitboxSoco1.enabled = false;
        if (hitboxSoco2 != null) hitboxSoco2.enabled = false;
        if (hitboxChute != null) hitboxChute.enabled = false;

        hitboxAtual = null;
        tempoAtivarHitbox = -1f;
        tempoDesativarHitbox = -1f;
    }

    void ResetarCombo()
    {
        etapaCombo = 0;
        proximoGolpeNaFila = false;
        DesativarTodasHitboxes();
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            Vector2 direcao = estaAtacando ? Vector2.zero : movement.normalized;
            rb.MovePosition(rb.position + direcao * moveSpeed * Time.fixedDeltaTime);
        }
    }

    void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1;

        transform.localScale = scale;
    }
}