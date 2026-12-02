using System.IO;
using UnityEditor;
using UnityEngine;

namespace LabirintoMinecraft
{

/// <summary>
/// Na PRIMEIRA vez que o projeto e aberto na Unity, as cenas ainda nao existem (elas sao criadas pelo
/// GeradorDoJogo). Este script percebe isso e roda o gerador sozinho, assim que a Unity termina de
/// importar os arquivos. Depois disso ele nao faz mais nada.
/// </summary>
[InitializeOnLoad]
static class GeradorAutomatico
{
    const string ChaveSessao = "LabirintoMinecraft.AutoGeracaoFeita";
    const string Textura = "Assets/LabirintoMinecraft/Texturas/grama.png";
    static int esperas;

    static GeradorAutomatico()
    {
        if (Application.isBatchMode || SessionState.GetBool(ChaveSessao, false)) return;
        // Projeto de VR (Avaliacao IV): nao gera as cenas do jogo 2D; la usa-se o menu "VR: Montar Fase 1"
        if (System.Type.GetType("Unity.XR.CoreUtils.XROrigin, Unity.XR.CoreUtils") != null) return;
        EditorApplication.update += Verificar;
    }

    static void Verificar()
    {
        // espera a Unity terminar de compilar/importar e nao estar em Play
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        // espera mais alguns frames ate a textura ter sido importada (projeto acabando de abrir)
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(Textura) == null && esperas++ < 600)
            return;

        EditorApplication.update -= Verificar;
        SessionState.SetBool(ChaveSessao, true);

        if (File.Exists(GeradorDoJogo.CaminhoCenaMenu)) return; // ja foi gerado antes

        Debug.Log("[Labirinto Minecraft] Primeira abertura do projeto: gerando cenas, prefabs e materiais...");
        try
        {
            GeradorDoJogo.Gerar(true);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Labirinto Minecraft] Erro ao gerar o jogo automaticamente. " +
                           "Tente pelo menu Labirinto Minecraft > Gerar Jogo Completo.\n" + e);
        }
    }
}
}
