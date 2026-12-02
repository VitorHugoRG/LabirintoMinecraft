using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LabirintoMinecraft
{

/// <summary>
/// Modo de TESTE para quem nao tem oculos de VR. Liga sozinho quando nenhum oculos esta conectado
/// e nao existe simulador do XR Interaction Toolkit na cena.
///   WASD = andar | mouse = olhar | E = pegar / soltar | clique esquerdo = arremessar | F2 = liga/desliga
/// Com o oculos conectado ele fica desligado e o jogo usa as maos do VR normalmente.
/// </summary>
public class ModoTesteSemVR : MonoBehaviour
{
    public Transform xrOrigin;
    public float velocidade = 3f;
    public float sensibilidade = 0.15f;
    public float distanciaPegar = 3.5f;
    public float forcaArremesso = 9f;

    bool ativo;
    Camera cam;
    Transform pivoOlhar;          // "Camera Offset" (pai da camera): gira para cima/baixo sem brigar com o rastreamento
    CharacterController cc;
    float pitch, quedaY;
    Rigidbody segurado;
    readonly List<Collider> collidersSegurado = new List<Collider>();

    void Start()
    {
        if (xrOrigin == null)
        {
            foreach (MonoBehaviour mb in TodosOsScripts())
                if (mb.GetType().Name == "XROrigin" || mb.GetType().Name == "XRRig") { xrOrigin = mb.transform; break; }
        }
        if (xrOrigin != null) cam = xrOrigin.GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null || xrOrigin == null) { enabled = false; return; }
        pivoOlhar = cam.transform.parent != null && cam.transform.parent != xrOrigin ? cam.transform.parent : cam.transform;
        cc = xrOrigin.GetComponent<CharacterController>();

        bool temSimulador = false;
        foreach (MonoBehaviour mb in TodosOsScripts())
            if (mb.GetType().Name.Contains("Simulator")) { temSimulador = true; break; }

        ativo = !XRSettings.isDeviceActive && !temSimulador;
        if (ativo)
        {
            // camera na altura dos olhos (sem oculos nao ha rastreamento de altura)
            if (pivoOlhar != cam.transform && pivoOlhar.localPosition.y < 0.5f)
                pivoOlhar.localPosition = new Vector3(pivoOlhar.localPosition.x, 1.6f, pivoOlhar.localPosition.z);
            Debug.Log("[Labirinto Minecraft VR] Modo teste SEM oculos ligado: WASD anda, mouse olha, E pega/solta, clique arremessa, F2 desliga.");
        }
    }

    static MonoBehaviour[] TodosOsScripts()
    {
#if UNITY_2023_1_OR_NEWER
        return FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
#else
        return FindObjectsOfType<MonoBehaviour>();
#endif
    }

    void Update()
    {
        if (Tecla(2)) { ativo = !ativo; if (!ativo) Soltar(Vector3.zero); }
        if (!ativo) { if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None; return; }

        if (Cursor.lockState != CursorLockMode.Locked && CliqueEsquerdo()) { Cursor.lockState = CursorLockMode.Locked; return; }
        if (EscPressionado()) Cursor.lockState = CursorLockMode.None;

        // ---- olhar
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = DeltaMouse() * sensibilidade;
            xrOrigin.Rotate(0f, d.x, 0f, Space.World);
            pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            pivoOlhar.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // ---- andar (na direcao em que a camera olha, sem subir/descer)
        Vector2 mov = InputHelper.Movimento();
        Vector3 frente = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        Vector3 direita = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        Vector3 passo = (frente * mov.y + direita * mov.x) * velocidade;
        if (cc != null && cc.enabled)
        {
            quedaY = cc.isGrounded ? -1f : quedaY - 9.81f * Time.deltaTime;
            cc.Move((passo + Vector3.up * quedaY) * Time.deltaTime);
        }
        else xrOrigin.position += passo * Time.deltaTime;

        // ---- pegar / soltar / arremessar
        if (Tecla(0))
        {
            if (segurado != null) Soltar(cam.transform.forward * 1.5f);
            else Pegar();
        }
        else if (segurado != null && CliqueEsquerdo())
            Soltar(cam.transform.forward * forcaArremesso + Vector3.up * 1.5f);
    }

    void LateUpdate()
    {
        if (segurado == null) return;
        segurado.transform.position = cam.transform.position + cam.transform.forward * 0.8f - cam.transform.up * 0.25f;
    }

    void Pegar()
    {
        Ray raio = new Ray(cam.transform.position, cam.transform.forward);
        foreach (RaycastHit hit in Physics.SphereCastAll(raio, 0.25f, distanciaPegar, ~0, QueryTriggerInteraction.Ignore))
        {
            ItemVR item = hit.collider.GetComponentInParent<ItemVR>();
            if (item == null || item.depositado) continue;
            segurado = item.GetComponent<Rigidbody>();
            segurado.isKinematic = true;
            collidersSegurado.Clear();
            collidersSegurado.AddRange(item.GetComponentsInChildren<Collider>());
            // nao empurra o proprio jogador enquanto carrega
            foreach (Collider c in collidersSegurado) if (cc != null) Physics.IgnoreCollision(c, cc, true);
            return;
        }
    }

    void Soltar(Vector3 velocidadeSaida)
    {
        if (segurado == null) { segurado = null; return; }
        segurado.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
        segurado.linearVelocity = velocidadeSaida;
#else
        segurado.velocity = velocidadeSaida;
#endif
        foreach (Collider c in collidersSegurado) if (c != null && cc != null) Physics.IgnoreCollision(c, cc, false);
        collidersSegurado.Clear();
        segurado = null;
    }

    void OnGUI()
    {
        if (!ativo) return;
        float x = Screen.width / 2f, y = Screen.height / 2f;
        GUI.Label(new Rect(x - 6, y - 12, 20, 24), "+");
        string ajuda = Cursor.lockState == CursorLockMode.Locked
            ? (segurado != null ? "E = soltar | clique = ARREMESSAR | Esc = soltar o mouse"
                                : "WASD = andar | mouse = olhar | E = pegar item mirado | F2 = desligar modo teste")
            : "MODO TESTE SEM VR: clique na tela para comecar";
        GUI.Box(new Rect(10, 10, 470, 26), ajuda);
    }

    // ---------------------------------------------------------------- entrada (Input System novo ou antigo)
    // 0 = E, 2 = F2
    static bool Tecla(int qual)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        return qual == 0 ? k.eKey.wasPressedThisFrame : k.f2Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(qual == 0 ? KeyCode.E : KeyCode.F2);
#endif
    }

    static bool CliqueEsquerdo()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    static bool EscPressionado()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static Vector2 DeltaMouse()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
    }
}
}
