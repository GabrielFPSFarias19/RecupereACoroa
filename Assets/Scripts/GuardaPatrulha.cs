using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody2D))]
public class GuardaPatrulha : MonoBehaviour
{
    public enum EstadoGuarda
    {
        Patrulhando,
        Investigando,
        Perseguindo,
        PlayerEncontrado
    }

    public enum DirecaoCardeal
    {
        Baixo,
        Cima,
        Esquerda,
        Direita
    }

    [Header("1. Rota de Patrulha")]
    public Transform[] pontosDePatrulha;
    public DirecaoCardeal direcaoInicial = DirecaoCardeal.Baixo;
    public float velocidadePatrulha = 1.8f;
    public float tempoEsperaNoPonto = 1.5f;

    [Header("2. Investigação de Som")]
    public float velocidadeInvestigacao = 2.4f;
    public float tempoInvestigando = 3.0f;
    public float velocidadeVarredura = 2.0f;
    [Range(15f, 120f)]
    public float amplitudeVarredura = 60f;
    [Tooltip("Distância para considerar que chegou ao local do som (evita trava entre dois guardas).")]
    public float distanciaChegadaSom = 0.6f;
    [Tooltip("Tempo quase parado antes de desistir de avançar e iniciar a varredura.")]
    public float tempoTravadoDesistir = 1.0f;
    [Tooltip("Pequeno espalhamento para guardas diferentes não disputarem exatamente o mesmo ponto.")]
    public float dispersaoDestinoSom = 0.55f;
    
    [Header("3. Perseguição")]
    public float velocidadePerseguicao = 3.6f;

    [Header("4. Cone de Visão e Rotação")]
    public float distanciaVisao = 4.5f;
    [Range(10f, 180f)]
    public float anguloVisao = 75f;
    [Tooltip("Velocidade de giro do campo de visão (graus por segundo) patrulhando/investigando.")]
    public float velocidadeRotacaoVisao = 180f;
    [Tooltip("Velocidade de giro do campo de visão (graus por segundo) durante a perseguição.")]
    public float velocidadeRotacaoPerseguicao = 320f;
    public LayerMask layerPlayer;
    [Tooltip("Layers sólidas que bloqueiam a visão do guarda (ex: Floor_0).")]
    public LayerMask layerObstaculos;

