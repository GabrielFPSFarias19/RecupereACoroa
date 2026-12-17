using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Andar_Superior : MonoBehaviour
{
    [Header("Configuração deste Andar")]
    [Tooltip("Deve ser igual a Altura Andar Superior no MovimentoMini (ex: 1.0).")]
    public float alturaDoChao = 1.0f;

    [Header("Chão Abaixo ao Sair da Borda")]
    public float alturaChaoInferior = 0f;

    private readonly HashSet<MovimentoMini> playersNaPlataforma = new HashSet<MovimentoMini>();

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        // Só encaixa na plataforma se estiver subindo pela rampa ou no ar na altura/acima do piso
        if (player.NaEscada || player.ZHeight >= (alturaDoChao - 0.05f))
        {
            if (!playersNaPlataforma.Contains(player))
            {
                playersNaPlataforma.Add(player);
                player.EntrarPlataforma(alturaDoChao);
            }
            else
            {
                player.CurrentGroundHeight = alturaDoChao;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        if (playersNaPlataforma.Remove(player))
        {
            player.SairPlataforma(alturaChaoInferior);
        }
    }
}