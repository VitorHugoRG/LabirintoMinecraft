# Labirinto Craft — Trabalho de Realidade Virtual e Aumentada (Unity)

Jogo de **labirinto top-down com câmera fixa**, tema **Minecraft**, 3 fases com 60 segundos cada.

> ## 🥽 Avaliação IV — versão em Realidade Virtual
> A **Fase 1 em VR** (itens pegáveis/arremessáveis, baús que dão pontos, TNT que explode) está em
> **[docs/VR_AVALIACAO_IV.md](docs/VR_AVALIACAO_IV.md)**: passo a passo, como funciona, requisitos e scripts.
> Resumo: crie um projeto pelo template **VR**, copie `Assets/LabirintoMinecraft` para o `Assets` dele, abra a cena do
> template, salve como `Fase1_VR` e use o menu **Labirinto Minecraft → VR: Montar Fase 1 na cena aberta**.

![Modelos 3D](docs/modelos_preview.png)

## Como rodar (passo a passo)

Esta pasta **já é um projeto Unity** (tem `Assets/` e `ProjectSettings/`).

1. Instale o **Unity Hub** e uma versão LTS da Unity: **2022.3 LTS** (recomendado) ou **Unity 6**.
2. No Unity Hub: **Add → Add project from disk** e selecione esta pasta (a que tem `Assets` dentro).
   Se o Hub disser que a versão do projeto não está instalada, escolha a versão que você tem.
3. Abra o projeto. Na **primeira abertura** a Unity importa tudo e, sozinha, roda o gerador
   (`Editor/GeradorAutomatico.cs`), que cria cenas, prefabs e materiais. Aparece uma janela
   "Jogo gerado com sucesso!".
4. A cena **Menu** abre sozinha: aperte **Play** ▶ e depois **Enter**.

Se por algum motivo a janela não aparecer, use o menu do topo **Labirinto Minecraft → Gerar Jogo Completo**.

**Plano B** (se o projeto não abrir direto): crie um projeto novo **3D** no Hub e copie a pasta
`Assets/LabirintoMinecraft` para dentro da pasta `Assets` dele. O gerador roda sozinho do mesmo jeito.

### Gerar o executável (para levar na apresentação)
**File → Build Settings** (na Unity 6: *Build Profiles*). As 6 cenas já estão na lista, com Menu primeiro. Clique em **Build** e escolha uma pasta **fora** do projeto.

## Controles
| Tecla | Ação |
|---|---|
| WASD / Setas | Mover |
| Enter | Começar / continuar |
| Esc | Voltar ao menu |

## Regras do jogo
- Pegue **todos os diamantes** da fase para **abrir o portal** de saída e entre nele antes dos **60 segundos** acabarem.
- Sobrou tempo? Cada segundo restante vira **+1 ponto de bônus**.
- Vida chegou a 0 ou o tempo acabou → **Game Over** (Enter tenta a mesma fase de novo).
- Depois da Fase 3 → tela de **Vitória**.

| Item | Modelo | Efeito |
|---|---|---|
| Diamante | `item_diamante` | +10 pontos (e conta para abrir o portal) |
| Maçã | `item_maca` | +25 de vida |
| Poção | `item_pocao_velocidade` | +1.5 de velocidade **e pitch da música +0.1** |
| Relógio | `item_relogio` | +10 segundos |
| TNT | `item_tnt` | −25 de vida |
| Teia de aranha | `item_teia` | −1.5 de velocidade (pitch volta 0.1, mínimo 1) |
| Creeper (inimigo) | `creeper` | patrulha um corredor; encostar tira 20 de vida |

Nenhum item tira pontos.

## Fases
| Fase | Tema | Chão / Parede | Decoração | Música |
|---|---|---|---|---|
| 1 | Floresta | grama / folhas | árvores, flores, tochas | `musica_fase1_floresta` |
| 2 | Deserto | areia / arenito | cactos, tochas | `musica_fase2_deserto` |
| 3 | Nether | netherrack / tijolo do nether | pedra luminosa, tochas, neblina | `musica_fase3_nether` |

Os labirintos ficam desenhados em texto no final de `Editor/GeradorDoJogo.cs` (tem a legenda lá). Para mudar uma fase, edite o desenho e rode **Gerar Jogo Completo** de novo.

## Estrutura

```
Assets/LabirintoMinecraft/
├── Scripts/            ← código do jogo (é isso que o professor pode pedir para explicar)
│   ├── VR/                 ItemVR, BauDeposito, PlacarVR (versão em Realidade Virtual)
│   ├── GameManager.cs      pontos, vida e troca de cenas (Singleton + DontDestroyOnLoad)
│   ├── LevelManager.cs     tempo regressivo, velocidade, audio, efeito dos itens, fim de fase
│   ├── PlayerController.cs movimento com CharacterController + animação de andar
│   ├── Collectible.cs      itens coletáveis (enum TipoItem) + giro/flutuação
│   ├── ExitPortal.cs       portal trancado/aberto
│   ├── CreeperEnemy.cs     inimigo que patrulha
│   ├── GameUI.cs           UI: pontos, tempo, velocidade, Slider de vida, mensagens
│   ├── TelaSimples.cs      Menu / Game Over / Vitória ("Aperte ENTER")
│   ├── CameraTremor.cs     tremida da câmera fixa ao levar dano
│   ├── Girar.cs            gira os modelos do menu
│   └── InputHelper.cs      teclado (Input System novo ou antigo)
├── Editor/GeradorDoJogo.cs     ← monta cenas/prefabs/materiais (lê os .obj e os labirintos em texto)
├── Editor/GeradorAutomatico.cs ← roda o gerador sozinho na 1ª abertura do projeto
├── Editor/GeradorVR.cs        ← menu "VR: Montar Fase 1 na cena aberta" (Avaliação IV)
├── Modelos/            ← 12 modelos 3D (.obj) + textura (atlas UV) de cada um
├── Texturas/           ← texturas 16x16 dos blocos (pixel art)
├── Audio/Musicas/      ← 6 músicas (menu, 3 fases, game over, vitória)
├── Audio/Efeitos/      ← 10 efeitos sonoros
├── Cenas/   (criada pelo gerador)
└── Gerado/  (criada pelo gerador: Materiais, Prefabs, Malhas)
tools/
├── gerar_modelos_texturas.py  ← como os modelos e texturas foram feitos
└── gerar_audio.py             ← como as músicas e os efeitos foram sintetizados
docs/EXPLICACAO.md             ← guia para a apresentação (Trabalho II)
docs/VR_AVALIACAO_IV.md        ← guia da versão em VR (Avaliação IV)
```
