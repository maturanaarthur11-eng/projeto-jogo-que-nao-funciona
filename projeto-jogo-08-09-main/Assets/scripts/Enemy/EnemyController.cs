using System.Collections.Generic;
using UnityEngine;

public class InimigoBeatEmUp : MonoBehaviour
{
    [Header("Referências")]
    public Transform player;
    [Tooltip("Arraste aqui o Prefab do Heart (ou um objeto da Hierarchy)")]
    public GameObject heartObjeto;
    [Range(0f, 1f)] public float chanceDropHeart = 0.25f;
    [Tooltip("Deslocamento em relação à posição do inimigo ao dropar o Heart (X positivo = direita)")]
    public Vector3 offsetDropHeart = new Vector3(1.2f, 0f, 0f);

    [Header("Vínculo com Barreira")]
    [Tooltip("0 = 1ª barreira (4 inimigos), 1 = 2ª barreira (4 inimigos)")]
    public int indiceBarreira = 0;
    [Tooltip("Opcional: arraste a barreira específica deste inimigo se não quiser usar apenas o índice")]
    public GameObject barreiraVinculada;

    [Header("Profundidade / Ordem de Renderização (Eixo Y)")]
    public bool ordenarPorEixoY = true;
    [Tooltip("Use valores menores como -10 para evitar que o sortingOrder fique gigante")]
    public float multiplicadorOrdemY = -10f;
    public int offsetOrdemBase = 0;
    public int ordemMinima = -40;
    public int ordemMaxima = 40;

    [Header("Vida do Inimigo")]
    public int vidaMaxima = 100;
    [SerializeField] private int vidaAtual;

    [Header("Animação de Levar Dano e Empurrão")]
    public string triggerLevarDano = "isDano";
    public float duracaoHitstun = 0.25f;
    public float duracaoKnockback = 0.16f;

    [Header("IA Burra e Controle de Aglomeração")]
    [Tooltip("Máximo de inimigos permitidos bem perto do Player ao mesmo tempo")]
    public int maxInimigosPerto = 2;
    [Tooltip("Distância do Player considerada 'bem perto' para disputar vaga")]
    public float raioPertoDoPlayer = 2.8f;
    public float velocidade = 3f;
    public float distanciaAtaqueX = 1.35f;
    public float margemY = 0.45f;
    public float cooldownAtaque = 0.65f;
    [Tooltip("Deslocamento mínimo do Player para o inimigo considerar que ele andou")]
    public float toleranciaMovimentoPlayer = 0.08f;

    [Header("Movimento Contínuo em Várias Direções")]
    public float tempoMinimoTrocaDirecao = 0.55f;
    public float tempoMaximoTrocaDirecao = 1.35f;
    [Tooltip("Peso da tendência de rodear/flanquear quando não há vaga perto do Player")]
    [Range(0f, 1f)] public float pesoRodeio = 0.75f;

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
    private SpriteRenderer spriteRenderer;

    private bool estaAtacando = false;
    private bool estaMorto = false;
    private bool estaTomandoDano = false;
    private bool temVagaPerto = false;
    private bool esperandoPlayerAndar = false;

    private float tempoFimHitstun = 0f;
    private float tempoFimKnockback = 0f;
    private Vector2 velocidadeKnockback = Vector2.zero;

    private float tempoFimAtaque = 0f;
    private float proximoAtaqueDisponivel = 0f;

    private Vector2 direcaoAtual = Vector2.right;
    private float proximoTempoTrocaDirecao = 0f;
    private int sentidoOrbita = 1;
    private Vector2 ultimaPosicaoChecada;
    private float tempoUltimaChecagemPosicao = 0f;
    private Vector2 ultimaPosicaoPlayer;

    private BoxCollider2D hitboxAtual;
    private int danoHitboxAtual = 0;
    private float knockbackHitboxAtual = 0f;
    private float tempoAtivarHitbox = -1f;
    private float tempoDesativarHitbox = -1f;
    private readonly HashSet<GameObject> playersAtingidosNoGolpe = new HashSet<GameObject>();

