using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class Escada : MonoBehaviour
{
    public enum DirecaoSubida
    {
        BaixoParaCima,
        CimaParaBaixo,
        EsquerdaParaDireita,
        DireitaParaEsquerda
    }

    [Header("1. Direção e Alturas")]
    public DirecaoSubida direcaoSubida = DirecaoSubida.BaixoParaCima;
    public float alturaBase = 0f;
    public float alturaTopo = 1.0f;

    [Header("2. Margens de Encaixe (em unidades da Unity)")]
    [Tooltip("Faixa plana na entrada inferior para não elevar o player só de encostar na borda.")]
    public float margemBase = 0.1f;
    [Tooltip("Faixa plana no topo: o player já chega em alturaTopo (Floor_1) antes de sair da rampa.")]
    public float margemTopo = 0.35f;

    private BoxCollider2D boxCollider;

    void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;
    }

    void Start()
    {
        if (gameObject.layer != LayerMask.NameToLayer("Default"))
        {
            Debug.LogWarning($"[Escada '{name}'] Coloque a layer como 'Default' para detectar o player em Floor_0 e Floor_1.", this);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.isTrigger) return;

        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        // Ignora a rampa se o player estiver pulando/planando bem acima dela
        if (!player.Pisando && player.ZHeight > alturaTopo + 0.15f) return;

        player.NaEscada = true;

        Bounds b = boxCollider.bounds;
        Vector2 pos = other.bounds.center;

        ObterTrecho(b, out _, out _, out _, out _, out _, out float inicioSubida, out float fimSubida);

        float coordenada = (direcaoSubida == DirecaoSubida.BaixoParaCima || direcaoSubida == DirecaoSubida.CimaParaBaixo)
            ? pos.y
            : pos.x;

        float progresso = Mathf.InverseLerp(inicioSubida, fimSubida, coordenada);
        float alturaCalculada = Mathf.Lerp(alturaBase, alturaTopo, progresso);

        if (player.NoAndarSuperior && alturaCalculada < alturaTopo)
            alturaCalculada = alturaTopo;

        player.CurrentGroundHeight = alturaCalculada;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger) return;

        MovimentoMini player = other.GetComponent<MovimentoMini>();
        if (player == null) return;

        player.NaEscada = false;

        if (!player.NoAndarSuperior)
        {
            player.CurrentGroundHeight = alturaBase;
        }
    }

    private void ObterTrecho(
        Bounds b,
        out Vector3 centroBase, out Vector3 tamBase,
        out Vector3 centroTopo, out Vector3 tamTopo,
        out Vector2 pontoBordaTopo,
        out float inicioSubida, out float fimSubida)
    {
        bool vertical = direcaoSubida == DirecaoSubida.BaixoParaCima || direcaoSubida == DirecaoSubida.CimaParaBaixo;
        float comp = vertical ? b.size.y : b.size.x;
        float mBase = Mathf.Clamp(margemBase, 0f, comp * 0.45f);
        float mTopo = Mathf.Clamp(margemTopo, 0f, comp * 0.45f);

        switch (direcaoSubida)
        {
            case DirecaoSubida.BaixoParaCima:
                inicioSubida = b.min.y + mBase;
                fimSubida = b.max.y - mTopo;
                centroBase = new Vector3(b.center.x, b.min.y + mBase * 0.5f, b.center.z);
                tamBase = new Vector3(b.size.x, Mathf.Max(mBase, 0.05f), 0.1f);
                centroTopo = new Vector3(b.center.x, b.max.y - mTopo * 0.5f, b.center.z);
                tamTopo = new Vector3(b.size.x, Mathf.Max(mTopo, 0.05f), 0.1f);
                pontoBordaTopo = new Vector2(b.center.x, b.max.y - 0.05f);
                break;

            case DirecaoSubida.CimaParaBaixo:
                inicioSubida = b.max.y - mBase;
                fimSubida = b.min.y + mTopo;
                centroBase = new Vector3(b.center.x, b.max.y - mBase * 0.5f, b.center.z);
                tamBase = new Vector3(b.size.x, Mathf.Max(mBase, 0.05f), 0.1f);
                centroTopo = new Vector3(b.center.x, b.min.y + mTopo * 0.5f, b.center.z);
                tamTopo = new Vector3(b.size.x, Mathf.Max(mTopo, 0.05f), 0.1f);
                pontoBordaTopo = new Vector2(b.center.x, b.min.y + 0.05f);
                break;

            case DirecaoSubida.EsquerdaParaDireita:
                inicioSubida = b.min.x + mBase;
                fimSubida = b.max.x - mTopo;
                centroBase = new Vector3(b.min.x + mBase * 0.5f, b.center.y, b.center.z);
                tamBase = new Vector3(Mathf.Max(mBase, 0.05f), b.size.y, 0.1f);
                centroTopo = new Vector3(b.max.x - mTopo * 0.5f, b.center.y, b.center.z);
                tamTopo = new Vector3(Mathf.Max(mTopo, 0.05f), b.size.y, 0.1f);
                pontoBordaTopo = new Vector2(b.max.x - 0.05f, b.center.y);
                break;

            default: // DireitaParaEsquerda
                inicioSubida = b.max.x - mBase;
                fimSubida = b.min.x + mTopo;
                centroBase = new Vector3(b.max.x - mBase * 0.5f, b.center.y, b.center.z);
                tamBase = new Vector3(Mathf.Max(mBase, 0.05f), b.size.y, 0.1f);
                centroTopo = new Vector3(b.min.x + mTopo * 0.5f, b.center.y, b.center.z);
                tamTopo = new Vector3(Mathf.Max(mTopo, 0.05f), b.size.y, 0.1f);
                pontoBordaTopo = new Vector2(b.min.x + 0.05f, b.center.y);
                break;
        }
    }

    private bool TopoConectado(out Andar_Superior plataformaEncontrada, out string aviso)
    {
        plataformaEncontrada = null;
        aviso = string.Empty;

        if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null) return false;

        ObterTrecho(boxCollider.bounds, out _, out _, out Vector3 centroTopo, out _, out Vector2 pontoBordaTopo, out _, out _);

        Andar_Superior[] plataformas = FindObjectsByType<Andar_Superior>(FindObjectsSortMode.None);
        foreach (var plat in plataformas)
        {
            Collider2D colPlat = plat.GetComponent<Collider2D>();
            if (colPlat == null) continue;

            if (colPlat.OverlapPoint(centroTopo) || colPlat.OverlapPoint(pontoBordaTopo))
            {
                plataformaEncontrada = plat;

                if (Mathf.Abs(plat.alturaDoChao - alturaTopo) > 0.01f)
                {
                    aviso = $"alturaTopo ({alturaTopo}) diferente de '{plat.name}'.alturaDoChao ({plat.alturaDoChao}).";
                    return false;
                }

                return true;
            }
        }

        aviso = "A faixa do topo (ciano) não está sobrepondo nenhum colisor de Andar_Superior.";
        return false;
    }

    private void OnDrawGizmos()
    {
        if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null) return;

        Bounds b = boxCollider.bounds;
        ObterTrecho(b, out Vector3 cBase, out Vector3 tBase, out Vector3 cTopo, out Vector3 tTopo, out _, out _, out _);

        // Faixa base (verde)
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.28f);
        Gizmos.DrawCube(cBase, tBase);
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.9f);
        Gizmos.DrawWireCube(cBase, tBase);

        // Faixa plana do topo (ciano)
        Gizmos.color = new Color(0f, 0.9f, 1f, 0.32f);
        Gizmos.DrawCube(cTopo, tTopo);
        Gizmos.color = new Color(0f, 0.9f, 1f, 1f);
        Gizmos.DrawWireCube(cTopo, tTopo);

        // Seta indicando a direção de subida (amarela)
        Vector3 dir = (cTopo - cBase);
        if (dir.sqrMagnitude > 0.001f)
        {
            dir.Normalize();
            Vector3 ponta = cTopo;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(cBase, ponta);
            Gizmos.DrawLine(ponta, ponta - dir * 0.2f + perp * 0.14f);
            Gizmos.DrawLine(ponta, ponta - dir * 0.2f - perp * 0.14f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!TopoConectado(out _, out _))
        {
            Bounds b = boxCollider.bounds;
            ObterTrecho(b, out _, out _, out Vector3 cTopo, out Vector3 tTopo, out _, out _, out _);
            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.85f);
            Gizmos.DrawWireCube(cTopo, tTopo * 1.15f);
        }
    }
}