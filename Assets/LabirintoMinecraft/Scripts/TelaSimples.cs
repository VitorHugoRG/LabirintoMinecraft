using UnityEngine;
using UnityEngine.UI;

namespace LabirintoMinecraft
{

/// <summary>
/// Telas de Menu, Game Over e Vitoria: fundo preto, texto, musica propria
/// e "Aperte ENTER para continuar".
/// </summary>
public class TelaSimples : MonoBehaviour
{
    public enum Tipo { Menu, GameOver, Vitoria }

    public Tipo tipo = Tipo.GameOver;
    public Text textoInfo;
    public Text textoPiscando;
    [Tooltip("Audio Source com a musica desta tela.")]
    public AudioSource musica;

    void Start()
    {
        if (musica != null)
        {
            musica.pitch = 1f;
            musica.Play();
        }

        if (textoInfo == null) return;
        GameManager gm = GameManager.Instance;
        switch (tipo)
        {
            case Tipo.GameOver:
                textoInfo.text = $"Voce chegou ate a Fase {gm.NumeroFase}\nPontuacao: {gm.Pontos}";
                break;
            case Tipo.Vitoria:
                textoInfo.text = $"Voce passou por todas as fases!\nPontuacao final: {gm.Pontos}";
                break;
        }
    }

    void Update()
    {
        if (textoPiscando != null)
            textoPiscando.enabled = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;

        if (InputHelper.EnterPressionado())
        {
            if (tipo == Tipo.GameOver)
                GameManager.Instance.ContinuarDaFaseAtual();
            else
                GameManager.Instance.NovoJogo();
        }
        else if (InputHelper.EscPressionado())
        {
            if (tipo == Tipo.Menu) Application.Quit();
            else GameManager.Instance.IrParaMenu();
        }
    }
}
}
