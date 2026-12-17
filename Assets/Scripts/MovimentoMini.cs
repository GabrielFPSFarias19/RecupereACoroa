using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
public class MovimentoMini : MonoBehaviour
{
    [Header("1. Controles (Escolha os Botões)")]
    public KeyCode botaoPular = KeyCode.Space;
    public KeyCode botaoCorrer = KeyCode.LeftControl;
    public KeyCode botaoAssobiar = KeyCode.E;

    [Header("2. Velocidades de Movimento")]
    public float velocidade = 1.0f;
    public float velocidadeCorrer = 3.0f;
    public float velocidadeAtual = 1.0f;

    [Header("3. Pulo, Gravidade e Planagem")]
    public float forcaPulo = 3.0f;
    public float gravidade = 10f;
    [Tooltip("Velocidade máxima de queda ao planar (quanto menor, mais devagar cai).")]
    public float velocidadeQuedaPlanando = 1.5f;
    [Tooltip("Tempo de tolerância (em segundos) para pular logo após sair de uma beirada.")]
    public float coyoteTime = 0.1f;

    [Header("4. Referências da Cena (Obrigatório)")]
    public Transform[] elementosPlayer;
    public Transform sombraTransform;
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public Animator balaoAnimator;

    [Header("5. Andares e Altura de Transição")]
    [Tooltip("Altura mínima para permanecer no Floor_1. Abaixo deste valor, muda para Floor_0.")]
    public float alturaAndarSuperior = 1.0f;
    public int floorTerreo = 0;
    public int sortingOrderTerreo = 10;
    public int floorSuperior = 1;
    public int sortingOrderSuperior = 20;

    [Header("6. Stamina (Corrida e Planagem)")]
    public Image barraStaminaFill;
    public float staminaMaxima = 100f;
    public float custoCorrerPorSegundo = 25f;
    public float custoPlanarPorSegundo = 20f;
    public float regeneracaoPorSegundo = 30f;
    [Tooltip("Tempo de espera após parar de gastar stamina para começar a encher.")]
    public float atrasoRegeneracao = 0.8f;
    [Tooltip("Quantidade mínima para sair do estado de exaustão quando zerar.")]
    public float staminaMinimaParaRecuperar = 25f;
    public bool regenerarApenasNoChao = false;
    public Color corNormal = new Color(0.2f, 0.85f, 0.3f);
    public Color corExausto = new Color(0.9f, 0.25f, 0.2f);

    [Header("7. Furtividade e Som (Stealth)")]
    public LayerMask layerGuardas;
    public float raioSomCorrer = 3.5f;
    [Tooltip("Multiplicador do raio do assobio em relação ao som da corrida (2 = dobro).")]
    public float multiplicadorSomAssobio = 2f;
    public float intervaloSomCorrer = 0.35f;
    public float cooldownAssobio = 1.5f;

    [Header("8. Estados Especiais e Itens")]
    [Tooltip("Tempo (em segundos) que a variável e animação Assobiando ficam ativas.")]
    public float duracaoAssobio = 0.4f;
    [Tooltip("Indica se o player já pegou a coroa (pode marcar no Inspector para testar).")]
    public bool temCoroa = false;
    [Tooltip("Opcional: se ficar vazio, salva automaticamente o Controller inicial do Mini.")]
    public RuntimeAnimatorController controllerSemCoroa;
    [Tooltip("Animator Override Controller com os clipes do personagem usando a coroa.")]
    public AnimatorOverrideController controllerComCoroa;

    [Header("9. Áudio (Passos e Assovio)")]
    public AudioSource audioPassos;
    public AudioSource audioAssobio;
    [Tooltip("Você pode colocar 1 ou vários clipes de passo para variar o som.")]
    public AudioClip[] sonsPassos;
    public AudioClip somAssobio;
    [Range(0f, 1f)] public float volumePassoAndar = 0.35f;
    [Range(0f, 1f)] public float volumePassoCorrer = 0.85f;
    [Range(0f, 1f)] public float volumeAssobio = 1f;
    public float intervaloPassoAndar = 0.45f;
    public float intervaloPassoCorrer = 0.25f;
    public float variacaoPitchMin = 0.9f;
    public float variacaoPitchMax = 1.1f;

