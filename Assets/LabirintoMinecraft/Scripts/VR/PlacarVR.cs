using UnityEngine;
using UnityEngine.UI;

namespace LabirintoMinecraft
{

/// <summary>
/// Pontuacao da versao VR. Guarda os pontos e atualiza os placares (Canvas em World Space) da cena.
/// </summary>
public class PlacarVR : MonoBehaviour
{
    public static PlacarVR Instance { get; private set; }

    [Tooltip("Textos (Canvas World Space) que mostram a pontuacao.")]
    public Text[] textosPlacar;
    public int diamantesTotal;

    public int Pontos { get; private set; }
    public int DiamantesDepositados { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        Atualizar();
    }

    public void Adicionar(int pontos, bool ehDiamante)
    {
        // nenhum item tira pontos
        if (pontos > 0) Pontos += pontos;
        if (ehDiamante) DiamantesDepositados++;
        Atualizar();
    }

    void Atualizar()
    {
        string texto = $"PONTOS: {Pontos}\nDIAMANTES: {DiamantesDepositados}/{diamantesTotal}";
        if (diamantesTotal > 0 && DiamantesDepositados >= diamantesTotal)
            texto += "\nVOCE PEGOU TODOS!";
        foreach (Text t in textosPlacar)
            if (t != null) t.text = texto;
    }
}
}
