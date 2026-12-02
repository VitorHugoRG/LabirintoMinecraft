using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LabirintoMinecraft
{

/// <summary>
/// Le o teclado funcionando tanto com o Input System novo quanto com o Input Manager antigo.
/// (Projetos novos da Unity 6 usam o Input System novo por padrao; versoes antigas usam o Input Manager.)
/// </summary>
public static class InputHelper
{
    /// <summary>Direcao de movimento: WASD ou setas. X = esquerda/direita, Y = frente/tras.</summary>
    public static Vector2 Movimento()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = 0f, y = 0f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    /// <summary>True no frame em que o jogador apertou Enter.</summary>
    public static bool EnterPressionado()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    /// <summary>True no frame em que o jogador apertou Esc.</summary>
    public static bool EscPressionado()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        return k != null && k.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
}
