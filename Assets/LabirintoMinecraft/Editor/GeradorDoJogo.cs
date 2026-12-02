using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LabirintoMinecraft
{

/// <summary>
/// Monta o jogo inteiro dentro do editor: materiais, prefabs, as 6 cenas e o Build Settings.
/// Menu da Unity:  Labirinto Minecraft > Gerar Jogo Completo
///
/// Os labirintos ficam desenhados em texto no final deste arquivo (veja LEGENDA). Para mudar uma fase,
/// edite o desenho e rode o menu de novo.
/// </summary>
public static partial class GeradorDoJogo
{
    const string Raiz = "Assets/LabirintoMinecraft";
    const string PastaGerado = Raiz + "/Gerado";
    const string PastaMateriais = PastaGerado + "/Materiais";
    const string PastaPrefabs = PastaGerado + "/Prefabs";
    const string PastaMalhas = PastaGerado + "/Malhas";
    const string PastaCenas = Raiz + "/Cenas";

    /// <summary>Tamanho de cada celula do labirinto (em unidades da Unity).</summary>
    const float Celula = 2f;

    static readonly Dictionary<string, Material> materiais = new Dictionary<string, Material>();
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    static Font fonte;

    // =====================================================================================
    [MenuItem("Labirinto Minecraft/Gerar Jogo Completo", priority = 1)]
    public static void GerarTudo()
    {
        Gerar(false);
    }

    /// <summary>Caminho da cena do Menu: se ela existe, o jogo ja foi gerado.</summary>
    public static string CaminhoCenaMenu => $"{PastaCenas}/{GameManager.CenaMenu}.unity";

    /// <param name="automatico">true quando chamado sozinho ao abrir o projeto pela primeira vez.</param>
    public static void Gerar(bool automatico)
    {
        if (!automatico && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            EditorUtility.DisplayProgressBar("Labirinto Minecraft", "Preparando pastas e texturas...", 0.05f);
            foreach (string p in new[] { PastaMateriais, PastaPrefabs, PastaMalhas, PastaCenas })
                Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
            ConfigurarTexturas();
            fonte = CarregarFonte();

            EditorUtility.DisplayProgressBar("Labirinto Minecraft", "Criando materiais...", 0.15f);
            CriarMateriais();

            // Uma cena vazia temporaria para montar os prefabs
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorUtility.DisplayProgressBar("Labirinto Minecraft", "Criando prefabs...", 0.3f);
            CriarPrefabs();

            var cenas = new List<string>();
            EditorUtility.DisplayProgressBar("Labirinto Minecraft", "Criando Menu...", 0.4f);
            cenas.Add(CriarTela(TelaSimples.Tipo.Menu));
            for (int i = 0; i < Fases.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Labirinto Minecraft", $"Criando {Fases[i].cena}...", 0.5f + i * 0.12f);
                cenas.Add(CriarFase(Fases[i], i));
            }
            EditorUtility.DisplayProgressBar("Labirinto Minecraft", "Criando telas finais...", 0.9f);
            cenas.Add(CriarTela(TelaSimples.Tipo.GameOver));
            cenas.Add(CriarTela(TelaSimples.Tipo.Vitoria));

            var lista = new List<EditorBuildSettingsScene>();
            foreach (string c in cenas) lista.Add(new EditorBuildSettingsScene(c, true));
            EditorBuildSettings.scenes = lista.ToArray();
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(cenas[0]);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log("[Labirinto Minecraft] Jogo gerado com sucesso! Abra a cena Menu e aperte Play.");
        if (Application.isBatchMode) return;
        EditorUtility.DisplayDialog("Labirinto Minecraft",
            "Jogo gerado com sucesso!\n\nA cena Menu ja esta aberta: aperte Play.\n\n" +
            "Cenas em: " + PastaCenas + "\nPrefabs/materiais em: " + PastaGerado, "OK");
    }

    // =====================================================================================
    // IMPORTACAO
    // =====================================================================================
    static void ConfigurarTexturas()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Raiz + "/Texturas", Raiz + "/Modelos" }))
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (ti == null) continue;
            TextureWrapMode wrap = caminho.Contains("/Modelos/") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            // Pixel art: sem filtro (Point), sem mipmap e sem compressao, para os pixels ficarem nitidos
            if (ti.filterMode == FilterMode.Point && !ti.mipmapEnabled && ti.wrapMode == wrap &&
                ti.textureCompression == TextureImporterCompression.Uncompressed) continue;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.wrapMode = wrap;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    static Font CarregarFonte()
    {
        // Unity 2022.2+ trocou o nome da fonte embutida de "Arial.ttf" para "LegacyRuntime.ttf"
        string[] partes = Application.unityVersion.Split('.');
        int maior = int.Parse(partes[0], CultureInfo.InvariantCulture);
        int menor = partes.Length > 1 ? int.Parse(partes[1], CultureInfo.InvariantCulture) : 0;
        bool nova = maior > 2022 || (maior == 2022 && menor >= 2);
        return Resources.GetBuiltinResource<Font>(nova ? "LegacyRuntime.ttf" : "Arial.ttf");
    }

    static Texture2D Tex(string caminhoRelativo)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Raiz}/{caminhoRelativo}.png");
        if (t == null) Debug.LogWarning("[Labirinto Minecraft] Textura nao encontrada: " + caminhoRelativo);
        return t;
    }

    static AudioClip Som(string nome)
    {
        var a = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Audio/{nome}.wav");
        if (a == null) Debug.LogWarning("[Labirinto Minecraft] Audio nao encontrado: " + nome);
        return a;
    }

    // =====================================================================================
    // MATERIAIS (funciona tanto no pipeline Built-in quanto no URP)
    // =====================================================================================
    static bool UsandoURP()
    {
        return GraphicsSettings.currentRenderPipeline != null;
    }

    static Shader ShaderPadrao(bool semLuz)
    {
        Shader s = null;
        if (UsandoURP())
            s = Shader.Find(semLuz ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find(semLuz ? "Unlit/Texture" : "Standard");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
        return s;
    }

    static Material CriarMaterial(string nome, Texture2D tex, Color cor, bool semLuz = false, Vector2? repeticao = null)
    {
        string caminho = $"{PastaMateriais}/{nome}.mat";
        Shader shader = ShaderPadrao(semLuz);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, caminho);
        }
        else
        {
            mat.shader = shader;
        }

        Vector2 escala = repeticao ?? Vector2.one;
        foreach (string prop in new[] { "_BaseMap", "_MainTex" })
        {
            if (!mat.HasProperty(prop)) continue;
            mat.SetTexture(prop, tex);
            mat.SetTextureScale(prop, escala);
        }
        foreach (string prop in new[] { "_BaseColor", "_Color" })
            if (mat.HasProperty(prop)) mat.SetColor(prop, cor);
        foreach (string prop in new[] { "_Smoothness", "_Glossiness" })
            if (mat.HasProperty(prop)) mat.SetFloat(prop, 0.05f);

        EditorUtility.SetDirty(mat);
        materiais[nome] = mat;
        return mat;
    }

    static void CriarMateriais()
    {
        materiais.Clear();
        malhas.Clear();
        foreach (string bloco in new[] { "folhas", "pedregulho", "arenito", "tijolo_nether", "obsidiana", "pedra_luminosa", "tronco_lado" })
            CriarMaterial("Bloco_" + bloco, Tex("Texturas/" + bloco), Color.white);

        foreach (string modelo in NomesModelos)
            CriarMaterial("Modelo_" + modelo, Tex($"Modelos/{modelo}_textura"), Color.white);

        CriarMaterial("Portal_Aberto", Tex("Texturas/portal"), Color.white, semLuz: true);
        CriarMaterial("Portal_Trancado", Tex("Texturas/obsidiana"), new Color(0.45f, 0.45f, 0.5f));
    }

    static Material MaterialChao(ConfigFase cfg, int largura, int altura)
    {
        return CriarMaterial("Chao_" + cfg.cena, Tex("Texturas/" + cfg.texturaChao), Color.white, false, new Vector2(largura, altura));
    }

    // =====================================================================================
    // MODELOS 3D (.obj)
    // =====================================================================================
    static readonly string[] NomesModelos =
    {
        "player_steve", "creeper", "item_diamante", "item_maca", "item_pocao_velocidade", "item_relogio",
        "item_teia", "item_tnt", "decoracao_arvore", "decoracao_tocha", "decoracao_cacto", "decoracao_flor"
    };

    static readonly Dictionary<string, Mesh> malhas = new Dictionary<string, Mesh>();

    /// <summary>
    /// Le o arquivo .obj do modelo e transforma em uma malha (Mesh) da Unity, salva em Gerado/Malhas.
    /// Usamos um leitor proprio (em vez do importador de .obj da Unity) para o resultado ser sempre igual,
    /// em qualquer versao da Unity: mesma escala, mesma orientacao e mesmo mapeamento UV.
    /// </summary>
    static Mesh CarregarMalha(string nome)
    {
        if (malhas.TryGetValue(nome, out Mesh pronta) && pronta != null) return pronta;
        Mesh m = LerObj($"{Raiz}/Modelos/{nome}.obj", nome);
        malhas[nome] = m;
        return m;
    }

    static Mesh LerObj(string caminhoObj, string nome)
    {
        string caminhoMalha = $"{PastaMalhas}/{nome}.asset";

        var v = new List<Vector3>();
        var vt = new List<Vector2>();
        var vn = new List<Vector3>();
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var normais = new List<Vector3>();
        var tris = new List<int>();
        var ci = CultureInfo.InvariantCulture;

        foreach (string linha in File.ReadAllLines(caminhoObj))
        {
            string[] p = linha.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) continue;
            switch (p[0])
            {
                // A Unity usa sistema de mao esquerda: invertemos o X (igual ao importador oficial)
                case "v": v.Add(new Vector3(-float.Parse(p[1], ci), float.Parse(p[2], ci), float.Parse(p[3], ci))); break;
                case "vt": vt.Add(new Vector2(float.Parse(p[1], ci), float.Parse(p[2], ci))); break;
                case "vn": vn.Add(new Vector3(-float.Parse(p[1], ci), float.Parse(p[2], ci), float.Parse(p[3], ci))); break;
                case "f":
                    int inicio = verts.Count;
                    for (int i = 1; i < p.Length; i++)
                    {
                        string[] idx = p[i].Split('/');
                        verts.Add(v[int.Parse(idx[0]) - 1]);
                        uvs.Add(idx.Length > 1 && idx[1] != "" ? vt[int.Parse(idx[1]) - 1] : Vector2.zero);
                        normais.Add(idx.Length > 2 ? vn[int.Parse(idx[2]) - 1] : Vector3.up);
                    }
                    for (int i = 1; i < p.Length - 2; i++)
                    {
                        // ordem invertida por causa da troca do X
                        tris.Add(inicio);
                        tris.Add(inicio + i + 1);
                        tris.Add(inicio + i);
                    }
                    break;
            }
        }

        // se a malha ja existe (gerando de novo), atualiza o mesmo asset para nao quebrar referencias
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(caminhoMalha);
        bool nova = mesh == null;
        if (nova) mesh = new Mesh();
        mesh.Clear();
        mesh.name = nome;
        mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(normais);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        if (nova) AssetDatabase.CreateAsset(mesh, caminhoMalha);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>
    /// Cria um filho com o modelo 3D, escalado para a altura desejada.
    /// noChao = true: a base do modelo fica em y=0. false: o modelo fica centralizado no pivo.
    /// </summary>
    static GameObject CriarModelo(Transform pai, string nome, float altura, bool noChao = true)
    {
        Mesh mesh = CarregarMalha(nome);
        var go = new GameObject("Modelo_" + nome);
        go.transform.SetParent(pai, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = materiais["Modelo_" + nome];

        Bounds b = mesh.bounds;
        float escala = b.size.y > 0.0001f ? altura / b.size.y : 1f;
        go.transform.localScale = Vector3.one * escala;
        float y = noChao ? -b.min.y * escala : -b.center.y * escala;
        go.transform.localPosition = new Vector3(-b.center.x * escala, y, -b.center.z * escala);
        return go;
    }

    // =====================================================================================
    // PREFABS
    // =====================================================================================
    static GameObject SalvarPrefab(GameObject go)
    {
        string caminho = $"{PastaPrefabs}/{go.name}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, caminho);
        Object.DestroyImmediate(go);
        prefabs[prefab.name] = prefab;
        return prefab;
    }

    static void CriarPrefabs()
    {
        prefabs.Clear();

        // ---------- Player
        var player = new GameObject("Player") { tag = "Player" };
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.7f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.87f, 0f);
        cc.skinWidth = 0.05f;
        var visualPlayer = new GameObject("Visual").transform;
        visualPlayer.SetParent(player.transform, false);
        CriarModelo(visualPlayer, "player_steve", 1.7f);
        player.AddComponent<PlayerController>().visual = visualPlayer;
        SalvarPrefab(player);

        // ---------- Itens coletaveis
        CriarItem("Item_Diamante", "item_diamante", TipoItem.Ponto, 10, "Efeitos/sfx_diamante_ponto", 0.9f);
        CriarItem("Item_Maca_Vida", "item_maca", TipoItem.Vida, 25, "Efeitos/sfx_maca_vida", 0.85f);
        CriarItem("Item_Pocao_Velocidade", "item_pocao_velocidade", TipoItem.Velocidade, 1.5f, "Efeitos/sfx_pocao_velocidade", 0.95f);
        CriarItem("Item_Relogio_Tempo", "item_relogio", TipoItem.Tempo, 10, "Efeitos/sfx_relogio_tempo", 0.9f);
        CriarItem("Item_TNT_PerdeVida", "item_tnt", TipoItem.PerdeVida, 25, "Efeitos/sfx_tnt_dano", 0.9f, 35f);
        CriarItem("Item_Teia_PerdeVelocidade", "item_teia", TipoItem.PerdeVelocidade, 1.5f, "Efeitos/sfx_teia_lentidao", 1.1f, 30f);

        // ---------- Decoracoes
        var arvore = new GameObject("Decoracao_Arvore");
        CriarModelo(arvore.transform, "decoracao_arvore", 3f).transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
        AdicionarCaixa(arvore, new Vector3(Celula * 0.9f, 3f, Celula * 0.9f), false);
        SalvarPrefab(arvore);

        var cacto = new GameObject("Decoracao_Cacto");
        CriarModelo(cacto.transform, "decoracao_cacto", 2.6f);
        AdicionarCaixa(cacto, new Vector3(Celula * 0.9f, 2.6f, Celula * 0.9f), false);
        SalvarPrefab(cacto);

        var tocha = new GameObject("Decoracao_Tocha");
        CriarModelo(tocha.transform, "decoracao_tocha", 0.8f);
        var luzTocha = new GameObject("Luz").AddComponent<Light>();
        luzTocha.transform.SetParent(tocha.transform, false);
        luzTocha.transform.localPosition = new Vector3(0f, 1f, 0f);
        luzTocha.type = LightType.Point;
        luzTocha.color = new Color(1f, 0.7f, 0.35f);
        luzTocha.range = 6f;
        luzTocha.intensity = 1.6f;
        SalvarPrefab(tocha);

        var flor = new GameObject("Decoracao_Flor");
        CriarModelo(flor.transform, "decoracao_flor", 0.7f).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
        SalvarPrefab(flor);

        // ---------- Creeper (inimigo)
        var creeper = new GameObject("Inimigo_Creeper");
        var visualCreeper = new GameObject("Visual").transform;
        visualCreeper.SetParent(creeper.transform, false);
        CriarModelo(visualCreeper, "creeper", 1.6f);
        AdicionarCaixa(creeper, new Vector3(0.9f, 1.6f, 0.9f), true);
        AdicionarRigidbodyCinematico(creeper);
        var ce = creeper.AddComponent<CreeperEnemy>();
        ce.visual = visualCreeper;
        ce.somDano = Som("Efeitos/sfx_creeper_dano");
        SalvarPrefab(creeper);

        // ---------- Portal de saida (moldura de obsidiana + superficie)
        var portal = new GameObject("Portal_Saida");
        Material obs = materiais["Bloco_obsidiana"];
        CriarCubo(portal.transform, "Pilar_Esq", new Vector3(-0.8f, 1.3f, 0f), new Vector3(0.4f, 2.6f, 0.4f), obs, false);
        CriarCubo(portal.transform, "Pilar_Dir", new Vector3(0.8f, 1.3f, 0f), new Vector3(0.4f, 2.6f, 0.4f), obs, false);
        CriarCubo(portal.transform, "Topo", new Vector3(0f, 2.8f, 0f), new Vector3(2f, 0.4f, 0.4f), obs, false);
        CriarCubo(portal.transform, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(2f, 0.1f, 0.4f), obs, false);
        GameObject sup = CriarCubo(portal.transform, "Superficie", new Vector3(0f, 1.35f, 0f), new Vector3(1.2f, 2.5f, 0.1f), materiais["Portal_Trancado"], false);
        var luzPortal = new GameObject("Luz").AddComponent<Light>();
        luzPortal.transform.SetParent(portal.transform, false);
        luzPortal.transform.localPosition = new Vector3(0f, 1.5f, -1f);
        luzPortal.type = LightType.Point;
        luzPortal.color = new Color(0.7f, 0.3f, 1f);
        luzPortal.range = 7f;
        luzPortal.intensity = 2f;
        luzPortal.enabled = false;
        // a moldura nao tem colisor: o player pode entrar pelo lado que vier
        AdicionarCaixa(portal, new Vector3(1.4f, 2f, 1.4f), true);
        var ep = portal.AddComponent<ExitPortal>();
        ep.superficie = sup.GetComponent<Renderer>();
        ep.materialAberto = materiais["Portal_Aberto"];
        ep.materialTrancado = materiais["Portal_Trancado"];
        ep.luz = luzPortal;
        ep.somTrancado = Som("Efeitos/sfx_portal_trancado");
        SalvarPrefab(portal);
    }

    static void CriarItem(string nomePrefab, string modelo, TipoItem tipo, float valor, string som, float altura, float giro = 90f)
    {
        var item = new GameObject(nomePrefab);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(item.transform, false);
        visual.localPosition = new Vector3(0f, 0.9f, 0f);
        CriarModelo(visual, modelo, altura, false);
        AdicionarCaixa(item, new Vector3(1.1f, 1.8f, 1.1f), true);
        AdicionarRigidbodyCinematico(item);
        var c = item.AddComponent<Collectible>();
        c.tipo = tipo;
        c.valor = valor;
        c.som = Som(som);
        c.visual = visual;
        c.velocidadeGiro = giro;
        SalvarPrefab(item);
    }

    static void AdicionarCaixa(GameObject go, Vector3 tamanho, bool trigger)
    {
        var box = go.AddComponent<BoxCollider>();
        box.size = tamanho;
        box.center = new Vector3(0f, tamanho.y / 2f, 0f);
        box.isTrigger = trigger;
    }

    /// <summary>Rigidbody cinematico: garante que os eventos de trigger funcionem.</summary>
    static void AdicionarRigidbodyCinematico(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    static GameObject CriarCubo(Transform pai, string nome, Vector3 pos, Vector3 escala, Material mat, bool comColisor)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nome;
        cubo.transform.SetParent(pai, false);
        cubo.transform.localPosition = pos;
        cubo.transform.localScale = escala;
        cubo.GetComponent<Renderer>().sharedMaterial = mat;
        if (!comColisor) Object.DestroyImmediate(cubo.GetComponent<Collider>());
        return cubo;
    }

    static GameObject Instanciar(string nomePrefab, Transform pai, Vector3 posicao, float rotY = 0f)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[nomePrefab]);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posicao;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go;
    }

    // =====================================================================================
    // FASES
    // =====================================================================================
    static string CriarFase(ConfigFase cfg, int indice)
    {
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        string[] mapa = cfg.mapa;
        int linhas = mapa.Length;
        int colunas = mapa[0].Length;
        const int margem = 2;

        // ---------- Luz e ambiente
        Light sol = Achar<Light>(cena);
        sol.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        sol.color = cfg.corLuz;
        sol.intensity = cfg.intensidadeLuz;
        sol.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = cfg.corAmbiente;
        RenderSettings.fog = cfg.neblina;
        RenderSettings.fogColor = cfg.corFundo;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 120f;

        // ---------- Camera fixa (top-down inclinada) enquadrando o labirinto todo
        Camera cam = Achar<Camera>(cena);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = cfg.corFundo;
        cam.fieldOfView = 45f;
        const float inclinacao = 62f;
        cam.transform.rotation = Quaternion.Euler(inclinacao, 0f, 0f);
        float meiaLargura = colunas * Celula / 2f + 1f;
        float meiaProfundidade = linhas * Celula / 2f + 1.5f;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * 16f / 9f;
        float distancia = Mathf.Max(meiaLargura / tanH, meiaProfundidade * Mathf.Sin(inclinacao * Mathf.Deg2Rad) / tanV) * 1.15f;
        Vector3 centro = new Vector3(0f, 1f, -0.8f); // levemente para baixo: sobra espaco para a barra de UI no topo
        cam.transform.position = centro - cam.transform.forward * distancia;
        cam.farClipPlane = 200f;
        var tremor = cam.gameObject.AddComponent<CameraTremor>();

        // ---------- Audio: um Audio Source para a trilha e outro para os efeitos
        var audio = new GameObject("Audio");
        var trilha = new GameObject("TrilhaSonora").AddComponent<AudioSource>();
        trilha.transform.SetParent(audio.transform, false);
        trilha.clip = Som("Musicas/" + cfg.musica);
        trilha.loop = true;
        trilha.playOnAwake = false;
        trilha.volume = 0.55f;
        trilha.pitch = 1f;
        var efeitos = new GameObject("EfeitosSonoros").AddComponent<AudioSource>();
        efeitos.transform.SetParent(audio.transform, false);
        efeitos.playOnAwake = false;
        efeitos.volume = 0.9f;

        // ---------- Labirinto
        var raizLab = new GameObject("Labirinto").transform;
        var raizItens = new GameObject("Itens").transform;
        var raizInimigos = new GameObject("Inimigos").transform;
        var raizDecor = new GameObject("Decoracao").transform;

        var chao = CriarCubo(raizLab, "Chao", new Vector3(0f, -0.1f, 0f),
            new Vector3((colunas + margem * 2) * Celula, 0.2f, (linhas + margem * 2) * Celula),
            MaterialChao(cfg, colunas + margem * 2, linhas + margem * 2), true);
        chao.isStatic = true;

        // converte (coluna, linha) do desenho para posicao no mundo; linha 0 fica no fundo da tela (+Z)
        System.Func<int, int, Vector3> Pos = (x, y) =>
            new Vector3((x - (colunas - 1) / 2f) * Celula, 0f, ((linhas - 1) / 2f - y) * Celula);
        System.Func<int, int, bool> Andavel = (x, y) =>
            y >= 0 && y < linhas && x >= 0 && x < colunas && "#Ab".IndexOf(mapa[y][x]) < 0;

        Material matParede = materiais["Bloco_" + cfg.texturaParede];
        PlayerController player = null;
        ExitPortal portal = null;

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
                        CriarCubo(raizLab, "Parede", p + Vector3.up * Celula / 2f, Vector3.one * Celula, matParede, true).isStatic = true;
                        if (c == 'b') Instanciar("Decoracao_Tocha", raizDecor, p + Vector3.up * Celula);
                        break;
                    case 'A':
                        if (cfg.decoracaoA == "PedraLuminosa")
                        {
                            CriarCubo(raizLab, "PedraLuminosa", p + Vector3.up * Celula / 2f, Vector3.one * Celula, materiais["Bloco_pedra_luminosa"], true);
                        }
                        else
                        {
                            Instanciar(cfg.decoracaoA, raizDecor, p, (x * 37 + y * 53) % 360);
                        }
                        break;
                    case 'P':
                        player = Instanciar("Player", null, p + Vector3.up * 0.05f).GetComponent<PlayerController>();
                        break;
                    case 'E':
                        portal = Instanciar("Portal_Saida", null, p).GetComponent<ExitPortal>();
                        break;
                    case 'D': Instanciar("Item_Diamante", raizItens, p); break;
                    case 'V': Instanciar("Item_Maca_Vida", raizItens, p); break;
                    case 'S': Instanciar("Item_Pocao_Velocidade", raizItens, p); break;
                    case 'T': Instanciar("Item_Relogio_Tempo", raizItens, p); break;
                    case 'X': Instanciar("Item_TNT_PerdeVida", raizItens, p); break;
                    case 'W': Instanciar("Item_Teia_PerdeVelocidade", raizItens, p); break;
                    case 'F': Instanciar("Decoracao_Flor", raizDecor, p + new Vector3(0.4f, 0f, 0.3f)); break;
                    case 'C':
                    case 'K':
                    {
                        // Patrulha: anda pelo corredor ate encontrar uma parede (C = horizontal, K = vertical)
                        int dx = c == 'C' ? 1 : 0, dy = c == 'K' ? 1 : 0;
                        int ax = x, ay = y, bx = x, by = y;
                        while (Andavel(ax - dx, ay - dy)) { ax -= dx; ay -= dy; }
                        while (Andavel(bx + dx, by + dy)) { bx += dx; by += dy; }
                        GameObject go = Instanciar("Inimigo_Creeper", raizInimigos, p);
                        var inimigo = go.GetComponent<CreeperEnemy>();
                        inimigo.pontoA = Pos(ax, ay);
                        inimigo.pontoB = Pos(bx, by);
                        inimigo.velocidade = cfg.velocidadeCreeper;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(inimigo);
                        break;
                    }
                }
            }
        }

        // Decoracao em volta do labirinto (fora das paredes)
        if (cfg.decoracaoBorda != null)
        {
            var rng = new System.Random(indice * 101 + 7);
            for (int y = -margem; y < linhas + margem; y++)
            {
                for (int x = -margem; x < colunas + margem; x++)
                {
                    bool dentro = x >= 0 && x < colunas && y >= 0 && y < linhas;
                    if (dentro || rng.NextDouble() > 0.35) continue;
                    string nome = cfg.decoracaoBorda;
                    if (cfg.florNaBorda && rng.NextDouble() < 0.4) nome = "Decoracao_Flor";
                    // na borda de baixo (mais perto da camera) nada alto, para nao tapar o labirinto
                    if (y >= linhas)
                    {
                        if (!cfg.florNaBorda) continue;
                        nome = "Decoracao_Flor";
                    }
                    Instanciar(nome, raizDecor, Pos(x, y), rng.Next(0, 4) * 90f);
                }
            }
        }

        // ---------- UI
        GameUI ui = CriarUIFase();

        // ---------- LevelManager
        var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
        lm.indiceFase = indice;
        lm.nomeFase = cfg.nome;
        lm.tempoInicial = 60f;
        lm.trilhaSonora = trilha;
        lm.efeitosSonoros = efeitos;
        lm.somAlertaTempo = Som("Efeitos/sfx_alerta_tempo");
        lm.somPortal = Som("Efeitos/sfx_portal");
        lm.ui = ui;
        lm.portal = portal;
        lm.player = player;
        lm.cameraTremor = tremor;

        if (player == null) Debug.LogError($"[Labirinto Minecraft] {cfg.cena}: faltou o 'P' (player) no mapa!");
        if (portal == null) Debug.LogError($"[Labirinto Minecraft] {cfg.cena}: faltou o 'E' (portal) no mapa!");

        string caminho = $"{PastaCenas}/{cfg.cena}.unity";
        EditorSceneManager.SaveScene(cena, caminho);
        return caminho;
    }

    static T Achar<T>(Scene cena) where T : Component
    {
        foreach (GameObject raiz in cena.GetRootGameObjects())
        {
            T c = raiz.GetComponentInChildren<T>();
            if (c != null) return c;
        }
        return null;
    }

    // =====================================================================================
    // UI
    // =====================================================================================
    static Canvas CriarCanvas()
    {
        var go = new GameObject("Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static RectTransform CriarRect(string nome, Transform pai, Vector2 ancora, Vector2 pivo, Vector2 posicao, Vector2 tamanho)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(pai, false);
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = pivo;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
        return rt;
    }

    static void Esticar(RectTransform rt, float margem = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(margem, margem);
        rt.offsetMax = new Vector2(-margem, -margem);
    }

    static Text CriarTexto(string nome, Transform pai, string texto, int tamanho, TextAnchor alinhamento,
                           Vector2 ancora, Vector2 posicao, Vector2 caixa, Color cor)
    {
        RectTransform rt = CriarRect(nome, pai, ancora, ancora, posicao, caixa);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = fonte;
        t.text = texto;
        t.fontSize = tamanho;
        t.fontStyle = FontStyle.Bold;
        t.alignment = alinhamento;
        t.color = cor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sombra = rt.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sombra.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    static Image CriarImagem(string nome, Transform pai, Color cor)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var img = go.AddComponent<Image>();
        img.color = cor;
        img.raycastTarget = false;
        return img;
    }

    static GameUI CriarUIFase()
    {
        Canvas canvas = CriarCanvas();
        Transform t = canvas.transform;
        var ui = canvas.gameObject.AddComponent<GameUI>();

        // Flash vermelho de dano (tela inteira, comeca transparente)
        ui.flashDano = CriarImagem("FlashDano", t, new Color(1f, 0f, 0f, 0f));
        Esticar(ui.flashDano.rectTransform);

        // Barra superior
        Image barra = CriarImagem("BarraTopo", t, new Color(0f, 0f, 0f, 0.55f));
        RectTransform rb = barra.rectTransform;
        rb.anchorMin = new Vector2(0f, 1f);
        rb.anchorMax = new Vector2(1f, 1f);
        rb.pivot = new Vector2(0.5f, 1f);
        rb.anchoredPosition = Vector2.zero;
        rb.sizeDelta = new Vector2(0f, 110f);

        Vector2 topoEsq = new Vector2(0f, 1f), topoCentro = new Vector2(0.5f, 1f), topoDir = new Vector2(1f, 1f);

        // Vida: texto + Slider
        ui.textoVida = CriarTexto("TextoVida", t, "VIDA 100/100", 26, TextAnchor.MiddleLeft, topoEsq,
            new Vector2(30f, -18f), new Vector2(400f, 34f), Color.white);
        ui.sliderVida = CriarSliderVida(t, out ui.preenchimentoVida);

        ui.textoPontos = CriarTexto("TextoPontos", t, "PONTOS: 0", 34, TextAnchor.MiddleCenter, topoCentro,
            new Vector2(-420f, -30f), new Vector2(400f, 50f), new Color(0.45f, 1f, 0.95f));
        ui.textoTempo = CriarTexto("TextoTempo", t, "TEMPO: 60s", 46, TextAnchor.MiddleCenter, topoCentro,
            new Vector2(0f, -25f), new Vector2(400f, 60f), Color.white);
        ui.textoVelocidade = CriarTexto("TextoVelocidade", t, "VELOCIDADE: 6.0", 34, TextAnchor.MiddleCenter, topoCentro,
            new Vector2(420f, -30f), new Vector2(420f, 50f), new Color(0.55f, 0.8f, 1f));
        ui.textoDiamantes = CriarTexto("TextoDiamantes", t, "DIAMANTES: 0/0", 30, TextAnchor.MiddleRight, topoDir,
            new Vector2(-30f, -18f), new Vector2(330f, 40f), new Color(0.45f, 1f, 0.95f));
        ui.textoFase = CriarTexto("TextoFase", t, "FASE 1", 22, TextAnchor.MiddleRight, topoDir,
            new Vector2(-30f, -64f), new Vector2(330f, 30f), new Color(1f, 1f, 1f, 0.8f));

        ui.textoMensagem = CriarTexto("TextoMensagem", t, "", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 180f), new Vector2(1600f, 160f), Color.white);
        CriarTexto("TextoAjuda", t, "WASD / Setas: mover    |    ESC: menu", 22, TextAnchor.LowerCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(900f, 30f), new Color(1f, 1f, 1f, 0.7f));
        return ui;
    }

    static Slider CriarSliderVida(Transform pai, out Image preenchimento)
    {
        RectTransform rt = CriarRect("SliderVida", pai, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -62f), new Vector2(400f, 30f));
        var slider = rt.gameObject.AddComponent<Slider>();

        Image fundo = CriarImagem("Fundo", rt, new Color(0.15f, 0.05f, 0.05f, 0.9f));
        Esticar(fundo.rectTransform);

        var area = new GameObject("AreaPreenchimento", typeof(RectTransform));
        var rtArea = (RectTransform)area.transform;
        rtArea.SetParent(rt, false);
        Esticar(rtArea, 4f);

        preenchimento = CriarImagem("Preenchimento", rtArea, new Color(0.2f, 0.85f, 0.25f));
        Esticar(preenchimento.rectTransform);

        slider.fillRect = preenchimento.rectTransform;
        slider.handleRect = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = GameManager.VidaMaxima;
        slider.wholeNumbers = true;
        slider.value = GameManager.VidaMaxima;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    // =====================================================================================
    // TELAS: MENU, GAME OVER, VITORIA
    // =====================================================================================
    static string CriarTela(TelaSimples.Tipo tipo)
    {
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = Achar<Camera>(cena);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = tipo == TelaSimples.Tipo.Menu ? new Color(0.08f, 0.14f, 0.1f) : Color.black;
        cam.transform.position = new Vector3(0f, 1.2f, -7f);
        cam.transform.rotation = Quaternion.Euler(5f, 0f, 0f);
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
        Achar<Light>(cena).transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        string nomeMusica = tipo == TelaSimples.Tipo.Menu ? "musica_menu" : tipo == TelaSimples.Tipo.GameOver ? "musica_game_over" : "musica_vitoria";
        var musica = new GameObject("TrilhaSonora").AddComponent<AudioSource>();
        musica.clip = Som("Musicas/" + nomeMusica);
        musica.loop = true;
        musica.playOnAwake = false;
        musica.volume = 0.6f;

        Canvas canvas = CriarCanvas();
        Transform t = canvas.transform;
        var tela = canvas.gameObject.AddComponent<TelaSimples>();
        tela.tipo = tipo;
        tela.musica = musica;
        Vector2 meio = new Vector2(0.5f, 0.5f);

        switch (tipo)
        {
            case TelaSimples.Tipo.Menu:
                CriarTexto("Titulo", t, "LABIRINTO CRAFT", 110, TextAnchor.MiddleCenter, meio, new Vector2(0f, 330f), new Vector2(1600f, 140f), new Color(0.5f, 1f, 0.4f));
                CriarTexto("Subtitulo", t, "Colete todos os diamantes e chegue ao portal antes do tempo acabar!", 32, TextAnchor.MiddleCenter, meio, new Vector2(0f, 235f), new Vector2(1600f, 50f), Color.white);
                tela.textoInfo = CriarTexto("Legenda", t,
                    "Diamante: +10 pontos        Maca: +25 vida        Pocao: + velocidade\n" +
                    "Relogio: +10 segundos        TNT: -25 vida        Teia: - velocidade\n" +
                    "Cuidado com os Creepers!",
                    28, TextAnchor.MiddleCenter, meio, new Vector2(0f, -270f), new Vector2(1600f, 140f), new Color(1f, 0.95f, 0.7f));
                tela.textoPiscando = CriarTexto("AperteEnter", t, "Aperte ENTER para jogar", 44, TextAnchor.MiddleCenter, meio, new Vector2(0f, -420f), new Vector2(1200f, 60f), Color.white);
                // Vitrine com os modelos 3D girando
                string[] vitrine = { "creeper", "item_maca", "item_diamante", "player_steve", "item_relogio", "item_pocao_velocidade", "item_tnt" };
                float[] alturas = { 1.6f, 0.8f, 0.9f, 1.7f, 0.8f, 0.9f, 0.8f };
                for (int i = 0; i < vitrine.Length; i++)
                {
                    var pivo = new GameObject("Vitrine_" + vitrine[i]).transform;
                    pivo.position = new Vector3((i - (vitrine.Length - 1) / 2f) * 1.7f, 0.3f, 0f);
                    CriarModelo(pivo, vitrine[i], alturas[i], false);
                    pivo.gameObject.AddComponent<Girar>().grausPorSegundo = 40f + i * 8f;
                }
                break;

            case TelaSimples.Tipo.GameOver:
                Esticar(CriarImagem("FundoPreto", t, Color.black).rectTransform);
                CriarTexto("Titulo", t, "GAME OVER", 140, TextAnchor.MiddleCenter, meio, new Vector2(0f, 150f), new Vector2(1600f, 180f), new Color(0.9f, 0.1f, 0.1f));
                tela.textoInfo = CriarTexto("Info", t, "", 40, TextAnchor.MiddleCenter, meio, new Vector2(0f, -30f), new Vector2(1400f, 120f), Color.white);
                tela.textoPiscando = CriarTexto("AperteEnter", t, "Aperte ENTER para continuar", 44, TextAnchor.MiddleCenter, meio, new Vector2(0f, -220f), new Vector2(1200f, 60f), Color.white);
                CriarTexto("Esc", t, "ESC: voltar ao menu", 24, TextAnchor.MiddleCenter, meio, new Vector2(0f, -300f), new Vector2(800f, 40f), new Color(1f, 1f, 1f, 0.6f));
                break;

            case TelaSimples.Tipo.Vitoria:
                CriarTexto("Titulo", t, "VOCE VENCEU!", 120, TextAnchor.MiddleCenter, meio, new Vector2(0f, 300f), new Vector2(1600f, 160f), new Color(1f, 0.85f, 0.2f));
                tela.textoInfo = CriarTexto("Info", t, "", 40, TextAnchor.MiddleCenter, meio, new Vector2(0f, -250f), new Vector2(1400f, 120f), Color.white);
                tela.textoPiscando = CriarTexto("AperteEnter", t, "Aperte ENTER para jogar de novo", 44, TextAnchor.MiddleCenter, meio, new Vector2(0f, -400f), new Vector2(1200f, 60f), Color.white);
                var heroi = new GameObject("Vitrine_Steve").transform;
                heroi.position = new Vector3(0f, 0.2f, 0f);
                CriarModelo(heroi, "player_steve", 2.2f, false);
                heroi.gameObject.AddComponent<Girar>().grausPorSegundo = 60f;
                for (int i = 0; i < 6; i++)
                {
                    var d = new GameObject("Vitrine_Diamante").transform;
                    float ang = i * Mathf.PI * 2f / 6f;
                    d.position = new Vector3(Mathf.Cos(ang) * 2.6f, 0.5f + Mathf.Sin(ang) * 1.2f, 1f);
                    CriarModelo(d, "item_diamante", 0.7f, false);
                    d.gameObject.AddComponent<Girar>().grausPorSegundo = 90f;
                }
                break;
        }

        string caminho = $"{PastaCenas}/{(tipo == TelaSimples.Tipo.Menu ? GameManager.CenaMenu : tipo == TelaSimples.Tipo.GameOver ? GameManager.CenaGameOver : GameManager.CenaVitoria)}.unity";
        EditorSceneManager.SaveScene(cena, caminho);
        return caminho;
    }

    // =====================================================================================
    // DESENHO DAS FASES
    // =====================================================================================
    /*  LEGENDA
     *  #  parede                  b  parede com tocha em cima
     *  A  decoracao que bloqueia (arvore / cacto / pedra luminosa)
     *  .  chao                    F  flor (decoracao, nao bloqueia)
     *  P  inicio do player        E  portal de saida
     *  D  diamante (pontos)       V  maca (+vida)
     *  S  pocao (+velocidade)     T  relogio (+tempo)
     *  X  TNT (-vida)             W  teia (-velocidade)
     *  C  creeper patrulhando na horizontal     K  creeper na vertical
     */
    class ConfigFase
    {
        public string cena, nome, musica, texturaChao, texturaParede, decoracaoA, decoracaoBorda;
        public bool florNaBorda, neblina;
        public Color corFundo, corLuz, corAmbiente;
        public float intensidadeLuz = 1f, velocidadeCreeper = 2.2f;
        public string[] mapa;
    }

    static readonly ConfigFase[] Fases =
    {
        new ConfigFase
        {
            cena = "Fase1", nome = "Floresta", musica = "musica_fase1_floresta",
            texturaChao = "grama", texturaParede = "folhas",
            decoracaoA = "Decoracao_Arvore", decoracaoBorda = "Decoracao_Arvore", florNaBorda = true,
            corFundo = new Color(0.47f, 0.7f, 1f), corLuz = new Color(1f, 0.97f, 0.88f), intensidadeLuz = 1.1f,
            corAmbiente = new Color(0.55f, 0.6f, 0.65f), velocidadeCreeper = 2f,
            mapa = new[]
            {
                "#####################",
                "#P#.....CF.FD.D....E#",
                "#.b.#A####Abb#####AF#",
                "#.#....W..........#X#",
                "#.####.#.###A.###.A.#",
                "#T....F.....#..DA.#.#",
                "###.#Fb##A#.#####...#",
                "#DA.V.#.....b.......#",
                "#.#FA##.###.A.b####.#",
                "#....D#.S......V#X..#",
                "#W#.###.#######.#.###",
                "#......X...FS.TF...D#",
                "#####################",
            }
        },
        new ConfigFase
        {
            cena = "Fase2", nome = "Deserto", musica = "musica_fase2_deserto",
            texturaChao = "areia", texturaParede = "arenito",
            decoracaoA = "Decoracao_Cacto", decoracaoBorda = "Decoracao_Cacto",
            corFundo = new Color(0.95f, 0.8f, 0.55f), corLuz = new Color(1f, 0.9f, 0.7f), intensidadeLuz = 1.25f,
            corAmbiente = new Color(0.65f, 0.58f, 0.5f), velocidadeCreeper = 2.4f,
            mapa = new[]
            {
                "#####################",
                "#P....#..XW..D......#",
                "#.#b#.T.#...#.###.#V#",
                "#.....#.#.#...T...#.#",
                "#.#.#A#WX.#V###AA#A.#",
                "#.XD#...#...#D..#...#",
                "#.#.#T###.#####...###",
                "#D#...S........D#...#",
                "#.###b####b#A#b##.#.#",
                "#...#..S#W..C....D..#",
                "#A#.#.A.#.######A#b.#",
                "#D....#.X.bE...C....#",
                "#####################",
            }
        },
        new ConfigFase
        {
            cena = "Fase3", nome = "Nether", musica = "musica_fase3_nether",
            texturaChao = "netherrack", texturaParede = "tijolo_nether",
            decoracaoA = "PedraLuminosa", decoracaoBorda = null, neblina = true,
            corFundo = new Color(0.25f, 0.04f, 0.04f), corLuz = new Color(1f, 0.6f, 0.5f), intensidadeLuz = 0.8f,
            corAmbiente = new Color(0.45f, 0.25f, 0.22f), velocidadeCreeper = 2.8f,
            mapa = new[]
            {
                "#####################",
                "#P..#S....#...S...DE#",
                "###.b.#.#.AX#.#.b##.#",
                "#D#.#.X...#.S.#.#...#",
                "#.#.#.#X#.#.###Wb.AW#",
                "#.#.#...b.#.D..C..X.#",
                "#.T.###.#.A.###.###.#",
                "#.#D..C..V...T.....W#",
                "#.##bA#D#####.#.#b#A#",
                "#.b........T..A.X.#D#",
                "#.#.##AV#A###b###.#.#",
                "#..D...C...V...D....#",
                "#####################",
            }
        },
    };
}
}