    [Header("5. Referências Visuais")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    public EstadoGuarda EstadoAtual { get; private set; } = EstadoGuarda.Patrulhando;
    public Vector2 DirecaoOlhar => direcaoOlhar;

    private NavMeshAgent agent;
    private Rigidbody2D rb;
    private int indicePontoAtual = 0;
    private float timerEspera = 0f;
    private float timerTravado = 0f;

    private Vector2 destinoInvestigacao;
    private Vector2 ultimaPosicaoVista;
    private Vector2 direcaoOlhar = Vector2.down;
    private Vector2 direcaoAlvo = Vector2.down;
    private Vector2 direcaoBaseInvestigacao = Vector2.down;
    private Vector3 posicaoInicial;

    private bool voltandoParaPosto = false;
    private bool varrendoLocal = false;
    private bool vendoPlayer = false;
    private bool usandoEixoHorizontal = false;

    void OnValidate()
    {
        if (!Application.isPlaying)
        {
            direcaoOlhar = ObterVetorDirecao(direcaoInicial);
            direcaoAlvo = direcaoOlhar;
        }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody2D>();

        agent.updateRotation = false;
        agent.updateUpAxis = false;

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    void Start()
    {
        posicaoInicial = transform.position;
        direcaoOlhar = ObterVetorDirecao(direcaoInicial);
        direcaoAlvo = direcaoOlhar;
        usandoEixoHorizontal = Mathf.Abs(direcaoOlhar.x) > Mathf.Abs(direcaoOlhar.y);

        if (agent.isOnNavMesh && pontosDePatrulha != null && pontosDePatrulha.Length > 0 && pontosDePatrulha[0] != null)
        {
            agent.speed = velocidadePatrulha;
            agent.SetDestination(pontosDePatrulha[0].position);
        }
    }

    void Update()
    {
        if (EstadoAtual == EstadoGuarda.PlayerEncontrado) return;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        vendoPlayer = VerificarVisao(out MovimentoMini playerVisto);
        if (vendoPlayer)
        {
            IniciarOuAtualizarPerseguicao(playerVisto);
        }

        switch (EstadoAtual)
        {
            case EstadoGuarda.Patrulhando:
                AtualizarDirecaoAlvoPeloMovimento();
                ExecutarPatrulha();
                break;

            case EstadoGuarda.Investigando:
                ExecutarInvestigacao();
                break;

            case EstadoGuarda.Perseguindo:
                ExecutarPerseguicao();
                break;
        }

        AtualizarRotacaoVisao();
        AtualizarAnimacoes();
    }

    private void AtualizarDirecaoAlvoPeloMovimento()
    {
        if (agent.velocity.sqrMagnitude > 0.05f)
        {
            direcaoAlvo = agent.velocity.normalized;
        }
    }

    private void AtualizarRotacaoVisao()
    {
        float anguloAtual = Mathf.Atan2(direcaoOlhar.y, direcaoOlhar.x) * Mathf.Rad2Deg;
        float anguloDesejado = Mathf.Atan2(direcaoAlvo.y, direcaoAlvo.x) * Mathf.Rad2Deg;

        float velRot = EstadoAtual == EstadoGuarda.Perseguindo
            ? velocidadeRotacaoPerseguicao
            : velocidadeRotacaoVisao;

        float novoAngulo = Mathf.MoveTowardsAngle(anguloAtual, anguloDesejado, velRot * Time.deltaTime);
        float rad = novoAngulo * Mathf.Deg2Rad;
        direcaoOlhar = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }

    private void ExecutarPatrulha()
    {
        if (pontosDePatrulha == null || pontosDePatrulha.Length == 0)
        {
            if (voltandoParaPosto && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.08f)
            {
                voltandoParaPosto = false;
                direcaoAlvo = ObterVetorDirecao(direcaoInicial);
            }
            return;
        }

        agent.speed = velocidadePatrulha;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.08f)
        {
            timerEspera += Time.deltaTime;
            if (timerEspera >= tempoEsperaNoPonto)
            {
                timerEspera = 0f;
                indicePontoAtual = (indicePontoAtual + 1) % pontosDePatrulha.Length;
                if (pontosDePatrulha[indicePontoAtual] != null)
                {
                    agent.SetDestination(pontosDePatrulha[indicePontoAtual].position);
                }
            }
        }
    }

    private void IniciarOuAtualizarPerseguicao(MovimentoMini player)
    {
        bool acabouDeVer = EstadoAtual != EstadoGuarda.Perseguindo;

        EstadoAtual = EstadoGuarda.Perseguindo;
        timerEspera = 0f;
        timerTravado = 0f;
        varrendoLocal = false;
        voltandoParaPosto = false;
        agent.speed = velocidadePerseguicao;

        Vector2 posPlayer = player.transform.position;
        Vector2 dirParaPlayer = posPlayer - (Vector2)transform.position;
        if (dirParaPlayer.sqrMagnitude > 0.001f)
        {
            direcaoAlvo = dirParaPlayer.normalized;
        }

        Vector2 destino = posPlayer;
        if (NavMesh.SamplePosition(posPlayer, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
        {
            destino = hit.position;
        }

        if (acabouDeVer || Vector2.Distance(destino, ultimaPosicaoVista) > 0.1f || !agent.hasPath)
        {
            ultimaPosicaoVista = destino;
            agent.SetDestination(ultimaPosicaoVista);
        }
    }

    private void ExecutarPerseguicao()
    {
        if (vendoPlayer) return;

        // Perdeu o player de vista: corre até a última posição conhecida e começa a investigar
        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.15f)
        {
            AtualizarDirecaoAlvoPeloMovimento();
        }
        else
        {
            EstadoAtual = EstadoGuarda.Investigando;
            varrendoLocal = true;
            direcaoBaseInvestigacao = direcaoAlvo;
            timerEspera = 0f;
        }
    }

    public void OuvirBarulho(Vector2 origemSom)
    {
        // Ignora sons enquanto já está vendo o player diretamente
        if (EstadoAtual == EstadoGuarda.PlayerEncontrado || vendoPlayer) return;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        if (NavMesh.SamplePosition(origemSom, out NavMeshHit hitBase, 4.0f, NavMesh.AllAreas))
        {
            destinoInvestigacao = hitBase.position;

            // Espalha levemente o destino sem atravessar paredes ou água
            if (dispersaoDestinoSom > 0f)
            {
                Vector2 offset = Random.insideUnitCircle * dispersaoDestinoSom;
                Vector3 candidato = hitBase.position + new Vector3(offset.x, offset.y, 0f);

                if (NavMesh.Raycast(hitBase.position, candidato, out NavMeshHit rayHit, NavMesh.AllAreas))
                    destinoInvestigacao = rayHit.position;
                else
                    destinoInvestigacao = candidato;
            }
        }
        else
        {
            destinoInvestigacao = origemSom;
        }

        EstadoAtual = EstadoGuarda.Investigando;
        varrendoLocal = false;
        voltandoParaPosto = false;
        timerEspera = 0f;
        timerTravado = 0f;
        agent.isStopped = false;
        agent.speed = velocidadeInvestigacao;
        agent.SetDestination(destinoInvestigacao);
    }

    private void ExecutarInvestigacao()
    {
        if (!varrendoLocal)
        {
            if (agent.pathPending) return;

            bool semCaminho = !agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid;
            float distanciaMinima = Mathf.Max(agent.stoppingDistance + 0.1f, distanciaChegadaSom);
            bool chegouPerto = agent.remainingDistance <= distanciaMinima;

            // Se outro guarda ou uma parede bloquear a passagem, não fica travado para sempre
            if (agent.velocity.sqrMagnitude < 0.04f)
                timerTravado += Time.deltaTime;
            else
                timerTravado = 0f;

            bool desistiuDeAndar = timerTravado >= tempoTravadoDesistir;

            if (!semCaminho && !chegouPerto && !desistiuDeAndar)
            {
                AtualizarDirecaoAlvoPeloMovimento();
                return;
            }

            // Trava o modo de varredura e limpa o caminho para evitar reset por empurrões
            varrendoLocal = true;
            timerTravado = 0f;
            timerEspera = 0f;
            direcaoBaseInvestigacao = direcaoAlvo;

            if (agent.hasPath)
                agent.ResetPath();
        }

        timerEspera += Time.deltaTime;

        float anguloVarredura = Mathf.Sin(timerEspera * velocidadeVarredura) * amplitudeVarredura;
        direcaoAlvo = (Vector2)(Quaternion.Euler(0f, 0f, anguloVarredura) * (Vector3)direcaoBaseInvestigacao);

        if (timerEspera >= tempoInvestigando)
        {
            RetornarParaPatrulha();
        }
    }

    private void RetornarParaPatrulha()
    {
        timerEspera = 0f;
        timerTravado = 0f;
        timerTravado = 0f;
        varrendoLocal = false;
        EstadoAtual = EstadoGuarda.Patrulhando;
        agent.speed = velocidadePatrulha;

        if (pontosDePatrulha != null && pontosDePatrulha.Length > 0 && pontosDePatrulha[indicePontoAtual] != null)
        {
            voltandoParaPosto = false;
            agent.SetDestination(pontosDePatrulha[indicePontoAtual].position);
        }
        else
        {
            voltandoParaPosto = true;
            agent.SetDestination(posicaoInicial);
        }
    }

    private bool VerificarVisao(out MovimentoMini playerEncontrado)
    {
        playerEncontrado = null;

        // OverlapCircleAll analisa TODOS os colisores no raio, evitando que muros,
        // paredes ou água na layer Floor_0 escondam o Player
        Collider2D[] candidatos = Physics2D.OverlapCircleAll(transform.position, distanciaVisao, layerPlayer);

        for (int i = 0; i < candidatos.Length; i++)
        {
            Collider2D alvo = candidatos[i];
            if (alvo == null || alvo.isTrigger) continue;

            MovimentoMini player = alvo.GetComponentInParent<MovimentoMini>();
            if (player == null || player.CurrentFloor > 0) continue;

            Vector2 origem = transform.position;
            Vector2 pontoAlvo = alvo.bounds.center;
            Vector2 dirParaPlayer = (pontoAlvo - origem).normalized;
            float angulo = Vector2.Angle(direcaoOlhar, dirParaPlayer);

            if (angulo <= anguloVisao * 0.5f && !TemObstaculoNaFrente(origem, pontoAlvo, player))
            {
                playerEncontrado = player;
                return true;
            }
        }

        return false;
    }

    private bool TemObstaculoNaFrente(Vector2 origem, Vector2 destino, MovimentoMini playerAlvo)
    {
        RaycastHit2D[] hits = Physics2D.LinecastAll(origem, destino, layerObstaculos);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                continue;

            // Ignora o colisor principal e quaisquer filhos do próprio Player
            if (col.transform.IsChildOf(playerAlvo.transform))
                continue;

            return true;
        }

        return false;
    }

    private void CapturarPlayer(MovimentoMini player)
    {
        if (EstadoAtual == EstadoGuarda.PlayerEncontrado) return;

        EstadoAtual = EstadoGuarda.PlayerEncontrado;
        AltarCheckpoint.RespawnarPlayer(player);

        GuardaPatrulha[] todosGuardas = FindObjectsByType<GuardaPatrulha>(FindObjectsSortMode.None);
        foreach (var guarda in todosGuardas)
        {
            guarda.ResetarParaPatrulha();
        }
    }

    public void ResetarParaPatrulha()
    {
        EstadoAtual = EstadoGuarda.Patrulhando;
        timerEspera = 0f;
        timerTravado = 0f;
        indicePontoAtual = 0;
        voltandoParaPosto = false;
        varrendoLocal = false;
        vendoPlayer = false;
        ultimaPosicaoVista = Vector2.zero;

        direcaoOlhar = ObterVetorDirecao(direcaoInicial);
        direcaoAlvo = direcaoOlhar;
        usandoEixoHorizontal = Mathf.Abs(direcaoOlhar.x) > Mathf.Abs(direcaoOlhar.y);

        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        if (pontosDePatrulha != null && pontosDePatrulha.Length > 0 && pontosDePatrulha[0] != null)
        {
            agent.Warp(pontosDePatrulha[0].position);
            agent.speed = velocidadePatrulha;
            agent.SetDestination(pontosDePatrulha[0].position);
        }
        else
        {
            agent.Warp(posicaoInicial);
            agent.ResetPath();
        }
    }

    // Só perde quando a hitbox do guarda encosta no Player no térreo (Floor_0)
    private void OnCollisionEnter2D(Collision2D collision) => ChecarContatoComPlayer(collision.collider);
    private void OnCollisionStay2D(Collision2D collision) => ChecarContatoComPlayer(collision.collider);
    private void OnTriggerEnter2D(Collider2D other) => ChecarContatoComPlayer(other);
    private void OnTriggerStay2D(Collider2D other) => ChecarContatoComPlayer(other);

    private void ChecarContatoComPlayer(Collider2D other)
    {
        if (EstadoAtual == EstadoGuarda.PlayerEncontrado) return;

        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player != null && player.CurrentFloor == 0)
        {
            CapturarPlayer(player);
        }
    }

