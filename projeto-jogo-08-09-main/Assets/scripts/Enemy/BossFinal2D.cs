using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossFinalBeatEmUp : MonoBehaviour
{
    [Header("Referências")]
    public Transform player;
    [Tooltip("Ponto de saída dos projéteis (se deixar vazio, sai da posição do boss)")]
    public Transform pontoLancamentoProjeteis;
    [Tooltip("Opcional: objeto do Heart ao derrotar o boss")]
    public GameObject heartObjeto;
    [Range(0f, 1f)] public float chanceDropHeart = 1f;
    public Vector3 offsetDropHeart = new Vector3(1.2f, 0f, 0f);

    [Header("Profundidade / Ordem de Renderização (Eixo Y)")]
    public bool ordenarPorEixoY = true;
    public float multiplicadorOrdemY = -10f;
    public int offsetOrdemBase = 0;
    public int ordemMinima = -40;
    public int ordemMaxima = 40;

    [Header("Vida do Boss")]
    public int vidaMaxima = 400;
    [SerializeField] private int vidaAtual;

    [Header("Distância Perto x Longe")]
    [Tooltip("Se o Player estiver dentro dessa distância no X e margemY, o boss só dá ataque normal")]
    public float distanciaPertoAtaqueNormalX = 2.4f;
    public float margemY = 1.4f;
    public float cooldownAtaqueNormal = 0.9f;
    [Tooltip("Se marcado, quando o Player chegar perto enquanto o boss está CARREGANDO o especial, ele cancela o especial e bate normal")]
    public bool cancelarCarregamentoEspecialAoChegarPerto = true;

    [Header("Parâmetros do Animator")]
    public string paramIdle = "idle";
    public string triggerHurt = "isDano";
    public string triggerAtaqueNormal = "ataqueNormal";
    public string triggerCarregandoEspecial = "carregandoEspecial";
    public string triggerAtaqueEspecial = "ataqueEspecial";

    [Header("Hurt / Dano e Empurrão")]
    public float duracaoHitstun = 0.22f;
    public float duracaoKnockback = 0f;
    public bool imuneInterrupcaoNoEspecial = true;

    [Header("Ataque Normal (Quando o Player está perto)")]
    public BoxCollider2D hitboxAtaqueNormal;
    public int danoAtaqueNormal = 20;
    public float knockbackAtaqueNormal = 4.5f;
    public float duracaoAtaqueNormal = 0.45f;
    public float inicioHitboxNormal = 0.12f;
    public float duracaoHitboxNormal = 0.16f;

    [Header("Ataque Especial: 2 Projéteis (Objeto da Hierarchy)")]
    [Tooltip("Arraste aqui o objeto do projétil direto da Hierarchy")]
    public GameObject modeloProjetil;
    [Tooltip("Opcional: objeto de demarcação no chão. Se deixar vazio, o código cria automaticamente")]
    public GameObject modeloDemarcacaoArea;
    [Tooltip("Tamanho (largura X, altura Y) em unidades do mundo do quadrado que indica onde o projétil vai cair")]
    public Vector2 tamanhoQuadradoDemarcacao = new Vector2(1.8f, 0.9f);
    [Tooltip("Se marcado, a área que acerta o Player acompanha o tamanho do quadrado")]
    public bool sincronizarAreaDanoComQuadrado = true;
    [Tooltip("Se marcado, lança quando o Animation Event chamar 'LancarDoisProjeteisNoEvento'. Se desmarcado, lança automaticamente ao iniciar o ataqueEspecial.")]
    public bool usarAnimationEventParaLancar = true;
    public float cooldownEspecialLonge = 2.2f;
    public float duracaoCarregamentoEspecial = 0.95f;
    public float duracaoAnimacaoLancamento = 0.55f;
    public float tempoQuedaProjeteis = 0.85f;
    public int danoProjetil = 35;
    public float knockbackProjetil = 8f;

    [Header("Limites Aleatórios à Esquerda para os 2 Projéteis")]
    [Tooltip("Distância à esquerda do boss (valores negativos = lado esquerdo da tela)")]
    public Vector2 faixaXEsquerdaChao = new Vector2(-6.5f, -1.5f);
    public Vector2 faixaOffsetYChao = new Vector2(-1.4f, 1.4f);
    public float distanciaMinimaEntreAlvos = 1.4f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Coroutine rotinaEspecial;
    private Coroutine rotinaAtaqueNormal;
    private Vector3 posicaoFixaDoBoss;

    private bool estaMorto = false;
    private bool estaTomandoDano = false;
    private bool estaAtacandoNormal = false;
    private bool estaCarregandoEspecial = false;
    private bool estaExecutandoEspecial = false;
    private bool projeteisJaLancadosNoCiclo = false;

    private int direcaoOlhar = 1;
    private float proximoAtaqueNormalDisponivel = 0f;
    private float proximoEspecialDisponivel = 0f;
    private float tempoFimHitstun = 0f;
    private float tempoFimKnockback = 0f;
    private Vector2 velocidadeKnockback = Vector2.zero;

    private BoxCollider2D hitboxAtiva;
    private int danoHitboxAtiva = 0;
    private float knockbackHitboxAtiva = 0f;
    private float tempoAtivarHitbox = -1f;
    private float tempoDesativarHitbox = -1f;
    private readonly HashSet<GameObject> playersAtingidosNoGolpe = new HashSet<GameObject>();

    void Start()
    {
        vidaAtual = vidaMaxima;
        posicaoFixaDoBoss = transform.position;
        direcaoOlhar = transform.localScale.x >= 0f ? 1 : -1;

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (rb != null)
        {
            // Kinematic impede que o Player empurre o boss, mantendo colisão física sólida
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearVelocity = Vector2.zero;
        }

        if (player == null)
        {
            GameObject jogadorObj = GameObject.FindGameObjectWithTag("Player");
            if (jogadorObj != null)
            {
                player = jogadorObj.transform;
            }
        }

        if (modeloProjetil != null && modeloProjetil.scene.IsValid())
        {
            modeloProjetil.SetActive(false);
        }

        if (modeloDemarcacaoArea != null && modeloDemarcacaoArea.scene.IsValid())
        {
            modeloDemarcacaoArea.SetActive(false);
        }

        RegistrarListenerHitbox(hitboxAtaqueNormal);
        DesativarHitboxNormal();
        ConfigurarBloqueioFisicoComPlayer(true);
        AtualizarAnimacaoIdle();
        AtualizarOrdemRenderizacaoPorY();
    }

    public void DefinirTamanhoQuadradoDemarcacao(float largura, float altura)
    {
        tamanhoQuadradoDemarcacao = new Vector2(Mathf.Max(0.1f, largura), Mathf.Max(0.1f, altura));
    }

    public void ConfigurarBloqueioFisicoComPlayer(bool bloquear)
    {
        Collider2D[] meusColliders = GetComponentsInChildren<Collider2D>(true);
        GameObject jogadorObj = player != null ? player.gameObject : GameObject.FindGameObjectWithTag("Player");
        if (jogadorObj == null) return;

        Collider2D[] collidersPlayer = jogadorObj.GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D colPlayer in collidersPlayer)
        {
            if (colPlayer == null || colPlayer.isTrigger) continue;

            foreach (Collider2D meuCol in meusColliders)
            {
                if (meuCol == null || meuCol.isTrigger) continue;
                Physics2D.IgnoreCollision(meuCol, colPlayer, !bloquear);
            }
        }
    }

    void LateUpdate()
    {
        // Garante que o boss nunca seja empurrado do ponto dele
        if (!estaMorto && transform.position != posicaoFixaDoBoss)
        {
            transform.position = posicaoFixaDoBoss;
        }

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
        EncaminhadorHitboxBoss encaminhador = hitbox.GetComponent<EncaminhadorHitboxBoss>();
        if (encaminhador == null)
        {
            encaminhador = hitbox.gameObject.AddComponent<EncaminhadorHitboxBoss>();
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
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (!estaMorto && transform.position != posicaoFixaDoBoss)
        {
            transform.position = posicaoFixaDoBoss;
        }

        if (estaMorto)
        {
            AtualizarAnimacaoIdle();
            return;
        }

        AtualizarAnimacaoIdle();

        if (player == null || estaTomandoDano)
        {
            return;
        }

        float diffX = player.position.x - transform.position.x;
        float diffY = player.position.y - transform.position.y;
        bool playerEstaPerto = Mathf.Abs(diffX) <= distanciaPertoAtaqueNormalX && Mathf.Abs(diffY) <= margemY;

        // Se o Player chegar perto enquanto o boss está apenas carregando o especial, cancela e bate normal
        if (playerEstaPerto && cancelarCarregamentoEspecialAoChegarPerto && estaCarregandoEspecial && !estaExecutandoEspecial)
        {
            CancelarEspecialParaAtaqueNormal(diffX);
            return;
        }

        if (estaAtacandoNormal || estaCarregandoEspecial || estaExecutandoEspecial)
        {
            return;
        }

        OlharParaDirecao(diffX);

        if (playerEstaPerto)
        {
            if (Time.time >= proximoAtaqueNormalDisponivel)
            {
                IniciarAtaqueNormal();
            }
        }
        else
        {
            if (Time.time >= proximoEspecialDisponivel && rotinaEspecial == null)
            {
                rotinaEspecial = StartCoroutine(CicloCarregarELancarDoisProjeteis());
            }
        }
    }

    void CancelarEspecialParaAtaqueNormal(float diffX)
    {
        if (rotinaEspecial != null)
        {
            StopCoroutine(rotinaEspecial);
            rotinaEspecial = null;
        }

        estaCarregandoEspecial = false;
        estaExecutandoEspecial = false;
        projeteisJaLancadosNoCiclo = false;

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(triggerCarregandoEspecial)) animator.ResetTrigger(triggerCarregandoEspecial);
            if (!string.IsNullOrEmpty(triggerAtaqueEspecial)) animator.ResetTrigger(triggerAtaqueEspecial);
        }

        OlharParaDirecao(diffX);
        IniciarAtaqueNormal();
    }

    void OlharParaDirecao(float diffX)
    {
        if (estaAtacandoNormal || estaCarregandoEspecial || estaExecutandoEspecial || estaTomandoDano) return;

        if (Mathf.Abs(diffX) > 0.08f)
        {
            direcaoOlhar = diffX > 0f ? 1 : -1;
            transform.localScale = new Vector3(direcaoOlhar, 1f, 1f);
        }
    }

    void IniciarAtaqueNormal()
    {
        if (rotinaAtaqueNormal != null)
        {
            StopCoroutine(rotinaAtaqueNormal);
            rotinaAtaqueNormal = null;
        }

        DesativarHitboxNormal();
        AtualizarAnimacaoIdle();

        estaAtacandoNormal = true;
        playersAtingidosNoGolpe.Clear();

        hitboxAtiva = hitboxAtaqueNormal;
        danoHitboxAtiva = danoAtaqueNormal;
        knockbackHitboxAtiva = knockbackAtaqueNormal;

        float agora = Time.time;
        tempoAtivarHitbox = agora + inicioHitboxNormal;
        tempoDesativarHitbox = tempoAtivarHitbox + duracaoHitboxNormal;

        if (animator != null && !string.IsNullOrEmpty(triggerAtaqueNormal))
        {
            animator.ResetTrigger(triggerAtaqueNormal);
            animator.SetTrigger(triggerAtaqueNormal);
        }

        rotinaAtaqueNormal = StartCoroutine(FinalizarAtaqueNormalAposTempo(duracaoAtaqueNormal));
    }

    IEnumerator FinalizarAtaqueNormalAposTempo(float duracao)
    {
        yield return new WaitForSeconds(duracao);

        rotinaAtaqueNormal = null;
        if (!estaAtacandoNormal || estaMorto) yield break;

        estaAtacandoNormal = false;
        DesativarHitboxNormal();
        proximoAtaqueNormalDisponivel = Time.time + cooldownAtaqueNormal;
        AtualizarAnimacaoIdle();
    }

    IEnumerator CicloCarregarELancarDoisProjeteis()
    {
        DesativarHitboxNormal();
        AtualizarAnimacaoIdle();

        direcaoOlhar = -1;
        transform.localScale = new Vector3(direcaoOlhar, 1f, 1f);

        estaCarregandoEspecial = true;
        estaExecutandoEspecial = false;
        projeteisJaLancadosNoCiclo = false;

        if (animator != null && !string.IsNullOrEmpty(triggerCarregandoEspecial))
        {
            animator.ResetTrigger(triggerCarregandoEspecial);
            animator.SetTrigger(triggerCarregandoEspecial);
        }

        yield return new WaitForSeconds(Mathf.Max(0.1f, duracaoCarregamentoEspecial));

        if (estaMorto)
        {
            rotinaEspecial = null;
            yield break;
        }

        estaCarregandoEspecial = false;
        estaExecutandoEspecial = true;

        if (animator != null && !string.IsNullOrEmpty(triggerAtaqueEspecial))
        {
            animator.ResetTrigger(triggerAtaqueEspecial);
            animator.SetTrigger(triggerAtaqueEspecial);
        }

        if (!usarAnimationEventParaLancar)
        {
            LancarDoisProjeteisNoEvento();
        }

        yield return new WaitForSeconds(Mathf.Max(0.1f, duracaoAnimacaoLancamento));

        if (!projeteisJaLancadosNoCiclo && !estaMorto)
        {
            LancarDoisProjeteisNoEvento();
        }

        estaExecutandoEspecial = false;
        proximoEspecialDisponivel = Time.time + cooldownEspecialLonge;
        rotinaEspecial = null;
        AtualizarAnimacaoIdle();
    }

    public void LancarDoisProjeteisNoEvento()
    {
        if (estaMorto || projeteisJaLancadosNoCiclo) return;

        if (modeloProjetil == null)
        {
            Debug.LogWarning($"{gameObject.name}: 'Modelo Projetil' não está atribuído no Inspector.");
            return;
        }

        projeteisJaLancadosNoCiclo = true;
        SortearDoisPontosNoChao(out Vector3 alvo1, out Vector3 alvo2);
        LancarProjetilParaPonto(alvo1);
        LancarProjetilParaPonto(alvo2);
    }

    void SortearDoisPontosNoChao(out Vector3 ponto1, out Vector3 ponto2)
    {
        Vector3 origem = transform.position;

        float minX = Mathf.Min(faixaXEsquerdaChao.x, faixaXEsquerdaChao.y);
        float maxX = Mathf.Max(faixaXEsquerdaChao.x, faixaXEsquerdaChao.y);
        if (maxX > -0.2f) maxX = -0.2f;
        if (minX >= maxX) minX = maxX - 3f;

        ponto1 = new Vector3(
            origem.x + Random.Range(minX, maxX),
            origem.y + Random.Range(faixaOffsetYChao.x, faixaOffsetYChao.y),
            origem.z
        );

        ponto2 = ponto1;
        for (int tentativa = 0; tentativa < 15; tentativa++)
        {
            Vector3 candidato = new Vector3(
                origem.x + Random.Range(minX, maxX),
                origem.y + Random.Range(faixaOffsetYChao.x, faixaOffsetYChao.y),
                origem.z
            );

            if (Vector2.Distance(ponto1, candidato) >= distanciaMinimaEntreAlvos)
            {
                ponto2 = candidato;
                break;
            }
        }
    }

    void LancarProjetilParaPonto(Vector3 alvoChao)
    {
        Vector2 tamanhoQuadrado = new Vector2(
            Mathf.Max(0.1f, tamanhoQuadradoDemarcacao.x),
            Mathf.Max(0.1f, tamanhoQuadradoDemarcacao.y)
        );

        GameObject marcador = CriarDemarcacaoNoChao(alvoChao, tamanhoQuadrado);
        Vector3 saida = pontoLancamentoProjeteis != null ? pontoLancamentoProjeteis.position : transform.position;

        GameObject copiaProjetil = Instantiate(modeloProjetil, saida, Quaternion.identity);
        copiaProjetil.SetActive(true);

        ProjetilAreaBoss scriptProjetil = copiaProjetil.GetComponent<ProjetilAreaBoss>();
        if (scriptProjetil == null)
        {
            scriptProjetil = copiaProjetil.AddComponent<ProjetilAreaBoss>();
        }

        if (sincronizarAreaDanoComQuadrado)
        {
            scriptProjetil.raioDanoImpacto = tamanhoQuadrado.x * 0.5f;
            scriptProjetil.alturaFaixaPesPernas = Mathf.Max(0.15f, tamanhoQuadrado.y * 0.65f);
        }

        scriptProjetil.ConfigurarTrajetoria(
            saida,
            alvoChao,
            marcador,
            danoProjetil,
            knockbackProjetil,
            tempoQuedaProjeteis
        );
    }

    GameObject CriarDemarcacaoNoChao(Vector3 posicaoChao, Vector2 tamanhoQuadrado)
    {
        if (modeloDemarcacaoArea != null)
        {
            GameObject marc = Instantiate(modeloDemarcacaoArea, posicaoChao, Quaternion.identity);
            marc.transform.localScale = new Vector3(tamanhoQuadrado.x, tamanhoQuadrado.y, 1f);
            marc.SetActive(true);
            return marc;
        }

        GameObject fallback = new GameObject("DemarcacaoAreaChao");
        fallback.transform.position = posicaoChao;

        SpriteRenderer sr = fallback.AddComponent<SpriteRenderer>();
        Texture2D tex = new Texture2D(32, 32);
        Color corAlerta = new Color(1f, 0.2f, 0.2f, 0.45f);
        Color borda = new Color(1f, 0.85f, 0.1f, 0.85f);

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool ehBorda = x < 2 || x > 29 || y < 2 || y > 29;
                tex.SetPixel(x, y, ehBorda ? borda : corAlerta);
            }
        }
        tex.Apply();

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        fallback.transform.localScale = new Vector3(tamanhoQuadrado.x, tamanhoQuadrado.y, 1f);
        sr.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(posicaoChao.y * multiplicadorOrdemY) - 1, ordemMinima, ordemMaxima);

        return fallback;
    }

    public void ReceberDano(int quantidadeDano, float forcaEmpurrao = 0f, int direcaoEmpurraoX = 0)
    {
        if (estaMorto || quantidadeDano <= 0) return;

        vidaAtual -= quantidadeDano;
        vidaAtual = Mathf.Max(vidaAtual, 0);

        bool bloqueadoPorEspecial = imuneInterrupcaoNoEspecial && (estaCarregandoEspecial || estaExecutandoEspecial);

        if (!bloqueadoPorEspecial)
        {
            estaAtacandoNormal = false;
            DesativarHitboxNormal();

            estaTomandoDano = true;
            tempoFimHitstun = Time.time + duracaoHitstun;

            if (forcaEmpurrao > 0f && duracaoKnockback > 0f)
            {
                int dirX = direcaoEmpurraoX != 0 ? (direcaoEmpurraoX > 0 ? 1 : -1) : -direcaoOlhar;
                velocidadeKnockback = new Vector2(dirX * forcaEmpurrao, 0f);
                tempoFimKnockback = Time.time + duracaoKnockback;
            }

            if (animator != null && !string.IsNullOrEmpty(triggerHurt))
            {
                AtualizarAnimacaoIdle();
                animator.ResetTrigger(triggerHurt);
                animator.SetTrigger(triggerHurt);
            }
        }

        Debug.Log($"{gameObject.name} recebeu {quantidadeDano} de dano! Vida: {vidaAtual}/{vidaMaxima}");

        if (vidaAtual <= 0)
        {
            Morrer();
        }
    }

    void Morrer()
    {
        if (estaMorto) return;

        estaMorto = true;
        estaAtacandoNormal = false;
        estaCarregandoEspecial = false;
        estaExecutandoEspecial = false;
        estaTomandoDano = false;
        velocidadeKnockback = Vector2.zero;

        if (rotinaEspecial != null)
        {
            StopCoroutine(rotinaEspecial);
            rotinaEspecial = null;
        }

        if (rotinaAtaqueNormal != null)
        {
            StopCoroutine(rotinaAtaqueNormal);
            rotinaAtaqueNormal = null;
        }

        DesativarHitboxNormal();
        ConfigurarBloqueioFisicoComPlayer(false);
        AtualizarAnimacaoIdle();

        if (heartObjeto != null && Random.value <= chanceDropHeart)
        {
            GameObject drop = Instantiate(heartObjeto, transform.position + offsetDropHeart, Quaternion.identity);
            drop.SetActive(true);
        }

        Debug.Log($"{gameObject.name} foi derrotado!");
        gameObject.SetActive(false);
    }

    void AtualizarJanelaHitbox()
    {
        if (hitboxAtiva == null) return;

        if (!hitboxAtiva.enabled && tempoAtivarHitbox >= 0f && Time.time >= tempoAtivarHitbox && Time.time < tempoDesativarHitbox)
        {
            playersAtingidosNoGolpe.Clear();
            hitboxAtiva.enabled = true;
        }
        else if (hitboxAtiva.enabled && Time.time >= tempoDesativarHitbox)
        {
            hitboxAtiva.enabled = false;
            hitboxAtiva = null;
            danoHitboxAtiva = 0;
            knockbackHitboxAtiva = 0f;
            tempoAtivarHitbox = -1f;
            tempoDesativarHitbox = -1f;
        }
    }

    internal void ProcessarColisaoHitbox(BoxCollider2D hitboxOrigem, Collider2D outro)
    {
        if (estaMorto || hitboxOrigem == null || outro == null) return;
        if (!hitboxOrigem.enabled || hitboxOrigem != hitboxAtiva) return;
        if (danoHitboxAtiva <= 0) return;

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
            PlayerMovement2D playerMov = alvoPlayer.GetComponent<PlayerMovement2D>();
            if (playerMov == null) playerMov = alvoPlayer.GetComponentInParent<PlayerMovement2D>();
            if (playerMov == null) playerMov = alvoPlayer.GetComponentInChildren<PlayerMovement2D>();

            if (playerMov != null)
            {
                playerMov.ReceberDano(danoHitboxAtiva, knockbackHitboxAtiva, direcaoOlhar);
            }
        }
    }

    void DesativarHitboxNormal()
    {
        if (hitboxAtaqueNormal != null) hitboxAtaqueNormal.enabled = false;

        hitboxAtiva = null;
        danoHitboxAtiva = 0;
        knockbackHitboxAtiva = 0f;
        tempoAtivarHitbox = -1f;
        tempoDesativarHitbox = -1f;
        playersAtingidosNoGolpe.Clear();
    }

    void AtualizarAnimacaoIdle()
    {
        if (animator == null || string.IsNullOrEmpty(paramIdle)) return;

        bool ocupado = estaAtacandoNormal || estaCarregandoEspecial || estaExecutandoEspecial || estaTomandoDano;
        animator.SetBool(paramIdle, !ocupado);
    }
}

public class EncaminhadorHitboxBoss : MonoBehaviour
{
    internal BossFinalBeatEmUp dono;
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