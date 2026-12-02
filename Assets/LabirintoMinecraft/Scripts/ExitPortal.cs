using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Portal de saida da fase. Fica trancado (escuro) ate o player pegar todos os diamantes.
/// Aberto, fica roxo e brilhando; ao entrar nele a fase termina.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ExitPortal : MonoBehaviour
{
    public Renderer superficie;
    public Material materialTrancado;
    public Material materialAberto;
    public Light luz;
    public AudioClip somTrancado;

    public bool Aberto { get; private set; }

    float proximoAviso;
    Vector3 escalaSuperficie;

    void Awake()
    {
        if (superficie != null) escalaSuperficie = superficie.transform.localScale;
    }

    public void DefinirAberto(bool aberto)
    {
        Aberto = aberto;
        if (superficie != null) superficie.sharedMaterial = aberto ? materialAberto : materialTrancado;
        if (luz != null) luz.enabled = aberto;
    }

    void Update()
    {
        if (!Aberto || superficie == null) return;
        // "respira" para chamar atencao
        float s = 1f + Mathf.Sin(Time.time * 4f) * 0.04f;
        superficie.transform.localScale = new Vector3(escalaSuperficie.x * s, escalaSuperficie.y * s, escalaSuperficie.z);
        if (luz != null) luz.intensity = 2f + Mathf.Sin(Time.time * 4f) * 0.6f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || LevelManager.Instance == null) return;

        if (Aberto)
        {
            LevelManager.Instance.PortalAlcancado();
        }
        else if (Time.time >= proximoAviso)
        {
            proximoAviso = Time.time + 1f;
            LevelManager.Instance.TocarEfeito(somTrancado);
            int faltam = LevelManager.Instance.DiamantesRestantes;
            if (LevelManager.Instance.ui != null)
                LevelManager.Instance.ui.MostrarMensagem($"Portal trancado! Faltam {faltam} diamantes", Color.white);
        }
    }
}
}
