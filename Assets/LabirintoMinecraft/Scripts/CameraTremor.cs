using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// A camera e FIXA (visao top-down). Este script so faz ela tremer um pouco quando o player leva dano
/// e depois volta exatamente para a posicao original.
/// </summary>
public class CameraTremor : MonoBehaviour
{
    Vector3 posicaoOriginal;
    float tempoRestante;
    float duracao;
    float forca;

    void Awake()
    {
        posicaoOriginal = transform.localPosition;
    }

    public void Tremer(float intensidade, float segundos)
    {
        forca = intensidade;
        duracao = segundos;
        tempoRestante = segundos;
    }

    void LateUpdate()
    {
        if (tempoRestante <= 0f) return;
        tempoRestante -= Time.unscaledDeltaTime;
        if (tempoRestante <= 0f)
        {
            transform.localPosition = posicaoOriginal;
            return;
        }
        float f = forca * (tempoRestante / duracao);
        transform.localPosition = posicaoOriginal + (Vector3)(Random.insideUnitCircle * f);
    }
}
}
