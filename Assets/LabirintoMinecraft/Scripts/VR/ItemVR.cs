using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Item fisico da versao VR. O jogador pega com a mao (XR Grab Interactable) e pode arremessar.
/// Colocado/jogado dentro do bau, vira pontos. A TNT explode se bater forte em algo.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ItemVR : MonoBehaviour
{
    public TipoItem tipo = TipoItem.Ponto;
    [Tooltip("Pontos ganhos ao colocar este item no bau.")]
    public int pontos = 10;
    [Tooltip("Som tocado quando o item entra no bau.")]
    public AudioClip somDeposito;

    [Header("TNT")]
    public bool explodeAoBater;
    public float velocidadeParaExplodir = 5f;
    public float raioExplosao = 3f;
    public float forcaExplosao = 600f;
    public AudioClip somExplosao;

    [HideInInspector] public bool depositado;

    Vector3 posicaoInicial;
    Quaternion rotacaoInicial;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        posicaoInicial = transform.position;
        rotacaoInicial = transform.rotation;
    }

    void Update()
    {
        // caiu para fora do mapa: volta para o lugar de origem
        if (transform.position.y < -10f)
        {
            rb.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(posicaoInicial, rotacaoInicial);
        }
    }

    void OnCollisionEnter(Collision colisao)
    {
        if (!explodeAoBater || depositado) return;
        if (colisao.relativeVelocity.magnitude >= velocidadeParaExplodir)
            Explodir();
    }

    public void Explodir()
    {
        if (depositado) return;
        depositado = true;
        if (somExplosao != null) AudioSource.PlayClipAtPoint(somExplosao, transform.position, 1f);

        // empurra os objetos fisicos em volta
        foreach (Collider c in Physics.OverlapSphere(transform.position, raioExplosao))
        {
            Rigidbody outro = c.attachedRigidbody;
            if (outro != null && outro != rb && !outro.isKinematic)
                outro.AddExplosionForce(forcaExplosao, transform.position, raioExplosao, 0.5f);
        }
        Sumir();
    }

    /// <summary>Desativa antes de destruir, assim a mao do jogador solta o item sem erro.</summary>
    public void Sumir()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
}
