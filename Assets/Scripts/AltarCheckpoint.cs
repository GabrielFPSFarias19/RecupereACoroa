using System.Collections.Generic;
using UnityEngine;

public class AltarCheckpoint : MonoBehaviour
{
    [Header("1. Visual das Runas")]
    public List<SpriteRenderer> runes;
    public float velocidadeBrilho = 3f;
    [Tooltip("Se marcado, apaga o altar anterior quando um novo checkpoint for ativado.")]
    public bool apagarCheckpointAnterior = true;

    [Header("2. Configuração de Andar e Respawn")]
    [Tooltip("Andar em que o altar está (0 = térreo, 1 = andar superior).")]
    public int andarDoAltar = 0;
    public float alturaDoChao = 0f;
    [Tooltip("Opcional: ponto exato onde o player reaparece. Se vazio, usa o centro do altar.")]
    public Transform pontoRespawn;

    public static AltarCheckpoint CheckpointAtivo { get; private set; }
    public bool EstaAtivo { get; private set; } = false;

    private Color curColor;
    private Color targetColor;

    private void Awake()
    {
        if (runes != null && runes.Count > 0 && runes[0] != null)
        {
            Color corBase = runes[0].color;
            targetColor = new Color(corBase.r, corBase.g, corBase.b, 0f);
            curColor = targetColor;

            foreach (var r in runes)
            {
                if (r != null) r.color = curColor;
            }
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (EstaAtivo) return;

        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        // Só ativa se o player estiver no mesmo andar e próximo ao chão do altar (não voando bem acima)
        if (player.CurrentFloor == andarDoAltar && Mathf.Abs(player.ZHeight - alturaDoChao) <= 0.25f)
        {
            AtivarCheckpoint();
        }
    }

    public void AtivarCheckpoint()
    {
        if (CheckpointAtivo != null && CheckpointAtivo != this && apagarCheckpointAnterior)
        {
            CheckpointAtivo.DesativarCheckpoint();
        }

        CheckpointAtivo = this;
        EstaAtivo = true;
        targetColor.a = 1.0f;
    }

    public void DesativarCheckpoint()
    {
        EstaAtivo = false;
        targetColor.a = 0.0f;
    }

    private void Update()
    {
        if (runes == null || runes.Count == 0) return;

        curColor = Color.Lerp(curColor, targetColor, velocidadeBrilho * Time.deltaTime);

        foreach (var r in runes)
        {
            if (r != null) r.color = curColor;
        }
    }

    public Vector3 ObterPosicaoRespawn()
    {
        return pontoRespawn != null ? pontoRespawn.position : transform.position;
    }

    public static void RespawnarPlayer(MovimentoMini player)
    {
        if (player == null) return;

        if (CheckpointAtivo != null)
        {
            player.TeleportarParaCheckpoint(
                CheckpointAtivo.ObterPosicaoRespawn(),
                CheckpointAtivo.alturaDoChao,
                CheckpointAtivo.andarDoAltar
            );
        }
        else
        {
            // Caso seja pego antes de tocar em qualquer altar, volta para a posição inicial da fase
            player.VoltarParaInicioDaFase();
        }
    }
    private void OnDestroy()
    {
        if (CheckpointAtivo == this)
            CheckpointAtivo = null;
    }
}