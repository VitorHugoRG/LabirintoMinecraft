using UnityEngine;
using UnityEngine.SceneManagement;

namespace LabirintoMinecraft
{

/// <summary>
/// Guarda o que precisa sobreviver entre as cenas (pontos e vida) e faz a troca de cenas.
/// Usa o padrao Singleton + DontDestroyOnLoad: existe um so GameManager durante o jogo todo.
/// </summary>
public class GameManager : MonoBehaviour
{
    public const int VidaMaxima = 100;

    public static readonly string[] Fases = { "Fase1", "Fase2", "Fase3" };
    public const string CenaMenu = "Menu";
    public const string CenaGameOver = "GameOver";
    public const string CenaVitoria = "Vitoria";

    static GameManager instancia;

    /// <summary>Acesso global. Se ainda nao existir (ex.: deu Play direto na Fase2), cria um.</summary>
    public static GameManager Instance
    {
        get
        {
            if (instancia == null)
                new GameObject("GameManager").AddComponent<GameManager>(); // o Awake preenche a instancia
            return instancia;
        }
    }

    public int Pontos { get; private set; }
    public int Vida { get; private set; } = VidaMaxima;
    public int IndiceFase { get; private set; }
    public int NumeroFase => IndiceFase + 1;

    int pontosNoInicioDaFase;

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Chamado pelo LevelManager quando uma fase comeca.</summary>
    public void RegistrarInicioDaFase(int indice)
    {
        IndiceFase = indice;
        pontosNoInicioDaFase = Pontos;
    }

    public void AdicionarPontos(int quantidade)
    {
        // Nenhum item tira pontos: so aceitamos valores positivos.
        if (quantidade > 0) Pontos += quantidade;
    }

    public void AlterarVida(int delta)
    {
        Vida = Mathf.Clamp(Vida + delta, 0, VidaMaxima);
    }

    // ---------------------------------------------------------------- troca de cenas
    public void NovoJogo()
    {
        Pontos = 0;
        Vida = VidaMaxima;
        CarregarFase(0);
    }

    /// <summary>Usado na tela de Game Over: tenta a mesma fase de novo, com vida cheia.</summary>
    public void ContinuarDaFaseAtual()
    {
        Pontos = pontosNoInicioDaFase;
        Vida = VidaMaxima;
        CarregarFase(IndiceFase);
    }

    public void CarregarFase(int indice)
    {
        IndiceFase = Mathf.Clamp(indice, 0, Fases.Length - 1);
        SceneManager.LoadScene(Fases[IndiceFase]);
    }

    public void ProximaFase()
    {
        if (IndiceFase + 1 < Fases.Length)
            CarregarFase(IndiceFase + 1);
        else
            SceneManager.LoadScene(CenaVitoria);
    }

    public void GameOver()
    {
        SceneManager.LoadScene(CenaGameOver);
    }

    public void IrParaMenu()
    {
        SceneManager.LoadScene(CenaMenu);
    }
}
}
