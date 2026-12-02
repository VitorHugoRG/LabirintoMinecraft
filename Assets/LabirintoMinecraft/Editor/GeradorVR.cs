using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LabirintoMinecraft
{

/// <summary>
/// Avaliacao IV - converte a Fase 1 (Floresta) para Realidade Virtual DENTRO da cena do template VR da Unity.
///
/// Como usar: abra a cena de exemplo do template VR (a que tem o "XR Origin"), salve uma copia
/// (ex.: Fase1_VR) e clique em  Labirinto Minecraft > VR: Montar Fase 1 na cena aberta.
///
/// O que ele faz:
///  - monta o labirinto da Fase 1 (paredes, chao, arvores, tochas, flores, creepers);
///  - coloca os itens (diamante, maca, pocao, relogio, TNT) em pedestais, como objetos FISICOS que a mao
///    do jogador pega e arremessa (componente XR Grab Interactable do XR Interaction Toolkit);
///  - coloca baus de entrega: item dentro do bau = pontos + efeito sonoro;
///  - placares (Canvas World Space), musica de fundo e chao com teleporte;
///  - leva o XR Origin (o jogador) para o inicio do labirinto.
/// Os tipos do XR Interaction Toolkit sao procurados pelo nome, entao funciona nas versoes 2.x e 3.x.
/// </summary>
public static partial class GeradorDoJogo
{
    const string RaizVR = "Labirinto_VR";
    public const string CaminhoCenaVR = "Assets/LabirintoMinecraft/Cenas/Fase1_VR.unity";
    static readonly Vector3 DeslocamentoVR = new Vector3(0f, 0f, 80f); // longe do cenario de exemplo do template

    [MenuItem("Labirinto Minecraft/VR: Montar Fase 1 na cena aberta", priority = 20)]
    public static void MontarFaseVR()
    {
        Type tipoGrab = AcharTipo("XRGrabInteractable");
        if (tipoGrab == null)
        {
            EditorUtility.DisplayDialog("Labirinto Minecraft VR",
                "Este projeto NAO tem o kit de VR (XR Interaction Toolkit).\n\n" +
                "Opcao 1: crie um projeto novo no Unity Hub com o template VR e copie a pasta LabirintoMinecraft para o Assets dele.\n\n" +
                "Opcao 2: neste projeto, abra Window > Package Manager > Unity Registry, instale 'XR Interaction Toolkit' " +
                "e, na aba Samples dele, importe 'Starter Assets'. Depois rode este menu de novo.", "OK");
            return;
        }

        Transform xrOrigin = AcharXROrigin();
        if (xrOrigin == null)
        {
            // nao tem XR Origin na cena aberta: cria uma cena VR nova com o XR Origin do template / Starter Assets
            GameObject prefabOrigin = AcharPrefabXROrigin();
            if (prefabOrigin == null)
            {
                EditorUtility.DisplayDialog("Labirinto Minecraft VR",
                    "Nao achei nenhum XR Origin no projeto.\n\nAbra Window > Package Manager > XR Interaction Toolkit > aba Samples " +
                    "e importe 'Starter Assets'. Depois rode este menu de novo.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var novaCena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (GameObject raiz in novaCena.GetRootGameObjects())
                if (raiz.GetComponent<Camera>() != null) UnityEngine.Object.DestroyImmediate(raiz); // o XR Origin ja tem camera
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(prefabOrigin);
            xrOrigin = AcharXROrigin() ?? origin.transform;
            System.IO.Directory.CreateDirectory("Assets/LabirintoMinecraft/Cenas");
            EditorSceneManager.SaveScene(novaCena, CaminhoCenaVR);
            Debug.Log("[Labirinto Minecraft VR] Cena nova criada em " + CaminhoCenaVR + " com o prefab " + AssetDatabase.GetAssetPath(prefabOrigin));
        }

        GarantirInputActionManager();

        try
        {
            EditorUtility.DisplayProgressBar("Labirinto Minecraft VR", "Preparando materiais e prefabs...", 0.2f);
            foreach (string p in new[] { PastaMateriais, PastaPrefabs, PastaMalhas })
                System.IO.Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
            ConfigurarTexturas();
            fonte = CarregarFonte();
            CriarMateriais();
            CriarPrefabs(); // reaproveita arvore, tocha, flor e creeper do Trabalho II

            // apaga uma montagem anterior, se houver
            var cena = EditorSceneManager.GetActiveScene();
            foreach (GameObject raiz in cena.GetRootGameObjects())
                if (raiz.name == RaizVR) UnityEngine.Object.DestroyImmediate(raiz);

            EditorUtility.DisplayProgressBar("Labirinto Minecraft VR", "Montando o labirinto...", 0.5f);
            MontarLabirintoVR(Fases[0], xrOrigin, tipoGrab);

            EditorSceneManager.MarkSceneDirty(cena);
            if (!string.IsNullOrEmpty(cena.path)) EditorSceneManager.SaveScene(cena);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log("[Labirinto Minecraft VR] Fase 1 montada. Salve a cena (Ctrl+S) e aperte Play.");
        EditorUtility.DisplayDialog("Labirinto Minecraft VR",
            "Fase 1 em VR montada e salva!\n\nCena: " + EditorSceneManager.GetActiveScene().path + "\nAgora e so apertar Play.\n\n" +
            "Pegue os diamantes e coloque (ou arremesse) no bau para fazer pontos.", "OK");
    }

    static void MontarLabirintoVR(ConfigFase cfg, Transform xrOrigin, Type tipoGrab)
    {
        string[] mapa = cfg.mapa;
        int linhas = mapa.Length, colunas = mapa[0].Length;
        var raiz = new GameObject(RaizVR).transform;
        raiz.position = DeslocamentoVR;
        var raizLab = Filho(raiz, "Labirinto");
        var raizItens = Filho(raiz, "Itens");
        var raizDecor = Filho(raiz, "Decoracao");
        var raizInimigos = Filho(raiz, "Inimigos");

        Func<int, int, Vector3> Pos = (x, y) =>
            new Vector3((x - (colunas - 1) / 2f) * Celula, 0f, ((linhas - 1) / 2f - y) * Celula);
        Func<int, int, bool> Andavel = (x, y) =>
            y >= 0 && y < linhas && x >= 0 && x < colunas && "#Ab".IndexOf(mapa[y][x]) < 0;

        // ---------- Chao (com area de teleporte do XR Interaction Toolkit)
        const int margem = 2;
        GameObject chao = CriarCubo(raizLab, "Chao", new Vector3(0f, -0.1f, 0f),
            new Vector3((colunas + margem * 2) * Celula, 0.2f, (linhas + margem * 2) * Celula),
            MaterialChao(cfg, colunas + margem * 2, linhas + margem * 2), true);
        AdicionarPorNome(chao, "TeleportationArea");

        // ---------- Audio: trilha sonora (musica da fase) e efeitos sonoros
        var trilha = Filho(raiz, "TrilhaSonora").gameObject.AddComponent<AudioSource>();
        trilha.clip = Som("Musicas/" + cfg.musica);
        trilha.loop = true;
        trilha.playOnAwake = true;
        trilha.volume = 0.4f;
        trilha.spatialBlend = 0f; // musica sem posicao (2D)

        // ---------- Placar
        var placar = Filho(raiz, "Placar").gameObject.AddComponent<PlacarVR>();
        // modo de teste com teclado/mouse quando nao ha oculos de VR conectado
        Filho(raiz, "ModoTesteSemVR").gameObject.AddComponent<ModoTesteSemVR>().xrOrigin = xrOrigin;
        var textos = new List<Text>();

        Vector3 inicio = Vector3.zero;
        Vector3 olharPara = Vector3.forward;
        int diamantes = 0;

        for (int y = 0; y < linhas; y++)
        {
            for (int x = 0; x < colunas; x++)
            {
                char c = mapa[y][x];
                Vector3 p = Pos(x, y);
                switch (c)
                {
                    case '#':
                    case 'b':
                        CriarCubo(raizLab, "Parede", p + Vector3.up * Celula / 2f, Vector3.one * Celula, materiais["Bloco_" + cfg.texturaParede], true).isStatic = true;
                        if (c == 'b') Instanciar("Decoracao_Tocha", raizDecor, p + Vector3.up * Celula);
                        break;
                    case 'A':
                        Instanciar(cfg.decoracaoA, raizDecor, p, (x * 37 + y * 53) % 360);
                        break;
                    case 'F':
                        Instanciar("Decoracao_Flor", raizDecor, p + new Vector3(0.6f, 0f, 0.5f));
                        break;
                    case 'P':
                    case 'E':
                    {
                        // Bau de entrega no inicio (P) e no fim (E) do labirinto
                        Vector3 dirLivre = DirecaoLivre(x, y, Andavel);
                        textos.Add(CriarBau(raiz, p - dirLivre * 0.3f, dirLivre, c == 'P' ? "Bau_Inicio" : "Bau_Fim"));
                        if (c == 'P')
                        {
                            inicio = p + dirLivre * Celula;   // jogador comeca na celula vizinha, olhando para o bau
                            olharPara = -dirLivre;
                        }
                        break;
                    }
                    case 'D': CriarItemVR(raizItens, p, tipoGrab, "item_diamante", TipoItem.Ponto, 10, 0.3f, "Efeitos/sfx_diamante_ponto"); diamantes++; break;
                    case 'V': CriarItemVR(raizItens, p, tipoGrab, "item_maca", TipoItem.Vida, 5, 0.25f, "Efeitos/sfx_maca_vida"); break;
                    case 'S': CriarItemVR(raizItens, p, tipoGrab, "item_pocao_velocidade", TipoItem.Velocidade, 5, 0.3f, "Efeitos/sfx_pocao_velocidade"); break;
                    case 'T': CriarItemVR(raizItens, p, tipoGrab, "item_relogio", TipoItem.Tempo, 5, 0.3f, "Efeitos/sfx_relogio_tempo"); break;
                    case 'X': CriarItemVR(raizItens, p, tipoGrab, "item_tnt", TipoItem.PerdeVida, 0, 0.35f, null); break;
                    case 'W': Instanciar("Decoracao_Flor", raizDecor, p); break; // teia nao faz sentido em VR: vira flor
                    case 'C':
                    case 'K':
                    {
                        int dx = c == 'C' ? 1 : 0, dy = c == 'K' ? 1 : 0;
                        int ax = x, ay = y, bx = x, by = y;
                        while (Andavel(ax - dx, ay - dy)) { ax -= dx; ay -= dy; }
                        while (Andavel(bx + dx, by + dy)) { bx += dx; by += dy; }
                        GameObject go = Instanciar("Inimigo_Creeper", raizInimigos, p);
                        var inimigo = go.GetComponent<CreeperEnemy>();
                        inimigo.pontoA = DeslocamentoVR + Pos(ax, ay);
                        inimigo.pontoB = DeslocamentoVR + Pos(bx, by);
                        inimigo.velocidade = 1.2f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(inimigo);
                        break;
                    }
                }
            }
        }

        // arvores em volta do labirinto
        var rng = new System.Random(7);
        for (int y = -margem; y < linhas + margem; y++)
            for (int x = -margem; x < colunas + margem; x++)
                if (!(x >= 0 && x < colunas && y >= 0 && y < linhas) && rng.NextDouble() < 0.3)
                    Instanciar(rng.NextDouble() < 0.5 ? "Decoracao_Arvore" : "Decoracao_Flor", raizDecor, Pos(x, y), rng.Next(0, 4) * 90f);

        placar.textosPlacar = textos.ToArray();
        placar.diamantesTotal = diamantes;

        // ---------- Leva o jogador (XR Origin) para o inicio
        Undo.RecordObject(xrOrigin, "Mover XR Origin");
        xrOrigin.position = DeslocamentoVR + inicio;
        xrOrigin.rotation = Quaternion.LookRotation(olharPara, Vector3.up);
    }

    static Transform Filho(Transform pai, string nome)
    {
        var t = new GameObject(nome).transform;
        t.SetParent(pai, false);
        return t;
    }

    /// <summary>Direcao (no mundo) para a primeira celula andavel vizinha.</summary>
    static Vector3 DirecaoLivre(int x, int y, Func<int, int, bool> andavel)
    {
        if (andavel(x, y + 1)) return Vector3.back;    // linha de baixo do desenho = -Z
        if (andavel(x, y - 1)) return Vector3.forward;
        if (andavel(x + 1, y)) return Vector3.right;
        return Vector3.left;
    }

    /// <summary>Item fisico em cima de um pedestal: Rigidbody + Collider + XR Grab Interactable.</summary>
    static void CriarItemVR(Transform pai, Vector3 posCelula, Type tipoGrab, string modelo, TipoItem tipo, int pontos, float altura, string som)
    {
        const float alturaPedestal = 0.9f;
        GameObject pedestal = CriarCubo(pai, "Pedestal", posCelula + Vector3.up * alturaPedestal / 2f,
            new Vector3(0.45f, alturaPedestal, 0.45f), materiais["Bloco_pedregulho"], true);
        pedestal.isStatic = true;

        var item = new GameObject("ItemVR_" + modelo);
        item.transform.SetParent(pai, false);
        item.transform.localPosition = posCelula + Vector3.up * (alturaPedestal + altura / 2f + 0.02f);
        GameObject visual = CriarModelo(item.transform, modelo, altura, false);

        // colisor do tamanho do modelo (itens "chatos" ganham uma espessura minima para nao atravessar coisas)
        Bounds b = visual.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 tam = Vector3.Scale(b.size, visual.transform.localScale);
        var box = item.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Max(tam.x, 0.08f), Mathf.Max(tam.y, 0.08f), Mathf.Max(tam.z, 0.08f));

        var rb = item.AddComponent<Rigidbody>();
        rb.mass = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        var iv = item.AddComponent<ItemVR>();
        iv.tipo = tipo;
        iv.pontos = pontos;
        iv.somDeposito = som != null ? Som(som) : null;
        if (tipo == TipoItem.PerdeVida)
        {
            iv.explodeAoBater = true;
            iv.somExplosao = Som("Efeitos/sfx_tnt_dano");
        }

        item.AddComponent(tipoGrab); // XR Grab Interactable: a mao do jogador pega e arremessa
    }

    /// <summary>Bau de madeira aberto com area de entrega (trigger) e um placar em cima.</summary>
    static Text CriarBau(Transform pai, Vector3 pos, Vector3 frente, string nome)
    {
        var bau = new GameObject(nome).transform;
        bau.SetParent(pai, false);
        bau.localPosition = pos;
        bau.localRotation = Quaternion.LookRotation(frente, Vector3.up);
        Material madeira = materiais["Bloco_tronco_lado"];
        Material ouro = materiais["Bloco_pedra_luminosa"];

        const float L = 1.1f, A = 0.7f, P = 0.8f, e = 0.08f;
        CriarCubo(bau, "Fundo", new Vector3(0f, e / 2f, 0f), new Vector3(L, e, P), madeira, true);
        CriarCubo(bau, "Lado_E", new Vector3(-L / 2f, A / 2f, 0f), new Vector3(e, A, P), madeira, true);
        CriarCubo(bau, "Lado_D", new Vector3(L / 2f, A / 2f, 0f), new Vector3(e, A, P), madeira, true);
        CriarCubo(bau, "Frente", new Vector3(0f, A / 2f, P / 2f), new Vector3(L, A, e), madeira, true);
        CriarCubo(bau, "Tras", new Vector3(0f, A / 2f, -P / 2f), new Vector3(L, A, e), madeira, true);
        CriarCubo(bau, "Tampa", new Vector3(0f, A + 0.3f, -P / 2f - 0.05f), new Vector3(L, 0.6f, e), madeira, true)
            .transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        CriarCubo(bau, "Fecho", new Vector3(0f, A - 0.1f, P / 2f + 0.05f), new Vector3(0.15f, 0.15f, 0.05f), ouro, false);

        // area de entrega: um pouco maior que o bau, para facilitar acertar o arremesso
        var area = new GameObject("AreaDeEntrega");
        area.transform.SetParent(bau, false);
        area.transform.localPosition = new Vector3(0f, A / 2f + 0.1f, 0f);
        var trigger = area.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(L * 1.2f, A + 0.4f, P * 1.2f);
        var efeitos = area.AddComponent<AudioSource>();
        efeitos.playOnAwake = false;
        efeitos.spatialBlend = 0.7f;
        area.AddComponent<BauDeposito>().efeitos = efeitos;

        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(bau, false);
        luz.transform.localPosition = new Vector3(0f, 1.6f, 0.5f);
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.85f, 0.4f);
        luz.range = 4f;
        luz.intensity = 1.5f;

        // placar flutuando em cima do bau (Canvas em World Space)
        var canvasGo = new GameObject("CanvasPlacar");
        canvasGo.transform.SetParent(bau, false);
        canvasGo.transform.localPosition = new Vector3(0f, 2f, 0f);
        canvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // texto virado para quem esta na frente
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)canvasGo.transform;
        rt.sizeDelta = new Vector2(500f, 260f);
        rt.localScale = Vector3.one * 0.004f;
        Image fundo = CriarImagem("Fundo", canvasGo.transform, new Color(0f, 0f, 0f, 0.6f));
        Esticar(fundo.rectTransform);
        CriarTexto("Titulo", canvasGo.transform, "BAU DE DIAMANTES", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f),
            new Vector2(0f, -35f), new Vector2(480f, 60f), new Color(1f, 0.85f, 0.3f));
        Text texto = CriarTexto("Placar", canvasGo.transform, "PONTOS: 0", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
            new Vector2(0f, -25f), new Vector2(480f, 180f), Color.white);
        return texto;
    }

    // ------------------------------------------------------------------ busca por nome (XR Interaction Toolkit)
    static Type AcharTipo(string nomeSimples)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] tipos;
            try { tipos = asm.GetTypes(); }
            catch (System.Reflection.ReflectionTypeLoadException ex) { tipos = ex.Types; }
            foreach (Type t in tipos)
                if (t != null && t.Name == nomeSimples && typeof(Component).IsAssignableFrom(t) && !t.IsAbstract)
                    return t;
        }
        return null;
    }

    static void AdicionarPorNome(GameObject go, string nomeTipo)
    {
        Type t = AcharTipo(nomeTipo);
        if (t != null) go.AddComponent(t);
        else Debug.LogWarning($"[Labirinto Minecraft VR] Componente {nomeTipo} nao encontrado; pulei.");
    }

    /// <summary>Procura no projeto um prefab de XR Origin (template VR ou Starter Assets do XR Interaction Toolkit).</summary>
    static GameObject AcharPrefabXROrigin()
    {
        GameObject melhor = null;
        int melhorNota = int.MinValue;
        var vistos = new HashSet<string>();
        foreach (string busca in new[] { "t:Prefab XR Interaction Setup", "t:Prefab XR Origin" })
        foreach (string guid in AssetDatabase.FindAssets(busca))
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            if (!vistos.Add(caminho)) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
            if (go == null) continue;
            bool temOrigin = false;
            foreach (Component c in go.GetComponentsInChildren<Component>(true))
                if (c != null && (c.GetType().Name == "XROrigin" || c.GetType().Name == "XRRig")) temOrigin = true;
            if (!temOrigin) continue;
            string nome = go.name;
            int nota = 0;
            if (nome.Contains("Interaction Setup")) nota += 30;           // ja vem com Input Action Manager, Interaction Manager e EventSystem
            if (nome.Contains("XR Rig") || nome.Contains("Controller")) nota += 10;
            if (caminho.Contains("Starter Assets") || caminho.Contains("VRTemplate")) nota += 5;
            if (nome.Contains("(MR)") || nome.Contains("AR Rig") || nome.Contains("Mixed")) nota -= 40;
            if (nota > melhorNota) { melhorNota = nota; melhor = go; }
        }
        return melhor;
    }

    /// <summary>
    /// Sem um Input Action Manager ligando as acoes "XRI Default Input Actions", o XR Origin nao anda, nao vira
    /// e as maos nao pegam nada. Se a cena nao tiver um, cria.
    /// </summary>
    static void GarantirInputActionManager()
    {
        Type tipoIam = AcharTipo("InputActionManager");
        if (tipoIam == null) return;
        var cena = EditorSceneManager.GetActiveScene();
        foreach (GameObject raiz in cena.GetRootGameObjects())
            if (raiz.GetComponentInChildren(tipoIam, true) != null) return; // ja tem

        UnityEngine.Object acoes = null;
        foreach (string guid in AssetDatabase.FindAssets("XRI Default Input Actions"))
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            if (!caminho.EndsWith(".inputactions")) continue;
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(caminho))
                if (o != null && o.GetType().Name == "InputActionAsset") { acoes = o; break; }
            if (acoes != null) break;
        }
        if (acoes == null)
        {
            Debug.LogWarning("[Labirinto Minecraft VR] Nao achei 'XRI Default Input Actions'. Importe o sample Starter Assets do XR Interaction Toolkit.");
            return;
        }

        var go = new GameObject("Input Action Manager");
        Component iam = go.AddComponent(tipoIam);
        var prop = tipoIam.GetProperty("actionAssets");
        if (prop != null)
        {
            var lista = prop.GetValue(iam) as System.Collections.IList;
            if (lista == null)
            {
                lista = (System.Collections.IList)Activator.CreateInstance(prop.PropertyType);
                prop.SetValue(iam, lista);
            }
            lista.Add(acoes);
        }
        Undo.RegisterCreatedObjectUndo(go, "Input Action Manager");
        Debug.Log("[Labirinto Minecraft VR] Input Action Manager criado com " + AssetDatabase.GetAssetPath(acoes));
    }

    static Transform AcharXROrigin()
    {
        var cena = EditorSceneManager.GetActiveScene();
        foreach (GameObject raiz in cena.GetRootGameObjects())
        {
            foreach (Component c in raiz.GetComponentsInChildren<Component>(true))
                if (c != null && (c.GetType().Name == "XROrigin" || c.GetType().Name == "XRRig"))
                    return c.transform;
        }
        return null;
    }
}
}
