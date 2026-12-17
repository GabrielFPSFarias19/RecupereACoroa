using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GerenciadorUI : MonoBehaviour
{
    private enum EstadoJogo
    {
        Abertura,
        Jogando,
        Pausado,
        Vitoria
    }

    [Header("1. Painéis da Interface")]
    public GameObject painelAbertura;
    public GameObject painelPausa;
    public GameObject painelVitoria;
    [Tooltip("Opcional: objeto que agrupa a barra de stamina e elementos do jogo.")]
    public GameObject hudJogo;

    [Header("2. Teclas de Pausa")]
    public KeyCode teclaPausa = KeyCode.Escape;
    public KeyCode teclaPausaAlternativa = KeyCode.P;

    private EstadoJogo estadoAtual = EstadoJogo.Abertura;
    private static bool iniciarDiretoAoRecarregar = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstadoEstatico()
    {
        iniciarDiretoAoRecarregar = false;
    }

    void Start()
    {
        if (iniciarDiretoAoRecarregar)
        {
            iniciarDiretoAoRecarregar = false;
            IniciarJogo();
        }
        else
        {
            MostrarAbertura();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaPausa) || Input.GetKeyDown(teclaPausaAlternativa))
        {
            if (estadoAtual == EstadoJogo.Jogando)
                PausarJogo();
            else if (estadoAtual == EstadoJogo.Pausado)
                RetomarJogo();
        }
    }

    public void MostrarAbertura()
    {
        estadoAtual = EstadoJogo.Abertura;
        Time.timeScale = 0f;
        AtualizarPaineis();
    }

    public void IniciarJogo()
    {
        estadoAtual = EstadoJogo.Jogando;
        Time.timeScale = 1f;
        AtualizarPaineis();
        LimparSelecaoUI();
    }

    public void PausarJogo()
    {
        if (estadoAtual != EstadoJogo.Jogando) return;

        estadoAtual = EstadoJogo.Pausado;
        Time.timeScale = 0f;
        AtualizarPaineis();
    }

    public void RetomarJogo()
    {
        if (estadoAtual != EstadoJogo.Pausado) return;

        estadoAtual = EstadoJogo.Jogando;
        Time.timeScale = 1f;
        AtualizarPaineis();
        LimparSelecaoUI();
    }

    public void MostrarVitoria()
    {
        if (estadoAtual == EstadoJogo.Vitoria) return;

        estadoAtual = EstadoJogo.Vitoria;
        Time.timeScale = 0f;
        AtualizarPaineis();
    }

    public void ReiniciarNivel()
    {
        iniciarDiretoAoRecarregar = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void VoltarParaAbertura()
    {
        iniciarDiretoAoRecarregar = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SairDoJogo()
    {
        Debug.Log("Saindo do jogo...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void AtualizarPaineis()
    {
        if (painelAbertura != null) painelAbertura.SetActive(estadoAtual == EstadoJogo.Abertura);
        if (painelPausa != null) painelPausa.SetActive(estadoAtual == EstadoJogo.Pausado);
        if (painelVitoria != null) painelVitoria.SetActive(estadoAtual == EstadoJogo.Vitoria);
        if (hudJogo != null) hudJogo.SetActive(estadoAtual == EstadoJogo.Jogando);
    }

    private void LimparSelecaoUI()
    {
        // Evita que apertar Espaço para pular acione novamente o último botão clicado
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}