    private float timerPassoAudio = 0f;

    public bool Assobiando => timerAssobio > 0f;
    public bool TemCoroa => temCoroa;

    private float timerAssobio = 0f;
    private bool? ultimoEstadoCoroa = null;

    private float timerSomCorrer = 0f;
    private float timerCooldownAssobio = 0f;
    private float ultimoRaioVisualizado = 0f;
    private float timerGizmoSom = 0f;
    private Vector3 posicaoInicialFase;
    private float alturaInicialFase;
    private int andarInicialFase;

    // Variáveis públicas para escadas, andares e guardas consultarem
    public float ZHeight { get; private set; } = 0f;
    public float CurrentGroundHeight { get; set; } = 0f;
    public int CurrentFloor { get; private set; } = -1;
    public bool Pisando { get; private set; } = true;
    public bool Planando { get; private set; } = false;
    public bool Correndo { get; private set; } = false;
    public bool NaEscada { get; set; } = false;
    public bool NoAndarSuperior => plataformasAtivas > 0;
    public float StaminaAtual => staminaAtual;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private float zVelocity = 0f;
    private float coyoteCounter = 0f;
    private bool pulouCorrendo = false;
    private int plataformasAtivas = 0;

    private float staminaAtual;
    private float temporizadorRegeneracao = 0f;
    private bool exausto = false;

    private Vector3 initialShadowScale;
    private Vector3 initialShadowOffset;
    private SpriteRenderer sombraRenderer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        staminaAtual = staminaMaxima;

