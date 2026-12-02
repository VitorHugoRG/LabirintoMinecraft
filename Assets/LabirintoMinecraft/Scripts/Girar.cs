using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>Gira o objeto continuamente (usado nos modelos da tela de menu).</summary>
public class Girar : MonoBehaviour
{
    public float grausPorSegundo = 45f;

    void Update()
    {
        transform.Rotate(0f, grausPorSegundo * Time.deltaTime, 0f, Space.World);
    }
}
}
