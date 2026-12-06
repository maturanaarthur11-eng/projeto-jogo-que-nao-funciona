using System.Collections.Generic;
using UnityEngine;

public class InimigoBeatEmUp : MonoBehaviour
{
    [Header("Referências")]
    public Transform player;

    [Header("Vida do Inimigo")]
    public int vidaMaxima = 100;
    [SerializeField] private int vidaAtual;

    [Header("Animação de Levar Dano e Empurrão")]
    public string triggerLevarDano = "isDano";
    public float duracaoHitstun = 0.25f;
    public float duracaoKnockback = 0.16f;

    [Header("Movimento e Alcance")]
    public float velocidade = 3f;
    public float distanciaAtaqueX = 1.2f; // Distância horizontal para parar e bater
    public float margemY = 0.15f;        // Tolerância de alinhamento vertical
    public float cooldownAtaque = 0.7f;  // Pausa entre golpes

    [Header("Hitboxes dos Socos (Is Trigger)")]
    public BoxCollider2D hitboxSoco1;
    public BoxCollider2D hitboxSoco2;

    [Header("Dano e Empurrão dos Socos")]
    public int danoSoco1 = 15;
    public float knockbackSoco1 = 3.5f;

    public int danoSoco2 = 20;
    public float knockbackSoco2 = 5f;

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
    private bool estaMorto = false;
    private bool estaTomandoDano = false;
    private float tempoFimHitstun = 0f;
    private float tempoFimKnockback = 0f;
    private Vector2 velocidadeKnockback = Vector2.zero;

    private float tempoFimAtaque = 0f;
    private float proximoAtaqueDisponivel = 0f;

    private BoxCollider2D hitboxAtual;
    private int danoHitboxAtual = 0;
    private float knockbackHitboxAtual = 0f;
    private float tempoAtivarHitbox = -1f;
    private float tempoDesativarHitbox = -1f;
    private readonly HashSet<PlayerMovement2D> playersAtingidosNoGolpe = new HashSet<PlayerMovement2D>();

    void Start()
    {
        vidaAtual = vidaMaxima;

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

        RegistrarListenerHitbox(hitboxSoco1);
        RegistrarListenerHitbox(hitboxSoco2);

        DesativarTodasHitboxes();
    }

    void RegistrarListenerHitbox(BoxCollider2D hitbox)
    {
        if (hitbox == null) return;

        hitbox.isTrigger = true;
        EncaminhadorHitboxInimigo encaminhador = hitbox.GetComponent<EncaminhadorHitboxInimigo>();
        if (encaminhador == null)
        {
            encaminhador = hitbox.gameObject.AddComponent<EncaminhadorHitboxInimigo>();
        }
        encaminhador.dono = this;
        encaminhador.hitboxAssociada = hitbox;
    }

