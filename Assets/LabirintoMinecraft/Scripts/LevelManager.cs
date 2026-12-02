using System.Collections;
using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Controla UMA fase: tempo regressivo, velocidade do player, audio (trilha + efeitos),
/// efeito de cada item e a troca de fase / Game Over.
/// Existe um LevelManager em cada cena de fase.
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Fase")]
    [Tooltip("0 = Fase1, 1 = Fase2, 2 = Fase3")]
    public int indiceFase;
    public string nomeFase = "Floresta";
    public float tempoInicial = 60f;
    [Tooltip("Pontos extras por segundo que sobrar ao passar de fase.")]
    public int bonusPorSegundo = 1;

    [Header("Velocidade do player")]
    public float velocidadeInicial = 6f;
    public float velocidadeMinima = 2f;
    public float velocidadeMaxima = 13f;

    [Header("Audio")]
    [Tooltip("Audio Source da trilha sonora (musica da fase, em loop).")]
    public AudioSource trilhaSonora;
    [Tooltip("Audio Source dos efeitos sonoros (som de cada item).")]
    public AudioSource efeitosSonoros;
    public float pitchInicial = 1f;
    public float aumentoPitch = 0.1f;
    public AudioClip somAlertaTempo;
    public AudioClip somPortal;

    [Header("Referencias da cena")]
    public GameUI ui;
    public ExitPortal portal;
    public PlayerController player;
    public CameraTremor cameraTremor;

    public float TempoRestante { get; private set; }
    public float Velocidade { get; private set; }
    public int DiamantesTotal { get; private set; }
    public int DiamantesRestantes { get; private set; }
    /// <summary>False quando a fase acabou (morreu, tempo zerou ou entrou no portal).</summary>
    public bool JogoAtivo { get; private set; } = true;

    int ultimoSegundoAlerta = -1;

    void Awake()
    {
        Instance = this;
        TempoRestante = tempoInicial;
        Velocidade = velocidadeInicial;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        GameManager.Instance.RegistrarInicioDaFase(indiceFase);

        foreach (Collectible c in Collectible.Todos)
            if (c.tipo == TipoItem.Ponto) DiamantesTotal++;
        DiamantesRestantes = DiamantesTotal;

        if (portal != null) portal.DefinirAberto(DiamantesRestantes == 0);

        if (trilhaSonora != null)
        {
            trilhaSonora.pitch = pitchInicial; // a musica sempre comeca com pitch 1
            trilhaSonora.loop = true;
            trilhaSonora.Play();
        }

        if (ui != null)
            ui.MostrarMensagem($"Fase {indiceFase + 1}: {nomeFase}\nColete os {DiamantesTotal} diamantes!", Color.white, 3f);
        AtualizarUI();
    }

    void Update()
    {
        if (!JogoAtivo) return;

        // ---------------- tempo regressivo
        TempoRestante -= Time.deltaTime;
        if (TempoRestante <= 10f)
        {
            int segundo = Mathf.CeilToInt(TempoRestante);
            if (segundo != ultimoSegundoAlerta && segundo > 0)
            {
                ultimoSegundoAlerta = segundo;
                TocarEfeito(somAlertaTempo);
            }
        }
        if (TempoRestante <= 0f)
        {
            TempoRestante = 0f;
            AtualizarUI();
            FimDeJogo("O tempo acabou!");
            return;
        }

        if (InputHelper.EscPressionado())
            GameManager.Instance.IrParaMenu();

        AtualizarUI();
    }

    // ------------------------------------------------------------------ itens
    /// <summary>Chamado pelo Collectible quando o player pega um item.</summary>
    public void ColetarItem(Collectible item)
    {
        if (!JogoAtivo) return;
        TocarEfeito(item.som);
        GameManager gm = GameManager.Instance;

        switch (item.tipo)
        {
            case TipoItem.Ponto:
                gm.AdicionarPontos(Mathf.RoundToInt(item.valor));
                DiamantesRestantes = Mathf.Max(0, DiamantesRestantes - 1);
                if (DiamantesRestantes == 0)
                {
                    if (portal != null) portal.DefinirAberto(true);
                    ui?.MostrarMensagem("Portal aberto! Va ate a saida!", new Color(0.8f, 0.5f, 1f), 2.5f);
                }
                else
                {
                    ui?.MostrarMensagem($"+{item.valor:0} pontos", new Color(0.4f, 1f, 0.95f));
                }
                break;

            case TipoItem.Vida:
                gm.AlterarVida(Mathf.RoundToInt(item.valor));
                ui?.MostrarMensagem($"+{item.valor:0} de vida", new Color(1f, 0.45f, 0.45f));
                break;

            case TipoItem.Velocidade:
                Velocidade = Mathf.Min(velocidadeMaxima, Velocidade + item.valor);
                // Requisito do trabalho: cada item de velocidade aumenta o pitch da musica em 0.1
                if (trilhaSonora != null) trilhaSonora.pitch += aumentoPitch;
                ui?.MostrarMensagem("Mais velocidade!", new Color(0.5f, 0.8f, 1f));
                break;

            case TipoItem.Tempo:
                TempoRestante += item.valor;
                ultimoSegundoAlerta = -1;
                ui?.MostrarMensagem($"+{item.valor:0} segundos", new Color(1f, 0.9f, 0.3f));
                break;

            case TipoItem.PerdeVida:
                ReceberDano(Mathf.RoundToInt(item.valor), "BOOM! TNT!");
                break;

            case TipoItem.PerdeVelocidade:
                Velocidade = Mathf.Max(velocidadeMinima, Velocidade - item.valor);
                // a musica volta a ficar mais lenta, mas nunca abaixo do pitch inicial (1)
                if (trilhaSonora != null)
                    trilhaSonora.pitch = Mathf.Max(pitchInicial, trilhaSonora.pitch - aumentoPitch);
                ui?.MostrarMensagem("Preso na teia! Mais lento...", new Color(0.8f, 0.8f, 0.8f));
                break;
        }
        AtualizarUI();
    }

    /// <summary>Dano vindo do Creeper.</summary>
    public void DanoInimigo(int dano, AudioClip som)
    {
        if (!JogoAtivo) return;
        TocarEfeito(som);
        ReceberDano(dano, "Um Creeper te acertou!");
    }

    void ReceberDano(int dano, string mensagem)
    {
        GameManager.Instance.AlterarVida(-dano);
        ui?.MostrarMensagem($"{mensagem}  -{dano} de vida", new Color(1f, 0.3f, 0.2f));
        ui?.PiscarDano();
        if (cameraTremor != null) cameraTremor.Tremer(0.35f, 0.4f);
        AtualizarUI();
        if (GameManager.Instance.Vida <= 0)
            FimDeJogo("Sua vida acabou!");
    }

    public void TocarEfeito(AudioClip clip)
    {
        if (clip != null && efeitosSonoros != null)
            efeitosSonoros.PlayOneShot(clip);
    }

    // ------------------------------------------------------------- fim da fase
    /// <summary>Chamado pelo portal quando o player entra nele aberto.</summary>
    public void PortalAlcancado()
    {
        if (!JogoAtivo) return;
        JogoAtivo = false;
        int bonus = Mathf.CeilToInt(TempoRestante) * bonusPorSegundo;
        GameManager.Instance.AdicionarPontos(bonus);
        TocarEfeito(somPortal);
        ui?.MostrarMensagem($"Fase concluida!\nBonus de tempo: +{bonus}", new Color(0.8f, 0.5f, 1f), 3f);
        AtualizarUI();
        StartCoroutine(TrocarCenaDepois(1.8f, () => GameManager.Instance.ProximaFase()));
    }

    void FimDeJogo(string motivo)
    {
        if (!JogoAtivo) return;
        JogoAtivo = false;
        if (trilhaSonora != null) trilhaSonora.Stop();
        ui?.MostrarMensagem(motivo, new Color(1f, 0.3f, 0.2f), 3f);
        StartCoroutine(TrocarCenaDepois(1.2f, () => GameManager.Instance.GameOver()));
    }

    IEnumerator TrocarCenaDepois(float segundos, System.Action acao)
    {
        yield return new WaitForSecondsRealtime(segundos);
        acao();
    }

    void AtualizarUI()
    {
        if (ui == null) return;
        GameManager gm = GameManager.Instance;
        ui.Atualizar(gm.Pontos, gm.Vida, GameManager.VidaMaxima, TempoRestante, Velocidade,
                     DiamantesTotal - DiamantesRestantes, DiamantesTotal, indiceFase + 1, nomeFase);
    }
}
}
