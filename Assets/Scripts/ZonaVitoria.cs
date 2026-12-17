using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ZonaVitoria : MonoBehaviour
{
    [Tooltip("Opcional: painel de Canvas com tela de vitória.")]
    public GameObject painelVitoria;
    public bool pausarAoVencer = true;

    private bool venceu = false;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (venceu || other.isTrigger) return;

        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null || !player.TemCoroa) return;

        venceu = true;

        GerenciadorUI ui = FindFirstObjectByType<GerenciadorUI>();
        if (ui != null)
        {
            ui.MostrarVitoria();
        }
        else
        {
            if (painelVitoria != null) painelVitoria.SetActive(true);
            if (pausarAoVencer) Time.timeScale = 0f;
        }
    }
}