        if (sombraTransform != null)
        {
            initialShadowScale = sombraTransform.localScale;
            initialShadowOffset = sombraTransform.localPosition;
            sombraRenderer = sombraTransform.GetComponent<SpriteRenderer>();
        }
    }

    void Start()
    {
        if (elementosPlayer.Length == 0)
            Debug.LogError("ERRO: Arraste os objetos filhos com sprites para o campo elementosPlayer no Inspector!");

    if (animator != null && controllerSemCoroa == null)
    {
        controllerSemCoroa = animator.runtimeAnimatorController;
    }
    AtualizarControllerCoroa(true);
        AtualizarAndarPorAltura();
        posicaoInicialFase = transform.position;
        alturaInicialFase = CurrentGroundHeight;
        andarInicialFase = CurrentFloor;
        AtualizarUIStamina();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        ReadInputs();
        HandleJumpAndGlide();
        HandleStamina();
        ApplyVerticalPhysics();
        AtualizarAndarPorAltura();
        UpdateVisuals();
        UpdateAnimations();
        HandleStealthSound();
        HandleFootstepAudio();
    }

    void FixedUpdate()
    {
        bool usandoVelocidadeCorrida = Pisando ? Correndo : pulouCorrendo;
        velocidadeAtual = usandoVelocidadeCorrida ? velocidadeCorrer : velocidade;

        rb.linearVelocity = moveInput * velocidadeAtual;
    }

    private void ReadInputs()
    {
        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
    }

    private void HandleStealthSound()
    {
        if (timerCooldownAssobio > 0f)
            timerCooldownAssobio -= Time.deltaTime;

        if (timerAssobio > 0f)
            timerAssobio -= Time.deltaTime;

        if (timerGizmoSom > 0f)
            timerGizmoSom -= Time.deltaTime;

        // Som contínuo ao correr pisando no chão
        if (Correndo && Pisando && moveInput.magnitude > 0.1f)
        {
            timerSomCorrer -= Time.deltaTime;
            if (timerSomCorrer <= 0f)
            {
                EmitirSom(raioSomCorrer);
                timerSomCorrer = intervaloSomCorrer;
            }
        }
        else
        {
            timerSomCorrer = 0f;
        }

        // Ação de Assobiar (2x a área de som da corrida)
        if (Input.GetKeyDown(botaoAssobiar) && timerCooldownAssobio <= 0f)
        {
            float raioAssobio = raioSomCorrer * multiplicadorSomAssobio;
            EmitirSom(raioAssobio);

            if (audioAssobio != null && somAssobio != null)
            {
                audioAssobio.PlayOneShot(somAssobio, volumeAssobio);
            }

            timerAssobio = duracaoAssobio;
            timerCooldownAssobio = cooldownAssobio;
        }
    }

    public void EmitirSom(float raio)
    {
        ultimoRaioVisualizado = raio;
        timerGizmoSom = 0.3f;

        Collider2D[] guardasProximos = Physics2D.OverlapCircleAll(transform.position, raio, layerGuardas);
        for (int i = 0; i < guardasProximos.Length; i++)
        {
            GuardaPatrulha guarda = guardasProximos[i].GetComponent<GuardaPatrulha>();
            if (guarda != null)
            {
                guarda.OuvirBarulho(transform.position);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Mostra na Scene view o alcance do som da corrida (amarelo) e do assobio (ciano)
        Gizmos.color = new Color(1f, 0.85f, 0f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, raioSomCorrer);

        Gizmos.color = new Color(0f, 0.9f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, raioSomCorrer * multiplicadorSomAssobio);

        if (timerGizmoSom > 0f)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.5f);
            Gizmos.DrawSphere(transform.position, ultimoRaioVisualizado);
        }
    }

    private void HandleJumpAndGlide()
    {
        if (Pisando)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        // Correr no chão
        bool querCorrer = Input.GetKey(botaoCorrer) && Pisando && moveInput.magnitude > 0.1f;
        Correndo = querCorrer && !exausto && staminaAtual > 0f;

        if (Pisando)
        {
            pulouCorrendo = Correndo;
        }
        else if (moveInput.magnitude <= 0.1f || exausto || staminaAtual <= 0f)
        {
            pulouCorrendo = false;
        }

        // Iniciar Pulo
        if (Input.GetKeyDown(botaoPular) && coyoteCounter > 0f)
        {
            pulouCorrendo = Correndo;
            zVelocity = forcaPulo;
            Pisando = false;
            Correndo = false;
            coyoteCounter = 0f;
        }

        // Planar (segurar botão de pulo caindo no ar e com stamina disponível)
        bool querPlanar = !Pisando && zVelocity < 0f && Input.GetKey(botaoPular);
        Planando = querPlanar && !exausto && staminaAtual > 0f;
    }

    private void HandleStamina()
    {
        bool correndoNoAr = !Pisando && pulouCorrendo && moveInput.magnitude > 0.1f;
        bool usandoVelocidadeCorrida = Correndo || correndoNoAr;

        float custoPorSegundo = 0f;

        if (Planando && usandoVelocidadeCorrida)
        {
            custoPorSegundo = Mathf.Max(custoCorrerPorSegundo, custoPlanarPorSegundo);
        }
        else if (usandoVelocidadeCorrida)
        {
            custoPorSegundo = custoCorrerPorSegundo;
        }
        else if (Planando)
        {
            custoPorSegundo = custoPlanarPorSegundo;
        }

        if (custoPorSegundo > 0f)
        {
            staminaAtual -= custoPorSegundo * Time.deltaTime;
            temporizadorRegeneracao = atrasoRegeneracao;

            if (staminaAtual <= 0f)
            {
                staminaAtual = 0f;
                Correndo = false;
                pulouCorrendo = false;
                Planando = false;
                exausto = true;
            }
        }
        else
        {
            if (temporizadorRegeneracao > 0f)
            {
                temporizadorRegeneracao -= Time.deltaTime;
            }
            else if (!regenerarApenasNoChao || Pisando)
            {
                staminaAtual += regeneracaoPorSegundo * Time.deltaTime;
                if (staminaAtual >= staminaMaxima)
                {
                    staminaAtual = staminaMaxima;
                }

                if (exausto && staminaAtual >= staminaMinimaParaRecuperar)
                {
                    exausto = false;
                }
            }
        }

        AtualizarUIStamina();
    }

    private void AtualizarUIStamina()
    {
        if (barraStaminaFill != null)
        {
            barraStaminaFill.fillAmount = staminaAtual / staminaMaxima;
            barraStaminaFill.color = exausto ? corExausto : corNormal;
        }
    }

    private void ApplyVerticalPhysics()
    {
        if (!Pisando)
        {
            zVelocity -= gravidade * Time.deltaTime;

            if (Planando && zVelocity < -velocidadeQuedaPlanando)
            {
                zVelocity = -velocidadeQuedaPlanando;
            }

            ZHeight += zVelocity * Time.deltaTime;

            if (ZHeight <= CurrentGroundHeight)
            {
                ZHeight = CurrentGroundHeight;
                zVelocity = 0f;
                Pisando = true;
                Planando = false;
            }
        }
        else
        {
            if (NaEscada)
            {
                ZHeight = CurrentGroundHeight;
            }
            else if (ZHeight > CurrentGroundHeight + 0.05f)
            {
                Pisando = false;
            }
            else
            {
                ZHeight = CurrentGroundHeight;
            }
        }
    }

    private void AtualizarAndarPorAltura()
    {
        // Troca de Floor apenas quando ZHeight cruza o limite (ex: < 1.0f vai para Floor_0)
        bool acimaDoLimite = ZHeight >= (alturaAndarSuperior - 0.001f);
        int andarAlvo = acimaDoLimite ? floorSuperior : floorTerreo;
        int sortingAlvo = acimaDoLimite ? sortingOrderSuperior : sortingOrderTerreo;

        if (CurrentFloor != andarAlvo)
        {
            SetFloor(andarAlvo, sortingAlvo);
        }

        // Mantém a sombra na camada visual do chão onde ela está projetada
        if (sombraRenderer != null)
        {
            bool sombraNoAlto = CurrentGroundHeight >= (alturaAndarSuperior - 0.001f);
            sombraRenderer.sortingOrder = (sombraNoAlto ? sortingOrderSuperior : sortingOrderTerreo) - 1;
        }
    }

    public void EntrarPlataforma(float alturaDoChao)
    {
        plataformasAtivas++;
        CurrentGroundHeight = alturaDoChao;
    }

    public void SairPlataforma(float alturaChaoInferior)
    {
        plataformasAtivas = Mathf.Max(0, plataformasAtivas - 1);

        if (plataformasAtivas == 0 && !NaEscada)
        {
            CurrentGroundHeight = alturaChaoInferior;
        }
    }

    private void UpdateVisuals()
    {
        if (elementosPlayer.Length > 0)
        {
            for (int i = 0; i < elementosPlayer.Length; i++)
            {
                elementosPlayer[i].localPosition = new Vector3(0f, (float)(ZHeight + (i * 0.65)), 0f);
            }
        }

        if (sombraTransform != null)
        {
            sombraTransform.localPosition = initialShadowOffset + new Vector3(0f, CurrentGroundHeight, 0f);
            float heightAboveGround = Mathf.Max(0f, ZHeight - CurrentGroundHeight);
            float scaleFactor = Mathf.Clamp(1f - (heightAboveGround * 0.12f), 0.5f, 1f);
            sombraTransform.localScale = initialShadowScale * scaleFactor;
        }
    }

    private void UpdateAnimations()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            AtualizarControllerCoroa();

            float velocidadeAnim = moveInput.magnitude == 0f ? 0f : velocidadeAtual;

            animator.SetFloat("Velocidade", velocidadeAnim);
            animator.SetBool("Pisando", Pisando);
            animator.SetBool("Planando", Planando);
            animator.SetBool("Correndo", Correndo);
            animator.SetBool("Assobiando", Assobiando);
            animator.SetBool("TemCoroa", temCoroa);

            if (Mathf.Abs(moveInput.y) < Mathf.Abs(moveInput.x))
            {
                animator.SetFloat("Horizontal", moveInput.x);
                animator.SetFloat("Vertical", 0);
            }
            else
            {
                animator.SetFloat("Vertical", moveInput.y);
                animator.SetFloat("Horizontal", 0);
            }
        }

        if (balaoAnimator != null && balaoAnimator.runtimeAnimatorController != null)
        {
            balaoAnimator.SetBool("Planando", Planando);
            balaoAnimator.SetBool("Assobiando", Assobiando);
            balaoAnimator.SetBool("TemCoroa", temCoroa);
        }
    }

    public void SetFloor(int newFloor, int sortingOrder)
    {
        CurrentFloor = newFloor;

        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = sortingOrder;

        int targetLayer = LayerMask.NameToLayer($"Floor_{newFloor}");
        if (targetLayer != -1)
        {
            gameObject.layer = targetLayer;
        }
    }
    public void VoltarParaInicioDaFase()
    {
        TeleportarParaCheckpoint(posicaoInicialFase, alturaInicialFase, andarInicialFase);
    }

    public void TeleportarParaCheckpoint(Vector3 novaPosicao, float novaAlturaChao, int novoAndar)
    {
        transform.position = novaPosicao;
        rb.linearVelocity = Vector2.zero;

        CurrentGroundHeight = novaAlturaChao;
        ZHeight = novaAlturaChao;
        zVelocity = 0f;
        Pisando = true;
        Planando = false;
        Correndo = false;
        pulouCorrendo = false;
        timerAssobio = 0f;

        // Restaura a stamina ao renascer no checkpoint
        staminaAtual = staminaMaxima;
        exausto = false;
        AtualizarUIStamina();

        int sortingAlvo = novoAndar == floorSuperior ? sortingOrderSuperior : sortingOrderTerreo;
        SetFloor(novoAndar, sortingAlvo);
        UpdateVisuals();
    }

    public void PegarCoroa()
    {
        temCoroa = true;
    }

    public void DefinirCoroa(bool valor)
    {
        temCoroa = valor;
    }
    private void AtualizarControllerCoroa(bool forcarTroca = false)
    {
        if (animator == null) return;
        if (!forcarTroca && ultimoEstadoCoroa.HasValue && ultimoEstadoCoroa.Value == temCoroa) return;

        ultimoEstadoCoroa = temCoroa;

        if (controllerSemCoroa == null || controllerComCoroa == null) return;

        RuntimeAnimatorController controllerAlvo = temCoroa
            ? (RuntimeAnimatorController)controllerComCoroa
            : controllerSemCoroa;

        if (animator.runtimeAnimatorController == controllerAlvo) return;

        // Salva o estado atual para não reiniciar a animação de andar/parar no meio da troca
        bool manterEstado = animator.isActiveAndEnabled && animator.isInitialized && animator.runtimeAnimatorController != null;
        AnimatorStateInfo estadoAtual = manterEstado ? animator.GetCurrentAnimatorStateInfo(0) : default;

        animator.runtimeAnimatorController = controllerAlvo;

        if (manterEstado && controllerComCoroa.runtimeAnimatorController == controllerSemCoroa)
        {
            animator.Play(estadoAtual.fullPathHash, 0, estadoAtual.normalizedTime);
        }
    }

    private void HandleFootstepAudio()
    {
        if (audioPassos == null || sonsPassos == null || sonsPassos.Length == 0) return;

        // Só toca quando o personagem está realmente andando ou correndo no chão
        if (Pisando && moveInput.magnitude > 0.1f)
        {
            timerPassoAudio -= Time.deltaTime;
            if (timerPassoAudio <= 0f)
            {
                AudioClip clip = sonsPassos[Random.Range(0, sonsPassos.Length)];
                if (clip != null)
                {
                    audioPassos.pitch = Random.Range(variacaoPitchMin, variacaoPitchMax);
                    float vol = Correndo ? volumePassoCorrer : volumePassoAndar;
                    audioPassos.PlayOneShot(clip, vol);
                }

                timerPassoAudio = Correndo ? intervaloPassoCorrer : intervaloPassoAndar;
            }
        }
        else
        {
            // Evita spam ao dar toques rápidos nas teclas, mas responde rápido ao voltar a andar
            timerPassoAudio = Mathf.Min(timerPassoAudio, 0.08f);
        }
    }
}