    private void AtualizarAnimacoes()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        Vector2 dirAnim = ObterDirecaoCardinal(direcaoOlhar);
        float vel = agent.velocity.magnitude;

        animator.SetFloat("Velocidade", vel);
        animator.SetFloat("Horizontal", dirAnim.x);
        animator.SetFloat("Vertical", dirAnim.y);
    }

    private Vector2 ObterDirecaoCardinal(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.001f)
            return ObterVetorDirecao(direcaoInicial);

        float absX = Mathf.Abs(dir.x);
        float absY = Mathf.Abs(dir.y);
        float margem = 0.05f; // Evita flickering quando o ângulo cruza 45°

        if (usandoEixoHorizontal)
        {
            if (absY > absX + margem)
                usandoEixoHorizontal = false;
        }
        else
        {
            if (absX > absY + margem)
                usandoEixoHorizontal = true;
        }

        if (usandoEixoHorizontal)
            return new Vector2(Mathf.Sign(dir.x), 0f);
        else
            return new Vector2(0f, Mathf.Sign(dir.y));
    }

    private Vector2 ObterVetorDirecao(DirecaoCardeal dir)
    {
        switch (dir)
        {
            case DirecaoCardeal.Cima: return Vector2.up;
            case DirecaoCardeal.Esquerda: return Vector2.left;
            case DirecaoCardeal.Direita: return Vector2.right;
            default: return Vector2.down;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (EstadoAtual == EstadoGuarda.Perseguindo || EstadoAtual == EstadoGuarda.PlayerEncontrado)
            Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.4f);
        else if (EstadoAtual == EstadoGuarda.Investigando)
            Gizmos.color = new Color(1f, 0.55f, 0f, 0.4f);
        else
            Gizmos.color = new Color(1f, 0.9f, 0.1f, 0.35f);

        Vector3 limiteEsquerdo = Quaternion.Euler(0, 0, anguloVisao * 0.5f) * direcaoOlhar * distanciaVisao;
        Vector3 limiteDireito = Quaternion.Euler(0, 0, -anguloVisao * 0.5f) * direcaoOlhar * distanciaVisao;

        Gizmos.DrawLine(transform.position, transform.position + limiteEsquerdo);
        Gizmos.DrawLine(transform.position, transform.position + limiteDireito);
        Gizmos.DrawWireSphere(transform.position, distanciaVisao);

        if (pontosDePatrulha != null && pontosDePatrulha.Length > 1)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < pontosDePatrulha.Length; i++)
            {
                if (pontosDePatrulha[i] == null) continue;
                Transform proximo = pontosDePatrulha[(i + 1) % pontosDePatrulha.Length];
                if (proximo != null)
                    Gizmos.DrawLine(pontosDePatrulha[i].position, proximo.position);
            }
        }
    }
}