    void Update()
    {
        if (estaMorto) return;

        if (estaTomandoDano && Time.time >= tempoFimHitstun)
        {
            estaTomandoDano = false;
        }

        if (velocidadeKnockback.sqrMagnitude > 0.001f && Time.time >= tempoFimKnockback)
        {
            velocidadeKnockback = Vector2.zero;
        }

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
        if (estaMorto)
        {
            PararMovimento();
            AtualizarAnimacaoMovimento(false);
            return;
        }

        // Aplica empurrão se estiver ativo
        if (velocidadeKnockback.sqrMagnitude > 0.001f)
        {
            if (rb != null)
            {
                rb.linearVelocity = velocidadeKnockback;
            }
            AtualizarAnimacaoMovimento(false);
            return;
        }

        if (player == null || estaAtacando || estaTomandoDano)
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

    public void ReceberDano(int quantidadeDano, float forcaEmpurrao = 0f, int direcaoEmpurraoX = 0)
    {
        if (estaMorto || quantidadeDano <= 0) return;

        vidaAtual -= quantidadeDano;
        vidaAtual = Mathf.Max(vidaAtual, 0);

        estaAtacando = false;
        DesativarTodasHitboxes();

        estaTomandoDano = true;
        tempoFimHitstun = Time.time + duracaoHitstun;

        if (forcaEmpurrao > 0f)
        {
            int dirX = direcaoEmpurraoX != 0 ? (direcaoEmpurraoX > 0 ? 1 : -1) : (transform.localScale.x >= 0f ? -1 : 1);
            velocidadeKnockback = new Vector2(dirX * forcaEmpurrao, 0f);
            tempoFimKnockback = Time.time + duracaoKnockback;
        }

        if (animator != null && !string.IsNullOrEmpty(triggerLevarDano))
        {
            AtualizarAnimacaoMovimento(false);
            animator.ResetTrigger(triggerLevarDano);
            animator.SetTrigger(triggerLevarDano);
        }

        Debug.Log($"{gameObject.name} recebeu {quantidadeDano} de dano! Vida restante: {vidaAtual}/{vidaMaxima}");

        if (vidaAtual <= 0)
        {
            Morrer();
        }
    }

    void Morrer()
    {
        estaMorto = true;
        estaAtacando = false;
        estaTomandoDano = false;
        velocidadeKnockback = Vector2.zero;
        DesativarTodasHitboxes();
        PararMovimento();
        AtualizarAnimacaoMovimento(false);

        Debug.Log($"{gameObject.name} foi derrotado!");
        gameObject.SetActive(false);
    }

    void ExecutarSocoAleatorio()
    {
        DesativarTodasHitboxes();
        PararMovimento();
        AtualizarAnimacaoMovimento(false);

        estaAtacando = true;
        playersAtingidosNoGolpe.Clear();

        bool usarSoco1 = Random.Range(0, 2) == 0;

        string triggerAtivo = usarSoco1 ? triggerSoco1 : triggerSoco2;
        float duracao = usarSoco1 ? duracaoSoco1 : duracaoSoco2;
        float atraso = usarSoco1 ? inicioHitboxSoco1 : inicioHitboxSoco2;
        float duracaoHitbox = usarSoco1 ? duracaoHitboxSoco1 : duracaoHitboxSoco2;
        hitboxAtual = usarSoco1 ? hitboxSoco1 : hitboxSoco2;
        danoHitboxAtual = usarSoco1 ? danoSoco1 : danoSoco2;
        knockbackHitboxAtual = usarSoco1 ? knockbackSoco1 : knockbackSoco2;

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
            playersAtingidosNoGolpe.Clear();
            hitboxAtual.enabled = true;
        }
        else if (hitboxAtual.enabled && Time.time >= tempoDesativarHitbox)
        {
            hitboxAtual.enabled = false;
            hitboxAtual = null;
            danoHitboxAtual = 0;
            knockbackHitboxAtual = 0f;
        }
    }

    internal void ProcessarColisaoHitbox(BoxCollider2D hitboxOrigem, Collider2D outro)
    {
        if (estaMorto || estaTomandoDano || hitboxOrigem == null || outro == null) return;
        if (!hitboxOrigem.enabled || hitboxOrigem != hitboxAtual) return;
        if (danoHitboxAtual <= 0) return;

        PlayerMovement2D playerHit = outro.GetComponent<PlayerMovement2D>();
        if (playerHit == null)
        {
            playerHit = outro.GetComponentInParent<PlayerMovement2D>();
        }

        if (playerHit != null && !playersAtingidosNoGolpe.Contains(playerHit))
        {
            playersAtingidosNoGolpe.Add(playerHit);
            int dirX = transform.localScale.x >= 0f ? 1 : -1;
            playerHit.ReceberDano(danoHitboxAtual, knockbackHitboxAtual, dirX);
        }
    }

    void DesativarTodasHitboxes()
    {
        if (hitboxSoco1 != null) hitboxSoco1.enabled = false;
        if (hitboxSoco2 != null) hitboxSoco2.enabled = false;

        hitboxAtual = null;
        danoHitboxAtual = 0;
        knockbackHitboxAtual = 0f;
        tempoAtivarHitbox = -1f;
        tempoDesativarHitbox = -1f;
        playersAtingidosNoGolpe.Clear();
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

public class EncaminhadorHitboxInimigo : MonoBehaviour
{
    internal InimigoBeatEmUp dono;
    internal BoxCollider2D hitboxAssociada;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (dono != null)
        {
            dono.ProcessarColisaoHitbox(hitboxAssociada, other);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (dono != null)
        {
            dono.ProcessarColisaoHitbox(hitboxAssociada, other);
        }
    }
}