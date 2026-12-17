using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Coroa : MonoBehaviour
{
    [Header("Configuração do Andar")]
    [Tooltip("Andar onde a coroa está (0 = térreo, 1 = andar superior).")]
    public int andarDaCoroa = 0;
    public float alturaDoChao = 0f;
    public float toleranciaAltura = 0.25f;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.isTrigger) return;

        // Usa GetComponent para ignorar triggers filhos como AreaSopro
        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        if (player.CurrentFloor == andarDaCoroa && Mathf.Abs(player.ZHeight - alturaDoChao) <= toleranciaAltura)
        {
            player.PegarCoroa();
            gameObject.SetActive(false);
        }
    }
}