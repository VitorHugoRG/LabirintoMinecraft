using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Movimento do personagem (WASD / setas) com CharacterController.
/// A velocidade vem do LevelManager (os itens de velocidade/teia alteram ela).
/// Tambem faz uma animacao simples de andar (balanco) no modelo 3D.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Tooltip("Objeto filho com o modelo 3D (usado na animacao de andar).")]
    public Transform visual;
    public float velocidadeGiro = 14f;
    public float gravidade = -25f;

    CharacterController controller;
    float velocidadeVertical;
    float cicloPasso;
    Vector3 posicaoVisual;
    Quaternion rotacaoVisual;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (visual != null)
        {
            posicaoVisual = visual.localPosition;
            rotacaoVisual = visual.localRotation;
        }
    }

    void Update()
    {
        LevelManager lm = LevelManager.Instance;
        bool podeMover = lm == null || lm.JogoAtivo;
        float velocidade = lm != null ? lm.Velocidade : 6f;

        // Camera fixa olhando para +Z: W anda para "cima" da tela, D para a direita.
        Vector2 entrada = podeMover ? InputHelper.Movimento() : Vector2.zero;
        Vector3 direcao = new Vector3(entrada.x, 0f, entrada.y);
        if (direcao.sqrMagnitude > 1f) direcao.Normalize();

        // gravidade (mantem o player encostado no chao)
        if (controller.isGrounded && velocidadeVertical < 0f) velocidadeVertical = -2f;
        velocidadeVertical += gravidade * Time.deltaTime;

        Vector3 movimento = direcao * velocidade + Vector3.up * velocidadeVertical;
        controller.Move(movimento * Time.deltaTime);

        bool andando = direcao.sqrMagnitude > 0.01f;
        if (andando)
        {
            Quaternion alvo = Quaternion.LookRotation(direcao);
            transform.rotation = Quaternion.Slerp(transform.rotation, alvo, velocidadeGiro * Time.deltaTime);
            cicloPasso += Time.deltaTime * (4f + velocidade * 1.2f);
        }
        else
        {
            cicloPasso = 0f;
        }
        AnimarVisual(andando);
    }

    void AnimarVisual(bool andando)
    {
        if (visual == null) return;
        float pulo = andando ? Mathf.Abs(Mathf.Sin(cicloPasso)) * 0.12f : 0f;
        float inclinacao = andando ? Mathf.Sin(cicloPasso) * 7f : 0f;
        visual.localPosition = Vector3.Lerp(visual.localPosition, posicaoVisual + Vector3.up * pulo, 20f * Time.deltaTime);
        visual.localRotation = Quaternion.Slerp(visual.localRotation, rotacaoVisual * Quaternion.Euler(0f, 0f, inclinacao), 20f * Time.deltaTime);
    }
}
}
