using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Agua : MonoBehaviour
{
    [Header("1. Altura e Andar da Água")]
    [Tooltip("Andar onde a água está (0 = térreo).")]
    public int andarDaAgua = 0;
    public float alturaDaAgua = 0f;
    [Tooltip("Margem acima da altura da água que ainda conta como estar pisando nela.")]
    public float toleranciaAltura = 0.1f;

    [Header("2. Comportamento ao Pisar")]
    [Tooltip("Se marcado, também volta todos os guardas para suas rotas ao renascer.")]
    public bool resetarGuardas = true;
    [Tooltip("Evita disparar o respawn duas vezes ao encostar na junção de dois tiles de água.")]
    public float cooldownRespawn = 0.25f;

    private float timerCooldown = 0f;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;
    }

    void Update()
    {
        if (timerCooldown > 0f)
            timerCooldown -= Time.deltaTime;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (timerCooldown > 0f || other.isTrigger) return;

        // Usa GetComponent (não GetComponentInParent) para ignorar gatilhos filhos como AreaSopro
        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        // Permite pular e planar por cima da água sem perder
        if (!player.Pisando) return;
        if (player.CurrentFloor != andarDaAgua) return;
        if (Mathf.Abs(player.ZHeight - alturaDaAgua) > toleranciaAltura) return;

        timerCooldown = cooldownRespawn;
        Debug.Log("Player caiu na água!");

        AltarCheckpoint.RespawnarPlayer(player);

        if (resetarGuardas)
        {
            GuardaPatrulha[] todosGuardas = FindObjectsByType<GuardaPatrulha>(FindObjectsSortMode.None);
            foreach (var guarda in todosGuardas)
            {
                guarda.ResetarParaPatrulha();
            }
        }
    }
}