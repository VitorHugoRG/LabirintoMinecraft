using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Inimigo que patrulha um corredor indo e voltando entre dois pontos.
/// Encostar nele tira vida (com um tempo de recarga para nao tirar vida todo frame).
/// </summary>
[RequireComponent(typeof(Collider))]
public class CreeperEnemy : MonoBehaviour
{
    public Vector3 pontoA;
    public Vector3 pontoB;
    public float velocidade = 2.2f;
    public int dano = 20;
    public float recarga = 1.5f;
    public AudioClip somDano;
    public Transform visual;

    bool indoParaB = true;
    float proximoDano;
    float ciclo;

    void Update()
    {
        if (LevelManager.Instance != null && !LevelManager.Instance.JogoAtivo) return;

        Vector3 alvo = indoParaB ? pontoB : pontoA;
        Vector3 posicao = Vector3.MoveTowards(transform.position, alvo, velocidade * Time.deltaTime);
        Vector3 direcao = alvo - transform.position;
        transform.position = posicao;

        if (direcao.sqrMagnitude > 0.0001f)
        {
            direcao.y = 0f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direcao), 10f * Time.deltaTime);
        }
        if ((transform.position - alvo).sqrMagnitude < 0.0025f) indoParaB = !indoParaB;

        if (visual != null)
        {
            ciclo += Time.deltaTime * 9f;
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(ciclo) * 5f);
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time < proximoDano) return;
        proximoDano = Time.time + recarga;
        if (LevelManager.Instance != null) LevelManager.Instance.DanoInimigo(dano, somDano);
    }
}
}