    void Start()
    {
        vidaAtual = vidaMaxima;

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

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

        if (player != null)
        {
            ultimaPosicaoPlayer = player.position;
        }

        sentidoOrbita = Random.Range(0, 2) == 0 ? 1 : -1;
        ultimaPosicaoChecada = transform.position;
        tempoUltimaChecagemPosicao = Time.time;

        RegistrarListenerHitbox(hitboxSoco1);
        RegistrarListenerHitbox(hitboxSoco2);

        DesativarTodasHitboxes();
        IgnorarColisaoFisicaComPersonagens();
        EscolherNovaDirecao(true);
        AtualizarOrdemRenderizacaoPorY();
    }

    public void IgnorarColisaoFisicaComPersonagens()
    {
        Collider2D[] meusColliders = GetComponentsInChildren<Collider2D>(true);

        GameObject jogadorObj = GameObject.FindGameObjectWithTag("Player");
        if (jogadorObj != null)
        {
            Collider2D[] collidersPlayer = jogadorObj.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D colPlayer in collidersPlayer)
            {
                if (colPlayer == null || colPlayer.isTrigger) continue;
                foreach (Collider2D meuCol in meusColliders)
                {
                    if (meuCol == null || meuCol.isTrigger) continue;
                    Physics2D.IgnoreCollision(meuCol, colPlayer, true);
                }
            }
        }

