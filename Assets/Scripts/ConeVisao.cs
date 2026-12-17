using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ConeVisao : MonoBehaviour
{
    [Header("1. Qualidade e Exibição")]
    [Range(8, 120)]
    [Tooltip("Quantidade de raios que formam o arco. Mais raios deixam as bordas mais suaves.")]
    public int resolucaoRaios = 45;
    public string sortingLayerName = "Default";
    public int sortingOrder = 1;
    [Tooltip("Material com shader Sprites/Default (recomendado para garantir funcionamento no build).")]
    public Material materialCone;

    [Header("2. Cores por Estado")]
    public Color corPatrulhando = new Color(1f, 0.9f, 0.1f, 0.25f);
    public Color corInvestigando = new Color(1f, 0.5f, 0.05f, 0.30f);
    public Color corPerseguindo = new Color(1f, 0.1f, 0.1f, 0.35f);
    public float velocidadeTrocaCor = 8f;

    [Header("3. Referência (Opcional)")]
    [Tooltip("Se vazio, busca automaticamente no objeto pai (Guarda_0).")]
    public GuardaPatrulha guarda;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh mesh;
    private Material materialCriado;
    private Color corAtual;

    private Vector3[] vertices;
    private Color[] coresVertices;
    private int[] triangulos;
    private int resolucaoAtual = -1;

    private readonly List<RaycastHit2D> hitsBuffer = new List<RaycastHit2D>();
    private ContactFilter2D filtroObstaculos;

    void Awake()
    {
        if (guarda == null)
            guarda = GetComponentInParent<GuardaPatrulha>();

        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        mesh = new Mesh();
        mesh.name = "Mesh_ConeVisao";
        mesh.MarkDynamic();
        meshFilter.mesh = mesh;

        if (materialCone != null)
        {
            meshRenderer.sharedMaterial = materialCone;
        }
        else
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                materialCriado = new Material(shader);
                meshRenderer.material = materialCriado;
            }
        }

        meshRenderer.sortingLayerName = sortingLayerName;
        meshRenderer.sortingOrder = sortingOrder;

        corAtual = corPatrulhando;
        AlocarArrays(resolucaoRaios);
    }

    void LateUpdate()
    {
        if (guarda == null) return;

        if (resolucaoAtual != resolucaoRaios)
            AlocarArrays(resolucaoRaios);

        meshRenderer.sortingLayerName = sortingLayerName;
        meshRenderer.sortingOrder = sortingOrder;

        AtualizarCor();
        GerarMalhaCone();
    }

    private void AlocarArrays(int passos)
    {
        resolucaoAtual = passos;
        int totalVertices = passos + 2;

        vertices = new Vector3[totalVertices];
        coresVertices = new Color[totalVertices];
        triangulos = new int[passos * 3];

        for (int i = 0; i < passos; i++)
        {
            int idx = i * 3;
            triangulos[idx] = 0;
            triangulos[idx + 1] = i + 1;
            triangulos[idx + 2] = i + 2;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangulos;
        mesh.colors = coresVertices;
    }

    private void AtualizarCor()
    {
        Color corAlvo = corPatrulhando;

        if (guarda.EstadoAtual == GuardaPatrulha.EstadoGuarda.Perseguindo ||
            guarda.EstadoAtual == GuardaPatrulha.EstadoGuarda.PlayerEncontrado)
        {
            corAlvo = corPerseguindo;
        }
        else if (guarda.EstadoAtual == GuardaPatrulha.EstadoGuarda.Investigando)
        {
            corAlvo = corInvestigando;
        }

        corAtual = Color.Lerp(corAtual, corAlvo, velocidadeTrocaCor * Time.deltaTime);

        for (int i = 0; i < coresVertices.Length; i++)
        {
            coresVertices[i] = corAtual;
        }
    }

    private void GerarMalhaCone()
    {
        Vector2 origem = guarda.transform.position;
        Vector2 dirOlhar = guarda.DirecaoOlhar;
        float distanciaMax = guarda.distanciaVisao;
        float anguloTotal = guarda.anguloVisao;

        filtroObstaculos = new ContactFilter2D();
        filtroObstaculos.useTriggers = false;
        filtroObstaculos.useLayerMask = true;
        filtroObstaculos.SetLayerMask(guarda.layerObstaculos);

        float anguloCentral = Mathf.Atan2(dirOlhar.y, dirOlhar.x) * Mathf.Rad2Deg;
        float anguloInicial = anguloCentral + (anguloTotal * 0.5f);
        float passoAngulo = anguloTotal / resolucaoAtual;

        Vector3 origemMundo = new Vector3(origem.x, origem.y, transform.position.z);
        vertices[0] = transform.InverseTransformPoint(origemMundo);

        for (int i = 0; i <= resolucaoAtual; i++)
        {
            float angulo = (anguloInicial - (passoAngulo * i)) * Mathf.Deg2Rad;
            Vector2 direcaoRaio = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));

            float menorDistancia = distanciaMax;
            int quantidadeHits = Physics2D.Raycast(origem, direcaoRaio, filtroObstaculos, hitsBuffer, distanciaMax);

            for (int h = 0; h < quantidadeHits; h++)
            {
                Collider2D col = hitsBuffer[h].collider;
                if (col == null || col.gameObject == guarda.gameObject)
                    continue;

                // Ignora o Player para não recortar o cone ao avistá-lo
                if (col.GetComponentInParent<MovimentoMini>() != null)
                    continue;

                if (hitsBuffer[h].distance < menorDistancia)
                    menorDistancia = hitsBuffer[h].distance;
            }

            Vector3 pontoMundo = new Vector3(
                origem.x + direcaoRaio.x * menorDistancia,
                origem.y + direcaoRaio.y * menorDistancia,
                transform.position.z
            );
            vertices[i + 1] = transform.InverseTransformPoint(pontoMundo);
        }

        mesh.vertices = vertices;
        mesh.colors = coresVertices;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);

        if (materialCriado != null)
            Destroy(materialCriado);
    }
}