using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Bau de entrega da versao VR. Quando um item entra na area (trigger) do bau, soma os pontos,
/// toca o efeito sonoro do item e o item some. TNT jogada no bau explode (sem tirar pontos).
/// </summary>
[RequireComponent(typeof(Collider))]
public class BauDeposito : MonoBehaviour
{
    [Tooltip("Audio Source dos efeitos sonoros do bau.")]
    public AudioSource efeitos;

    void OnTriggerEnter(Collider other)
    {
        ItemVR item = other.GetComponentInParent<ItemVR>();
        if (item == null || item.depositado) return;

        if (item.explodeAoBater)
        {
            item.Explodir();
            return;
        }

        item.depositado = true;
        if (efeitos != null && item.somDeposito != null) efeitos.PlayOneShot(item.somDeposito);
        if (PlacarVR.Instance != null) PlacarVR.Instance.Adicionar(item.pontos, item.tipo == TipoItem.Ponto);
        item.Sumir();
    }
}
}
