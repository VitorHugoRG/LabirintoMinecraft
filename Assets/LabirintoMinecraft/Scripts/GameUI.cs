using UnityEngine;
using UnityEngine.UI;

namespace LabirintoMinecraft
{

/// <summary>
/// Interface do jogo: pontos, tempo, velocidade, diamantes e a vida (Slider estilo "life").
/// Tambem mostra mensagens rapidas no meio da tela e pisca vermelho quando leva dano.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Textos")]
    public Text textoPontos;
    public Text textoTempo;
    public Text textoVelocidade;
    public Text textoDiamantes;
    public Text textoFase;
    public Text textoVida;
    public Text textoMensagem;

    [Header("Vida (Slider)")]
    public Slider sliderVida;
    public Image preenchimentoVida;
    public Color corVidaCheia = new Color(0.2f, 0.85f, 0.25f);
    public Color corVidaBaixa = new Color(0.9f, 0.15f, 0.15f);

    [Header("Efeitos")]
    public Image flashDano;

    float tempoMensagem;
    float alphaFlash;

    public void Atualizar(int pontos, int vida, int vidaMaxima, float tempo, float velocidade,
                          int diamantesPegos, int diamantesTotal, int numeroFase, string nomeFase)
    {
        if (textoPontos != null) textoPontos.text = $"PONTOS: {pontos}";
        if (textoTempo != null)
        {
            textoTempo.text = $"TEMPO: {Mathf.CeilToInt(tempo)}s";
            // nos ultimos 10 segundos o tempo fica vermelho piscando
            bool urgente = tempo <= 10f && Mathf.FloorToInt(Time.time * 4f) % 2 == 0;
            textoTempo.color = urgente ? new Color(1f, 0.25f, 0.2f) : Color.white;
        }
        if (textoVelocidade != null) textoVelocidade.text = $"VELOCIDADE: {velocidade:0.0}";
        if (textoDiamantes != null) textoDiamantes.text = $"DIAMANTES: {diamantesPegos}/{diamantesTotal}";
        if (textoFase != null) textoFase.text = $"FASE {numeroFase} - {nomeFase.ToUpper()}";
        if (textoVida != null) textoVida.text = $"VIDA {vida}/{vidaMaxima}";

        if (sliderVida != null)
        {
            sliderVida.maxValue = vidaMaxima;
            sliderVida.value = vida;
        }
        if (preenchimentoVida != null)
            preenchimentoVida.color = Color.Lerp(corVidaBaixa, corVidaCheia, vida / (float)vidaMaxima);
    }

    public void MostrarMensagem(string texto, Color cor, float duracao = 1.5f)
    {
        if (textoMensagem == null) return;
        textoMensagem.text = texto;
        textoMensagem.color = cor;
        tempoMensagem = duracao;
    }

    public void PiscarDano()
    {
        alphaFlash = 0.45f;
    }

    void Update()
    {
        if (textoMensagem != null)
        {
            tempoMensagem -= Time.unscaledDeltaTime;
            Color c = textoMensagem.color;
            c.a = Mathf.Clamp01(tempoMensagem * 2f);
            textoMensagem.color = c;
        }
        if (flashDano != null)
        {
            alphaFlash = Mathf.MoveTowards(alphaFlash, 0f, Time.unscaledDeltaTime);
            flashDano.color = new Color(1f, 0f, 0f, alphaFlash);
        }
    }
}
}
