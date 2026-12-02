using System.Collections.Generic;
using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>Tipos de item que existem no labirinto.</summary>
public enum TipoItem
{
    Ponto,           // Diamante: soma pontos (precisa pegar todos para abrir o portal)
    Vida,            // Maca: recupera vida
    Velocidade,      // Pocao: aumenta a velocidade (e o pitch da musica em 0.1)
    Tempo,           // Relogio: ganha segundos
    PerdeVida,       // TNT: tira vida
    PerdeVelocidade  // Teia de aranha: deixa mais lento
}

/// <summary>
/// Item coletavel. Fica girando/flutuando e, quando o Player encosta (trigger),
/// avisa o LevelManager, que aplica o efeito e toca o som do item.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Collectible : MonoBehaviour
{
    /// <summary>Lista de todos os itens ativos na cena (usada para contar os diamantes).</summary>
    public static readonly List<Collectible> Todos = new List<Collectible>();

    public TipoItem tipo = TipoItem.Ponto;
    [Tooltip("Quanto o item soma/tira (pontos, vida, segundos ou velocidade).")]
    public float valor = 10f;
    [Tooltip("Efeito sonoro tocado ao coletar.")]
    public AudioClip som;

    [Header("Animacao")]
    public Transform visual;
    public float velocidadeGiro = 90f;
    public float alturaFlutuar = 0.15f;

    Vector3 posicaoBase;
    float faseAnimacao;
    bool coletado;

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }

    void Start()
    {
        if (visual != null) posicaoBase = visual.localPosition;
        faseAnimacao = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (visual == null) return;
        visual.Rotate(0f, velocidadeGiro * Time.deltaTime, 0f, Space.World);
        visual.localPosition = posicaoBase + Vector3.up * Mathf.Sin(Time.time * 2.5f + faseAnimacao) * alturaFlutuar;
    }

    void OnTriggerEnter(Collider other)
    {
        if (coletado || !other.CompareTag("Player")) return;
        coletado = true;

        if (LevelManager.Instance != null)
            LevelManager.Instance.ColetarItem(this);

        Destroy(gameObject);
    }
}
}