        InimigoBeatEmUp[] outrosInimigos = FindObjectsByType<InimigoBeatEmUp>();
        foreach (InimigoBeatEmUp outro in outrosInimigos)
        {
            if (outro == null || outro == this) continue;
            Collider2D[] collidersOutro = outro.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D colOutro in collidersOutro)
            {
                if (colOutro == null || colOutro.isTrigger) continue;
                foreach (Collider2D meuCol in meusColliders)
                {
                    if (meuCol == null || meuCol.isTrigger) continue;
                    Physics2D.IgnoreCollision(meuCol, colOutro, true);
                }
            }
        }
    }

    void LateUpdate()
    {
        AtualizarOrdemRenderizacaoPorY();
    }

    void AtualizarOrdemRenderizacaoPorY()
    {
        if (!ordenarPorEixoY || spriteRenderer == null) return;

        int ordemCalculada = Mathf.RoundToInt(transform.position.y * multiplicadorOrdemY) + offsetOrdemBase;
        spriteRenderer.sortingOrder = Mathf.Clamp(ordemCalculada, ordemMinima, ordemMaxima);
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

        if (player != null)
        {
            float deslocamentoPlayer = Vector2.Distance(player.position, ultimaPosicaoPlayer);
            if (deslocamentoPlayer > toleranciaMovimentoPlayer)
            {
                esperandoPlayerAndar = false;
                ultimaPosicaoPlayer = player.position;
            }
        }

        AtualizarJanelaHitbox();

        if (estaAtacando && Time.time >= tempoFimAtaque)
        {
            estaAtacando = false;
            DesativarTodasHitboxes();
            proximoAtaqueDisponivel = Time.time + cooldownAtaque;
            ultimaPosicaoChecada = transform.position;
            tempoUltimaChecagemPosicao = Time.time;

            if (!esperandoPlayerAndar)
            {
                EscolherNovaDirecao(true);
            }
        }

        if (!estaAtacando && !estaTomandoDano && !esperandoPlayerAndar && Time.time >= proximoTempoTrocaDirecao)
        {
            EscolherNovaDirecao(false);
        }

        if (!estaAtacando && !estaTomandoDano && !esperandoPlayerAndar && velocidadeKnockback.sqrMagnitude <= 0.001f && Time.time - tempoUltimaChecagemPosicao >= 0.35f)
        {
            float deslocamento = Vector2.Distance(transform.position, ultimaPosicaoChecada);
            if (deslocamento < 0.03f)
            {
                EscolherNovaDirecao(true);
            }
            ultimaPosicaoChecada = transform.position;
            tempoUltimaChecagemPosicao = Time.time;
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

        if (velocidadeKnockback.sqrMagnitude > 0.001f)
        {
            if (rb != null)
            {
                rb.linearVelocity = velocidadeKnockback;
            }
            AtualizarAnimacaoMovimento(false);
            return;
        }

        if (estaTomandoDano || estaAtacando)
        {
            PararMovimento();
            AtualizarAnimacaoMovimento(false);
            return;
        }

        temVagaPerto = AvaliarSeTemVagaPertoDoPlayer();

        if (player != null && temVagaPerto)
        {
            float diffX = player.position.x - transform.position.x;
            float diffY = player.position.y - transform.position.y;
            bool naPosicaoDeBater = Mathf.Abs(diffX) <= distanciaAtaqueX && Mathf.Abs(diffY) <= margemY;

            if (naPosicaoDeBater)
            {
                if (!esperandoPlayerAndar)
                {
                    esperandoPlayerAndar = true;
                    ultimaPosicaoPlayer = player.position;
                }

                PararMovimento();
                AtualizarAnimacaoMovimento(false);
                OlharParaPlayer(diffX);

                if (Time.time >= proximoAtaqueDisponivel)
                {
                    ExecutarSocoAleatorio();
                }
                return;
            }

            if (esperandoPlayerAndar && !naPosicaoDeBater)
            {
                esperandoPlayerAndar = false;
                ultimaPosicaoChecada = transform.position;
                tempoUltimaChecagemPosicao = Time.time;
                EscolherNovaDirecao(true);
            }

            if (!esperandoPlayerAndar && Mathf.Abs(diffX) <= distanciaAtaqueX * 1.2f && Mathf.Abs(diffY) > margemY * 0.65f)
            {
                float dirY = Mathf.Sign(diffY);
                float dirX = Mathf.Abs(diffX) > distanciaAtaqueX * 0.7f ? Mathf.Sign(diffX) * 0.25f : 0f;
                Vector2 passoAlinhamento = new Vector2(dirX, dirY).normalized * velocidade;

                if (rb != null)
                {
                    rb.linearVelocity = passoAlinhamento;
                }
                AtualizarAnimacaoMovimento(true);
                OlharParaPlayer(diffX);
                return;
            }
        }
        else
        {
            esperandoPlayerAndar = false;
        }

        if (esperandoPlayerAndar)
        {
            PararMovimento();
            AtualizarAnimacaoMovimento(false);
            if (player != null)
            {
                OlharParaPlayer(player.position.x - transform.position.x);
            }
            return;
        }

        if (direcaoAtual.sqrMagnitude < 0.01f)
        {
            EscolherNovaDirecao(true);
        }

        Vector2 passo = direcaoAtual.normalized * velocidade;
        if (rb != null)
        {
            rb.linearVelocity = passo;
        }

        AtualizarAnimacaoMovimento(true);

        if (Mathf.Abs(passo.x) > 0.12f)
        {
            transform.localScale = new Vector3(Mathf.Sign(passo.x), 1f, 1f);
        }
        else if (player != null)
        {
            OlharParaPlayer(player.position.x - transform.position.x);
        }
    }

    void OlharParaPlayer(float diffX)
    {
        if (estaAtacando || estaTomandoDano) return;

        if (Mathf.Abs(diffX) > 0.08f)
        {
            transform.localScale = new Vector3(Mathf.Sign(diffX), 1f, 1f);
        }
    }

    bool AvaliarSeTemVagaPertoDoPlayer()
    {
        if (player == null) return false;

        float minhaDistancia = Vector2.Distance(transform.position, player.position);
        bool jaEstouPerto = minhaDistancia <= raioPertoDoPlayer * 1.15f;

        List<InimigoBeatEmUp> candidatos = new List<InimigoBeatEmUp>();
        InimigoBeatEmUp[] todosInimigos = FindObjectsByType<InimigoBeatEmUp>();

        foreach (InimigoBeatEmUp inimigo in todosInimigos)
        {
            if (inimigo == null || inimigo.estaMorto || !inimigo.gameObject.activeInHierarchy) continue;

            float dist = Vector2.Distance(inimigo.transform.position, player.position);
            if (dist <= raioPertoDoPlayer * 1.15f || inimigo == this)
            {
                candidatos.Add(inimigo);
            }
        }

        candidatos.Sort((a, b) =>
        {
            float distA = Vector2.Distance(a.transform.position, player.position);
            float distB = Vector2.Distance(b.transform.position, player.position);
            return distA.CompareTo(distB);
        });

        int limite = Mathf.Max(1, maxInimigosPerto);
        for (int i = 0; i < candidatos.Count && i < limite; i++)
        {
            if (candidatos[i] == this)
            {
                return true;
            }
        }

        if (jaEstouPerto && candidatos.Count > limite)
        {
            return false;
        }

        return candidatos.Count < limite;
    }

    void EscolherNovaDirecao(bool evitarDirecaoAtual)
    {
        proximoTempoTrocaDirecao = Time.time + Random.Range(tempoMinimoTrocaDirecao, tempoMaximoTrocaDirecao);

        if (Random.value < 0.25f)
        {
            sentidoOrbita *= -1;
        }

        Vector2 dirAleatoria = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        if (dirAleatoria.sqrMagnitude < 0.04f)
        {
            dirAleatoria = sentidoOrbita > 0 ? Vector2.right : Vector2.left;
        }
        dirAleatoria.Normalize();

        Vector2 direcaoCalculada = dirAleatoria;

        if (player != null)
        {
            Vector2 paraPlayer = (Vector2)player.position - (Vector2)transform.position;
            float distPlayer = paraPlayer.magnitude;
            Vector2 normalPlayer = distPlayer > 0.001f ? paraPlayer / distPlayer : Vector2.right;
            Vector2 tangenteOrbita = new Vector2(-normalPlayer.y, normalPlayer.x) * sentidoOrbita;

            if (temVagaPerto)
            {
                Vector2 aproximacaoComDesvio = (normalPlayer * 0.75f + tangenteOrbita * 0.3f + dirAleatoria * 0.25f).normalized;
                direcaoCalculada = aproximacaoComDesvio;
            }
            else
            {
                Vector2 ajusteRaio = Vector2.zero;
                if (distPlayer < raioPertoDoPlayer * 0.9f)
                {
                    ajusteRaio = -normalPlayer * 0.7f;
                }
                else if (distPlayer > raioPertoDoPlayer * 2.2f)
                {
                    ajusteRaio = normalPlayer * 0.35f;
                }

                Vector2 rodeio = (tangenteOrbita * pesoRodeio + dirAleatoria * (1f - pesoRodeio * 0.5f) + ajusteRaio).normalized;
                direcaoCalculada = rodeio;
            }
        }

        if (evitarDirecaoAtual && Vector2.Dot(direcaoCalculada, direcaoAtual) > 0.65f)
        {
            direcaoCalculada = new Vector2(-direcaoCalculada.y, direcaoCalculada.x * sentidoOrbita).normalized;
        }

        direcaoAtual = direcaoCalculada;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (estaMorto || estaTomandoDano || esperandoPlayerAndar || velocidadeKnockback.sqrMagnitude > 0.001f) return;

        if (collision.gameObject.GetComponent<BoxCollider2D>() != null)
        {
            if (collision.contactCount > 0)
            {
                Vector2 normalContato = collision.GetContact(0).normal;
                Vector2 refletida = Vector2.Reflect(direcaoAtual, normalContato).normalized;
                Vector2 variacao = new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f));
                direcaoAtual = (refletida + variacao).normalized;
                proximoTempoTrocaDirecao = Time.time + Random.Range(tempoMinimoTrocaDirecao, tempoMaximoTrocaDirecao);
            }
            else
            {
                EscolherNovaDirecao(true);
            }
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (estaMorto || estaTomandoDano || esperandoPlayerAndar || velocidadeKnockback.sqrMagnitude > 0.001f) return;

        if (collision.gameObject.GetComponent<BoxCollider2D>() != null)
        {
            EscolherNovaDirecao(true);
        }
    }

    public void ReceberDano(int quantidadeDano, float forcaEmpurrao = 0f, int direcaoEmpurraoX = 0)
    {
        if (estaMorto || quantidadeDano <= 0) return;

        vidaAtual -= quantidadeDano;
        vidaAtual = Mathf.Max(vidaAtual, 0);

        estaAtacando = false;
        esperandoPlayerAndar = false;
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

    void TentarDroparHeart()
    {
        if (heartObjeto == null) return;

        if (Random.value <= chanceDropHeart)
        {
            Vector3 posicaoDrop = transform.position + offsetDropHeart;
            GameObject novoHeart = Instantiate(heartObjeto, posicaoDrop, Quaternion.identity);
            novoHeart.SetActive(true);
        }
    }

    void Morrer()
    {
        estaMorto = true;
        estaAtacando = false;
        estaTomandoDano = false;
        esperandoPlayerAndar = false;
        velocidadeKnockback = Vector2.zero;
        DesativarTodasHitboxes();
        PararMovimento();
        AtualizarAnimacaoMovimento(false);

        TentarDroparHeart();

        if (ControladorBarreiraInimigos.Instancia != null)
        {
            ControladorBarreiraInimigos.Instancia.RegistrarMorteInimigo(indiceBarreira, barreiraVinculada);
        }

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

        if (hitboxAtual == null)
        {
            Debug.LogWarning($"{gameObject.name} tentou atacar com {(usarSoco1 ? "soco1" : "soco2")}, mas a hitbox não está atribuída no Inspector.");
        }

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
            tempoAtivarHitbox = -1f;
            tempoDesativarHitbox = -1f;
        }
    }

    internal void ProcessarColisaoHitbox(BoxCollider2D hitboxOrigem, Collider2D outro)
    {
        if (estaMorto || estaTomandoDano || hitboxOrigem == null || outro == null) return;
        if (!hitboxOrigem.enabled || hitboxOrigem != hitboxAtual) return;
        if (danoHitboxAtual <= 0) return;

        GameObject alvoPlayer = null;
        if (outro.CompareTag("Player"))
        {
            alvoPlayer = outro.gameObject;
        }
        else if (outro.transform.root != null && outro.transform.root.CompareTag("Player"))
        {
            alvoPlayer = outro.transform.root.gameObject;
        }
        else if (player != null && (outro.transform == player || outro.transform.IsChildOf(player)))
        {
            alvoPlayer = player.gameObject;
        }

        if (alvoPlayer == null) return;

        if (!playersAtingidosNoGolpe.Contains(alvoPlayer))
        {
            playersAtingidosNoGolpe.Add(alvoPlayer);
            int dirX = transform.localScale.x >= 0f ? 1 : -1;

            PlayerMovement2D playerMov = alvoPlayer.GetComponent<PlayerMovement2D>();
            if (playerMov == null) playerMov = alvoPlayer.GetComponentInParent<PlayerMovement2D>();
            if (playerMov == null) playerMov = alvoPlayer.GetComponentInChildren<PlayerMovement2D>();

            if (playerMov != null)
            {
                playerMov.ReceberDano(danoHitboxAtual, knockbackHitboxAtual, dirX);
            }
            else
            {
                alvoPlayer.SendMessage("ReceberDano", danoHitboxAtual, SendMessageOptions.DontRequireReceiver);
            }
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