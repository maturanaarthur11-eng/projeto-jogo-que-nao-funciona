using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerMovement2D : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("Profundidade / Ordem de Renderização (Eixo Y)")]
    public bool ordenarPorEixoY = true;
    [Tooltip("Multiplicador para converter posição Y em sortingOrder (ex: -100)")]
    public float multiplicadorOrdemY = -100f;
    public int offsetOrdemBase = 0;

    [Header("Parâmetros do Animator")]
    public string paramIsWalk = "isWalk";
    [Tooltip("Bool no Animator que puxa o personagem de volta para o estado parado/idle")]
    public string paramIdle = "idle";
    [Tooltip("Deixe marcado se o seu Animator tiver o parâmetro Bool 'idle' (ou 'parada')")]
    public bool usarParametroIdle = true;

    [Header("Vida do Player")]
    public int vidaMaxima = 100;
    [SerializeField] private int vidaAtual;
    public BarraDeVidaSlider barraDeVida;

    [Header("Animação de Levar Dano e Empurrão")]
    public string triggerLevarDano = "isDano";
    public float duracaoHitstun = 0.25f;
    public float duracaoKnockback = 0.15f;

    [Header("Tela de Derrota e Efeito Preto e Branco")]
    [Tooltip("Opcional: se deixar vazio, o código cria automaticamente a tela com 'VOCÊ PERDEU!' e o botão JOGAR NOVAMENTE")]
    public GameObject painelDerrota;
    public Text textoDerrota;
    public Button botaoJogarNovamente;
    [Tooltip("Duração em segundos do fade-in lento da tela de morte e do preto e branco")]
    public float duracaoFadeDerrota = 1.6f;
    [Range(0f, 1f)] public float opacidadeMaximaFundo = 0.55f;
    public bool aplicarPretoEBrancoNaMorte = true;

    [Header("Hitboxes dos Ataques (Is Trigger)")]
    public BoxCollider2D hitboxSoco1;
    public BoxCollider2D hitboxSoco2;
    public BoxCollider2D hitboxChute;
    public BoxCollider2D hitboxCabecada;

    [Header("Dano e Empurrão Específicos")]
    public int danoSoco1 = 15;
    public float knockbackSoco1 = 3f;

    public int danoSoco2 = 20;
    public float knockbackSoco2 = 4.5f;

    public int danoChute = 30;
    public float knockbackChute = 7.5f;

    public int danoCabecada = 100;
    public float knockbackCabecada = 10f;
    [Tooltip("Se marcado, a cabeçada sempre zera a vida do inimigo quando acerta")]
    public bool cabecadaMataNaHora = true;

    [Header("Corrida + Cabeçada (Tecla K)")]
    public KeyCode teclaCorridaCabecada = KeyCode.K;
    public string triggerCorridaCabecada = "isCorridaCabecada";
    public string triggerCabecada = "isCabecada";
    public float velocidadeCorrida = 11f;
    public float distanciaMaximaCorrida = 5f;
    public float distanciaDeteccaoInimigo = 2.4f;
    public float margemYDeteccao = 1.8f;
    public float duracaoCabecada = 0.35f;
    public float inicioHitboxCabecada = 0f;
    public float duracaoHitboxCabecada = 0.25f;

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
    private SpriteRenderer spriteRenderer;

    private Vector2 movement;
    private bool facingRight = true;
    private bool estaMorto = false;

    private bool estaTomandoDano = false;
    private float tempoFimHitstun = 0f;
    private float tempoFimKnockback = 0f;
    private Vector2 velocidadeKnockback = Vector2.zero;

    private bool estaCorrendoParaCabecada = false;
    private bool executandoCabecada = false;
    private Vector2 posicaoInicialCorrida;
    private int direcaoOlharAtual = 1;
    private float tempoFimCabecada = 0f;

    private bool estaAtacando = false;
    private float tempoFimAtaque = 0f;
    private float limiteJanelaCombo = 0f;

    private int etapaCombo = 0;
    private bool proximoGolpeNaFila = false;

    private BoxCollider2D hitboxAtual;
    private int danoHitboxAtual = 0;
    private float knockbackHitboxAtual = 0f;
    private bool golpeAtualEhCabecada = false;
    private float tempoAtivarHitbox = -1f;
    private float tempoDesativarHitbox = -1f;
    private readonly HashSet<InimigoBeatEmUp> inimigosAtingidosNoGolpe = new HashSet<InimigoBeatEmUp>();
    private readonly HashSet<BossFinalBeatEmUp> bossesAtingidosNoGolpe = new HashSet<BossFinalBeatEmUp>();

    private CanvasGroup canvasGroupDerrota;
    private Image imagemFundoDerrota;
    private EfeitoPretoEBrancoCamera efeitoCameraPB;
    private Coroutine rotinaFadeMorte;

    void Start()
    {
        Time.timeScale = 1f;
        vidaAtual = vidaMaxima;
        direcaoOlharAtual = facingRight ? 1 : -1;

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        if (barraDeVida != null)
        {
            barraDeVida.DefinirValorImediato(vidaAtual, vidaMaxima);
        }

        ConfigurarBotaoReiniciar(botaoJogarNovamente);

        if (painelDerrota != null)
        {
            painelDerrota.SetActive(false);
        }

        RegistrarListenerHitbox(hitboxSoco1);
        RegistrarListenerHitbox(hitboxSoco2);
        RegistrarListenerHitbox(hitboxChute);
        RegistrarListenerHitbox(hitboxCabecada);

        DesativarTodasHitboxes();
        IgnorarColisaoFisicaComInimigos();
        AtualizarEstadosAnimacao(false);
        AtualizarOrdemRenderizacaoPorY();
    }

    public void IgnorarColisaoFisicaComInimigos()
    {
        Collider2D[] meusColliders = GetComponentsInChildren<Collider2D>(true);
        InimigoBeatEmUp[] inimigos = FindObjectsByType<InimigoBeatEmUp>(FindObjectsSortMode.None);

        foreach (Collider2D meuCol in meusColliders)
        {
            if (meuCol == null || meuCol.isTrigger) continue;

            foreach (InimigoBeatEmUp inimigo in inimigos)
            {
                if (inimigo == null) continue;

                Collider2D[] collidersInimigo = inimigo.GetComponentsInChildren<Collider2D>(true);
                foreach (Collider2D colInimigo in collidersInimigo)
                {
                    if (colInimigo == null || colInimigo.isTrigger) continue;
                    Physics2D.IgnoreCollision(meuCol, colInimigo, true);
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

        spriteRenderer.sortingOrder = Mathf.RoundToInt(transform.position.y * multiplicadorOrdemY) + offsetOrdemBase;
    }

    void RegistrarListenerHitbox(BoxCollider2D hitbox)
    {
        if (hitbox == null) return;

        hitbox.isTrigger = true;
        EncaminhadorHitboxPlayer encaminhador = hitbox.GetComponent<EncaminhadorHitboxPlayer>();
        if (encaminhador == null)
        {
            encaminhador = hitbox.gameObject.AddComponent<EncaminhadorHitboxPlayer>();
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

        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        AtualizarJanelaHitbox();

        if (estaCorrendoParaCabecada)
        {
            float distanciaPercorrida = Vector2.Distance(posicaoInicialCorrida, transform.position);

            if (EncontrouInimigoNaFrente())
            {
                IniciarCabecada();
            }
            else if (distanciaPercorrida >= distanciaMaximaCorrida)
            {
                CancelarCorridaCabecada();
            }
        }
        else if (executandoCabecada && Time.time >= tempoFimCabecada)
        {
            FinalizarCabecadaParaIdle();
        }
        else if (estaAtacando && !executandoCabecada && Time.time >= tempoFimAtaque)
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

        if (!estaAtacando && etapaCombo > 0 && Time.time > limiteJanelaCombo)
        {
            ResetarCombo();
        }

        if (!estaTomandoDano && !estaCorrendoParaCabecada && !executandoCabecada && Input.GetKeyDown(teclaCorridaCabecada))
        {
            IniciarCorridaCabecada();
        }

        if (!estaTomandoDano && !estaCorrendoParaCabecada && !executandoCabecada && Input.GetKeyDown(KeyCode.J))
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

        bool isWalking = !estaAtacando && !estaTomandoDano && !estaCorrendoParaCabecada && !executandoCabecada && movement.magnitude > 0;
        AtualizarEstadosAnimacao(isWalking);

        if (!estaAtacando && !estaTomandoDano && !estaCorrendoParaCabecada && !executandoCabecada)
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

    void AtualizarEstadosAnimacao(bool isWalking)
    {
        if (animator == null) return;

        bool estaOcupadoEmAcao = estaAtacando || estaCorrendoParaCabecada || executandoCabecada || estaTomandoDano;
        bool isIdle = !estaOcupadoEmAcao && !isWalking;

        if (!string.IsNullOrEmpty(paramIsWalk))
        {
            animator.SetBool(paramIsWalk, isWalking);
        }

        if (usarParametroIdle && !string.IsNullOrEmpty(paramIdle))
        {
            animator.SetBool(paramIdle, isIdle);
        }
    }

    void IniciarCorridaCabecada()
    {
        DesativarTodasHitboxes();
        ResetarCombo();

        estaAtacando = true;
        estaCorrendoParaCabecada = true;
        executandoCabecada = false;
        golpeAtualEhCabecada = false;
        posicaoInicialCorrida = transform.position;
        direcaoOlharAtual = facingRight ? 1 : -1;

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(paramIsWalk)) animator.SetBool(paramIsWalk, false);
            if (usarParametroIdle && !string.IsNullOrEmpty(paramIdle)) animator.SetBool(paramIdle, false);
            if (!string.IsNullOrEmpty(triggerCabecada)) animator.ResetTrigger(triggerCabecada);
            if (!string.IsNullOrEmpty(triggerCorridaCabecada)) animator.SetTrigger(triggerCorridaCabecada);
        }
    }

    bool EncontrouInimigoNaFrente()
    {
        InimigoBeatEmUp[] inimigos = FindObjectsByType<InimigoBeatEmUp>(FindObjectsSortMode.None);

        foreach (InimigoBeatEmUp inimigo in inimigos)
        {
            if (inimigo == null || !inimigo.gameObject.activeInHierarchy) continue;

            float deltaX = (inimigo.transform.position.x - transform.position.x) * direcaoOlharAtual;
            float deltaY = Mathf.Abs(inimigo.transform.position.y - transform.position.y);

            if (deltaX >= -0.8f && deltaX <= distanciaDeteccaoInimigo && deltaY <= margemYDeteccao)
            {
                return true;
            }
        }

        BossFinalBeatEmUp[] bosses = FindObjectsByType<BossFinalBeatEmUp>(FindObjectsSortMode.None);
        foreach (BossFinalBeatEmUp boss in bosses)
        {
            if (boss == null || !boss.gameObject.activeInHierarchy) continue;

            float deltaX = (boss.transform.position.x - transform.position.x) * direcaoOlharAtual;
            float deltaY = Mathf.Abs(boss.transform.position.y - transform.position.y);

            if (deltaX >= -0.8f && deltaX <= distanciaDeteccaoInimigo && deltaY <= margemYDeteccao)
            {
                return true;
            }
        }

        return false;
    }

    void IniciarCabecada()
    {
        estaCorrendoParaCabecada = false;
        executandoCabecada = true;
        estaAtacando = true;
        golpeAtualEhCabecada = true;
        inimigosAtingidosNoGolpe.Clear();
        bossesAtingidosNoGolpe.Clear();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        hitboxAtual = hitboxCabecada;
        danoHitboxAtual = danoCabecada;
        knockbackHitboxAtual = knockbackCabecada;

        if (hitboxAtual == null)
        {
            Debug.LogWarning("Hitbox da cabeçada não está atribuída no PlayerMovement2D.");
        }

        float agora = Time.time;
        tempoFimCabecada = agora + duracaoCabecada;
        tempoAtivarHitbox = agora + inicioHitboxCabecada;
        tempoDesativarHitbox = tempoAtivarHitbox + duracaoHitboxCabecada;

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(paramIsWalk)) animator.SetBool(paramIsWalk, false);
            if (usarParametroIdle && !string.IsNullOrEmpty(paramIdle)) animator.SetBool(paramIdle, false);
            if (!string.IsNullOrEmpty(triggerCorridaCabecada)) animator.ResetTrigger(triggerCorridaCabecada);
            if (!string.IsNullOrEmpty(triggerCabecada)) animator.SetTrigger(triggerCabecada);
        }
    }

    void CancelarCorridaCabecada()
    {
        estaCorrendoParaCabecada = false;
        executandoCabecada = false;
        estaAtacando = false;
        golpeAtualEhCabecada = false;
        DesativarTodasHitboxes();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(triggerCorridaCabecada)) animator.ResetTrigger(triggerCorridaCabecada);
            if (!string.IsNullOrEmpty(triggerCabecada)) animator.ResetTrigger(triggerCabecada);
        }

        AtualizarEstadosAnimacao(false);
    }

    void FinalizarCabecadaParaIdle()
    {
        executandoCabecada = false;
        estaAtacando = false;
        golpeAtualEhCabecada = false;
        DesativarTodasHitboxes();

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(triggerCabecada)) animator.ResetTrigger(triggerCabecada);
        }

        AtualizarEstadosAnimacao(false);
    }

    public void CurarPorcentagem(float porcentagem)
    {
        if (estaMorto || porcentagem <= 0f || vidaMaxima <= 0) return;

        int quantidadeCura = Mathf.Max(1, Mathf.RoundToInt(vidaMaxima * porcentagem));
        vidaAtual = Mathf.Min(vidaAtual + quantidadeCura, vidaMaxima);

        if (barraDeVida != null)
        {
            barraDeVida.AtualizarPorcentagemVida(vidaAtual, vidaMaxima);
        }

        float porcentagemAtual = vidaMaxima > 0 ? ((float)vidaAtual / vidaMaxima) * 100f : 0f;
        Debug.Log($"Player curou {quantidadeCura} de vida ({porcentagem * 100f:0.#}%)! Vida atual: {vidaAtual}/{vidaMaxima} ({porcentagemAtual:0.#}%)");
    }

    public void ReceberDano(int quantidadeDano, float forcaEmpurrao = 0f, int direcaoEmpurraoX = 0)
    {
        if (estaMorto || quantidadeDano <= 0) return;

        vidaAtual -= quantidadeDano;
        vidaAtual = Mathf.Max(vidaAtual, 0);

        estaAtacando = false;
        estaCorrendoParaCabecada = false;
        executandoCabecada = false;
        golpeAtualEhCabecada = false;
        proximoGolpeNaFila = false;
        etapaCombo = 0;
        DesativarTodasHitboxes();

        estaTomandoDano = true;
        tempoFimHitstun = Time.time + duracaoHitstun;

        if (forcaEmpurrao > 0f)
        {
            int dirX = direcaoEmpurraoX != 0 ? (direcaoEmpurraoX > 0 ? 1 : -1) : (facingRight ? -1 : 1);
            velocidadeKnockback = new Vector2(dirX * forcaEmpurrao, 0f);
            tempoFimKnockback = Time.time + duracaoKnockback;
        }

        if (animator != null)
        {
            if (!string.IsNullOrEmpty(paramIsWalk)) animator.SetBool(paramIsWalk, false);
            if (usarParametroIdle && !string.IsNullOrEmpty(paramIdle)) animator.SetBool(paramIdle, false);
            if (!string.IsNullOrEmpty(triggerCorridaCabecada)) animator.ResetTrigger(triggerCorridaCabecada);
            if (!string.IsNullOrEmpty(triggerCabecada)) animator.ResetTrigger(triggerCabecada);
            if (!string.IsNullOrEmpty(triggerLevarDano))
            {
                animator.ResetTrigger(triggerLevarDano);
                animator.SetTrigger(triggerLevarDano);
            }
        }

        float porcentagemRestante = vidaMaxima > 0 ? ((float)vidaAtual / vidaMaxima) * 100f : 0f;
        Debug.Log($"Player recebeu {quantidadeDano} de dano! Vida restante: {vidaAtual}/{vidaMaxima} ({porcentagemRestante:0.#}%)");

        if (barraDeVida != null)
        {
            barraDeVida.AtualizarPorcentagemVida(vidaAtual, vidaMaxima);
        }

        if (vidaAtual <= 0)
        {
            Morrer();
        }
    }

    void Morrer()
    {
        if (estaMorto) return;

        estaMorto = true;
        estaAtacando = false;
        estaCorrendoParaCabecada = false;
        executandoCabecada = false;
        golpeAtualEhCabecada = false;
        estaTomandoDano = false;
        velocidadeKnockback = Vector2.zero;
        movement = Vector2.zero;
        DesativarTodasHitboxes();

        if (barraDeVida != null)
        {
            barraDeVida.DefinirValorImediato(0f, vidaMaxima);
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        AtualizarEstadosAnimacao(false);

        GarantirEventSystem();
        PrepararEfeitoPretoEBranco();
        MostrarTelaDerrotaComFade();
        Time.timeScale = 0f;
    }

    void PrepararEfeitoPretoEBranco()
    {
        if (!aplicarPretoEBrancoNaMorte) return;

        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null) return;

        efeitoCameraPB = cam.GetComponent<EfeitoPretoEBrancoCamera>();
        if (efeitoCameraPB == null)
        {
            efeitoCameraPB = cam.gameObject.AddComponent<EfeitoPretoEBrancoCamera>();
        }
        efeitoCameraPB.intensidade = 0f;
        efeitoCameraPB.enabled = true;
    }

    void GarantirEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();
        }
    }

    void ConfigurarBotaoReiniciar(Button botao)
    {
        if (botao == null) return;

        botao.onClick.RemoveListener(ReiniciarFase);
        botao.onClick.AddListener(ReiniciarFase);
    }

    public void ReiniciarFase()
    {
        if (efeitoCameraPB != null)
        {
            efeitoCameraPB.intensidade = 0f;
            efeitoCameraPB.enabled = false;
        }

        Time.timeScale = 1f;
        Scene cenaAtual = SceneManager.GetActiveScene();
        SceneManager.LoadScene(cenaAtual.buildIndex);
    }

    void MostrarTelaDerrotaComFade()
    {
        if (painelDerrota == null)
        {
            CriarTelaDerrotaAutomatica();
        }

        painelDerrota.SetActive(true);
        if (textoDerrota != null)
        {
            textoDerrota.text = "VOCÊ PERDEU!";
        }
        if (botaoJogarNovamente == null)
        {
            botaoJogarNovamente = painelDerrota.GetComponentInChildren<Button>(true);
        }
        ConfigurarBotaoReiniciar(botaoJogarNovamente);

        if (canvasGroupDerrota == null)
        {
            canvasGroupDerrota = painelDerrota.GetComponent<CanvasGroup>();
            if (canvasGroupDerrota == null)
            {
                canvasGroupDerrota = painelDerrota.AddComponent<CanvasGroup>();
            }
        }

        canvasGroupDerrota.alpha = 0f;
        canvasGroupDerrota.interactable = true;
        canvasGroupDerrota.blocksRaycasts = true;

        if (imagemFundoDerrota != null)
        {
            Color cor = imagemFundoDerrota.color;
            cor.a = 0f;
            imagemFundoDerrota.color = cor;
        }

        if (rotinaFadeMorte != null)
        {
            StopCoroutine(rotinaFadeMorte);
        }
        rotinaFadeMorte = StartCoroutine(AnimarFadeMorte());
    }

    IEnumerator AnimarFadeMorte()
    {
        float tempo = 0f;
        float duracao = Mathf.Max(0.1f, duracaoFadeDerrota);

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);

            if (canvasGroupDerrota != null)
            {
                canvasGroupDerrota.alpha = t;
            }

            if (imagemFundoDerrota != null)
            {
                Color corFundo = imagemFundoDerrota.color;
                corFundo.a = Mathf.Lerp(0f, opacidadeMaximaFundo, t);
                imagemFundoDerrota.color = corFundo;
            }

            if (efeitoCameraPB != null)
            {
                efeitoCameraPB.intensidade = t;
            }

            yield return null;
        }

        if (canvasGroupDerrota != null)
        {
            canvasGroupDerrota.alpha = 1f;
        }

        if (imagemFundoDerrota != null)
        {
            Color corFinal = imagemFundoDerrota.color;
            corFinal.a = opacidadeMaximaFundo;
            imagemFundoDerrota.color = corFinal;
        }

        if (efeitoCameraPB != null)
        {
            efeitoCameraPB.intensidade = 1f;
        }
    }

    void CriarTelaDerrotaAutomatica()
    {
        GameObject canvasObj = new GameObject("TelaDerrotaCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();
        canvasGroupDerrota = canvasObj.AddComponent<CanvasGroup>();
        canvasGroupDerrota.alpha = 0f;

        GameObject fundoObj = new GameObject("FundoEscuroTransparente");
        fundoObj.transform.SetParent(canvasObj.transform, false);
        imagemFundoDerrota = fundoObj.AddComponent<Image>();
        imagemFundoDerrota.color = new Color(0f, 0f, 0f, 0f);

        RectTransform fundoRect = fundoObj.GetComponent<RectTransform>();
        fundoRect.anchorMin = Vector2.zero;
        fundoRect.anchorMax = Vector2.one;
        fundoRect.offsetMin = Vector2.zero;
        fundoRect.offsetMax = Vector2.zero;

        GameObject textoObj = new GameObject("TextoVocePerdeu");
        textoObj.transform.SetParent(fundoObj.transform, false);
        Text uiText = textoObj.AddComponent<Text>();
        uiText.text = "VOCÊ PERDEU!";
        uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiText.fontSize = 64;
        uiText.fontStyle = FontStyle.Bold;
        uiText.color = Color.white;
        uiText.alignment = TextAnchor.MiddleCenter;

        RectTransform textoRect = textoObj.GetComponent<RectTransform>();
        textoRect.anchorMin = new Vector2(0.1f, 0.52f);
        textoRect.anchorMax = new Vector2(0.9f, 0.78f);
        textoRect.offsetMin = Vector2.zero;
        textoRect.offsetMax = Vector2.zero;

        GameObject botaoObj = new GameObject("BotaoJogarNovamente");
        botaoObj.transform.SetParent(fundoObj.transform, false);

        Image botaoImg = botaoObj.AddComponent<Image>();
        botaoImg.color = new Color(0.85f, 0.15f, 0.15f, 1f);

        Button botaoComp = botaoObj.AddComponent<Button>();
        ColorBlock cores = botaoComp.colors;
        cores.normalColor = new Color(0.85f, 0.15f, 0.15f, 1f);
        cores.highlightedColor = new Color(1f, 0.25f, 0.25f, 1f);
        cores.pressedColor = new Color(0.6f, 0.08f, 0.08f, 1f);
        cores.selectedColor = new Color(1f, 0.25f, 0.25f, 1f);
        botaoComp.colors = cores;

        RectTransform botaoRect = botaoObj.GetComponent<RectTransform>();
        botaoRect.anchorMin = new Vector2(0.32f, 0.30f);
        botaoRect.anchorMax = new Vector2(0.68f, 0.44f);
        botaoRect.offsetMin = Vector2.zero;
        botaoRect.offsetMax = Vector2.zero;

        GameObject textoBotaoObj = new GameObject("TextoBotao");
        textoBotaoObj.transform.SetParent(botaoObj.transform, false);
        Text textoBotao = textoBotaoObj.AddComponent<Text>();
        textoBotao.text = "JOGAR NOVAMENTE";
        textoBotao.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoBotao.fontSize = 30;
        textoBotao.fontStyle = FontStyle.Bold;
        textoBotao.color = Color.white;
        textoBotao.alignment = TextAnchor.MiddleCenter;

        RectTransform textoBotaoRect = textoBotaoObj.GetComponent<RectTransform>();
        textoBotaoRect.anchorMin = Vector2.zero;
        textoBotaoRect.anchorMax = Vector2.one;
        textoBotaoRect.offsetMin = Vector2.zero;
        textoBotaoRect.offsetMax = Vector2.zero;

        ConfigurarBotaoReiniciar(botaoComp);

        painelDerrota = canvasObj;
        textoDerrota = uiText;
        botaoJogarNovamente = botaoComp;
    }

    void AtualizarJanelaHitbox()
    {
        if (hitboxAtual == null) return;

        if (!hitboxAtual.enabled && tempoAtivarHitbox >= 0f && Time.time >= tempoAtivarHitbox && Time.time < tempoDesativarHitbox)
        {
            inimigosAtingidosNoGolpe.Clear();
            bossesAtingidosNoGolpe.Clear();
            hitboxAtual.enabled = true;
        }
        else if (hitboxAtual.enabled && Time.time >= tempoDesativarHitbox)
        {
            hitboxAtual.enabled = false;
            hitboxAtual = null;
            danoHitboxAtual = 0;
            knockbackHitboxAtual = 0f;
            golpeAtualEhCabecada = false;
        }
    }

    internal void ProcessarColisaoHitbox(BoxCollider2D hitboxOrigem, Collider2D outro)
    {
        if (estaMorto || estaTomandoDano || estaCorrendoParaCabecada || hitboxOrigem == null || outro == null) return;
        if (!hitboxOrigem.enabled || hitboxOrigem != hitboxAtual) return;
        if (danoHitboxAtual <= 0) return;

        InimigoBeatEmUp inimigo = outro.GetComponent<InimigoBeatEmUp>();
        if (inimigo == null)
        {
            inimigo = outro.GetComponentInParent<InimigoBeatEmUp>();
        }

        if (inimigo != null && !inimigosAtingidosNoGolpe.Contains(inimigo))
        {
            inimigosAtingidosNoGolpe.Add(inimigo);
            int dirX = facingRight ? 1 : -1;
            int danoFinal = (golpeAtualEhCabecada && cabecadaMataNaHora) ? inimigo.vidaMaxima : danoHitboxAtual;
            inimigo.ReceberDano(danoFinal, knockbackHitboxAtual, dirX);

            if (golpeAtualEhCabecada && cabecadaMataNaHora)
            {
                FinalizarCabecadaParaIdle();
            }
            return;
        }

        BossFinalBeatEmUp boss = outro.GetComponent<BossFinalBeatEmUp>();
        if (boss == null)
        {
            boss = outro.GetComponentInParent<BossFinalBeatEmUp>();
        }
        if (boss == null)
        {
            boss = outro.GetComponentInChildren<BossFinalBeatEmUp>();
        }

        if (boss != null && !bossesAtingidosNoGolpe.Contains(boss))
        {
            bossesAtingidosNoGolpe.Add(boss);
            int dirX = facingRight ? 1 : -1;
            boss.ReceberDano(danoHitboxAtual, knockbackHitboxAtual, dirX);

            if (golpeAtualEhCabecada && cabecadaMataNaHora)
            {
                FinalizarCabecadaParaIdle();
            }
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
        golpeAtualEhCabecada = false;
        etapaCombo = etapa;
        proximoGolpeNaFila = false;
        inimigosAtingidosNoGolpe.Clear();
        bossesAtingidosNoGolpe.Clear();

        string triggerAtivo = "isSoco";
        float duracao = duracaoSoco1;
        float atraso = inicioHitboxSoco1;
        float duracaoHitbox = duracaoHitboxSoco1;
        hitboxAtual = hitboxSoco1;
        danoHitboxAtual = danoSoco1;
        knockbackHitboxAtual = knockbackSoco1;

        if (etapa == 2)
        {
            triggerAtivo = "isSoco2";
            duracao = duracaoSoco2;
            atraso = inicioHitboxSoco2;
            duracaoHitbox = duracaoHitboxSoco2;
            hitboxAtual = hitboxSoco2;
            danoHitboxAtual = danoSoco2;
            knockbackHitboxAtual = knockbackSoco2;
        }
        else if (etapa == 3)
        {
            triggerAtivo = "isChute";
            duracao = duracaoChute;
            atraso = inicioHitboxChute;
            duracaoHitbox = duracaoHitboxChute;
            hitboxAtual = hitboxChute;
            danoHitboxAtual = danoChute;
            knockbackHitboxAtual = knockbackChute;
        }

        float agora = Time.time;
        tempoFimAtaque = agora + duracao;
        tempoAtivarHitbox = agora + atraso;
        tempoDesativarHitbox = tempoAtivarHitbox + duracaoHitbox;

        if (animator != null)
        {
            if (usarParametroIdle && !string.IsNullOrEmpty(paramIdle)) animator.SetBool(paramIdle, false);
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
        if (hitboxCabecada != null) hitboxCabecada.enabled = false;

        hitboxAtual = null;
        danoHitboxAtual = 0;
        knockbackHitboxAtual = 0f;
        golpeAtualEhCabecada = false;
        tempoAtivarHitbox = -1f;
        tempoDesativarHitbox = -1f;
        inimigosAtingidosNoGolpe.Clear();
        bossesAtingidosNoGolpe.Clear();
    }

    void ResetarCombo()
    {
        etapaCombo = 0;
        proximoGolpeNaFila = false;
        DesativarTodasHitboxes();
    }

    void FixedUpdate()
    {
        if (estaMorto || rb == null) return;

        if (velocidadeKnockback.sqrMagnitude > 0.001f)
        {
            rb.linearVelocity = velocidadeKnockback;
            return;
        }

        if (estaCorrendoParaCabecada)
        {
            rb.linearVelocity = new Vector2(direcaoOlharAtual * velocidadeCorrida, 0f);
            return;
        }

        Vector2 direcao = (estaAtacando || estaTomandoDano || executandoCabecada) ? Vector2.zero : movement.normalized;
        rb.linearVelocity = direcao * moveSpeed;
    }

    void Flip()
    {
        facingRight = !facingRight;
        direcaoOlharAtual = facingRight ? 1 : -1;

        Vector3 scale = transform.localScale;
        scale.x *= -1;

        transform.localScale = scale;
    }
}

public class EfeitoPretoEBrancoCamera : MonoBehaviour
{
    [Range(0f, 1f)] public float intensidade = 1f;
    private Material materialPB;

    private static readonly string ShaderPBFonte = @"
Shader ""Hidden/EfeitoPretoEBrancoSimples""
{
    Properties
    {
        _MainTex (""Texture"", 2D) = ""white"" {}
        _Intensidade (""Intensidade"", Range(0, 1)) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include ""UnityCG.cginc""

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float _Intensidade;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                float cinza = dot(col.rgb, float3(0.299, 0.587, 0.114));
                fixed3 pb = float3(cinza, cinza, cinza);
                col.rgb = lerp(col.rgb, pb, _Intensidade);
                return col;
            }
            ENDCG
        }
    }
}";

    private void Awake()
    {
        Shader shader = Shader.Find("Hidden/EfeitoPretoEBrancoSimples");
        if (shader == null)
        {
            Material tempMat = new Material(Shader.Find("Sprites/Default"));
            shader = tempMat.shader;
        }

        Shader compilado = ShaderUtilOrFallback();
        materialPB = new Material(compilado);
    }

    private Shader ShaderUtilOrFallback()
    {
        Shader blitShader = Shader.Find("Hidden/BlitCopy");
        return blitShader != null ? blitShader : Shader.Find("Sprites/Default");
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (intensidade <= 0.001f || materialPB == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Graphics.Blit(source, destination, materialPB);
    }

    private void OnDestroy()
    {
        if (materialPB != null)
        {
            Destroy(materialPB);
        }
    }
}

public class EncaminhadorHitboxPlayer : MonoBehaviour
{
    internal PlayerMovement2D dono;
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