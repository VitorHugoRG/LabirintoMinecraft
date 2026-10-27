# Labirinto Craft — Trabalho de Realidade Virtual e Aumentada (Unity)

Jogo de **labirinto top-down com câmera fixa**, tema **Minecraft**, 3 fases com 60 segundos cada.

![Modelos 3D](docs/modelos_preview.png)

## Como rodar (passo a passo)

1. Abra o **Unity Hub** → **New project** → escolha o template **3D** (pode ser *3D (Built-In Render Pipeline)* ou *Universal 3D / URP*, os dois funcionam).
   Versões testadas no código: Unity 2021.3 LTS, 2022.3 LTS e Unity 6.
2. Baixe este repositório (botão verde **Code → Download ZIP**, ou `git clone`).
3. Copie a pasta **`Assets/LabirintoMinecraft`** deste repositório para dentro da pasta **`Assets`** do projeto que você criou.
4. Volte para a Unity e espere ela importar e compilar (barra de progresso no canto inferior direito).
5. No menu do topo, clique em **Labirinto Minecraft → Gerar Jogo Completo**.
   Isso cria automaticamente os materiais, os prefabs, as 6 cenas e já configura o *Build Settings*.
6. A cena **Menu** abre sozinha. Aperte **Play** ▶ e depois **Enter**.

> Se aparecer erro vermelho no Console, tire um print e me mande.

### Gerar o executável (para levar na apresentação)
**File → Build Settings** (ou *Build Profiles* na Unity 6) → as cenas já estão na lista (Menu primeiro) → **Build** → escolha uma pasta **fora** do projeto.

### Entrega (o que o professor pede)
- Compacte a **pasta do projeto Unity** (aquela que você criou no passo 1) em `.zip`. Pode deixar de fora as pastas `Library`, `Temp`, `Logs` e `obj`, porque a Unity recria tudo e o zip fica bem menor.
- **Não** coloque o executável dentro do zip.
- Suba no Google Drive/OneDrive, deixe o link público e cole o link num `.txt` com seu nome completo sem acento e sem espaço (ex.: `Vitor_Hugo_Rodrigues_Gomes.txt`).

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
├── Editor/GeradorDoJogo.cs ← monta cenas/prefabs/materiais automaticamente
├── Modelos/            ← 12 modelos 3D (.obj) + textura (atlas UV) de cada um
├── Texturas/           ← texturas 16x16 dos blocos (pixel art)
├── Audio/Musicas/      ← 6 músicas (menu, 3 fases, game over, vitória)
├── Audio/Efeitos/      ← 10 efeitos sonoros
├── Cenas/   (criada pelo gerador)
└── Gerado/  (criada pelo gerador: Materiais, Prefabs)
tools/
├── gerar_modelos_texturas.py  ← como os modelos e texturas foram feitos
└── gerar_audio.py             ← como as músicas e os efeitos foram sintetizados
docs/EXPLICACAO.md             ← guia para a apresentação
```
