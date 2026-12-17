using UnityEngine;

public class GerenciadorNivel : MonoBehaviour
{
    [Header("Referência do Player")]
    public MovimentoMini player;

    [Header("Modificador ao Pegar a Coroa")]
    [Tooltip("Guardas extras que começam desativados na cena (ex: G3*).")]
    public GameObject[] guardasExtrasVolta;
    [Tooltip("Guardas já ativos na ida que ficarão mais rápidos/alertas (ex: G1, G2).")]
    public GuardaPatrulha[] guardasParaAcelerar;
    [Range(1f, 1.6f)]
    public float multiplicadorVelocidade = 1.2f;
    public float bonusDistanciaVisao = 0.5f;

    private bool modoFugaAtivo = false;

    void Start()
    {
        if (guardasExtrasVolta == null) return;
        foreach (var extra in guardasExtrasVolta)
        {
            if (extra != null) extra.SetActive(false);
        }
    }

    void Update()
    {
        if (!modoFugaAtivo && player != null && player.TemCoroa)
        {
            AtivarModoFuga();
        }
    }

    public void AtivarModoFuga()
    {
        if (modoFugaAtivo) return;
        modoFugaAtivo = true;

        if (guardasExtrasVolta != null)
        {
            foreach (var extra in guardasExtrasVolta)
            {
                if (extra != null) extra.SetActive(true);
            }
        }

        if (guardasParaAcelerar != null)
        {
            foreach (var guarda in guardasParaAcelerar)
            {
                if (guarda == null) continue;
                guarda.velocidadePatrulha *= multiplicadorVelocidade;
                guarda.velocidadeInvestigacao *= multiplicadorVelocidade;
                guarda.velocidadePerseguicao *= multiplicadorVelocidade;
                guarda.distanciaVisao += bonusDistanciaVisao;
            }
        }

        Debug.Log("Coroa obtida! Modo de fuga ativado.");
    }
}