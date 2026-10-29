# Guia para a apresentação (5 minutos)

Leia isso com o projeto aberto na Unity. Para cada critério da avaliação está **onde** ele foi feito e **como** explicar.

---

## Roteiro rápido de demonstração
1. Abrir o executável → **Menu** (mostra os modelos 3D girando).
2. **Fase 1**: andar, pegar um diamante (som + pontos), uma poção (velocidade e música mais aguda), uma maçã (vida), um relógio (+tempo). Encostar numa TNT (vida cai, tela pisca, câmera treme).
3. Pegar todos os diamantes → o portal fica roxo → entrar → **Fase 2**.
4. Deixar a vida ou o tempo acabar → tela preta **GAME OVER** com a música própria e "Aperte ENTER para continuar".

---

## a) UI (1 ponto) — `GameUI.cs`
- Canvas com textos de **PONTOS, TEMPO, VELOCIDADE, DIAMANTES e FASE**.
- A vida é um **Slider** (componente `Slider` da UI) no estilo barra de vida. O valor máximo é 100 e a cor vai de verde para vermelho conforme a vida cai (`Color.Lerp`).
- O `LevelManager` chama `ui.Atualizar(...)` todo frame passando os valores atuais.
- Extras: mensagens no meio da tela (`MostrarMensagem`) e flash vermelho ao levar dano (`PiscarDano`).

## b) Efeito sonoro (1 ponto) — `LevelManager.cs` + `Collectible.cs`
- Na cena tem o objeto **Audio → EfeitosSonoros**, um **Audio Source só para efeitos**.
- Cada prefab de item tem o seu `AudioClip` no campo `som` do `Collectible`.
- Ao coletar: `efeitosSonoros.PlayOneShot(item.som)`. Com `PlayOneShot`, dois sons podem tocar ao mesmo tempo sem um cortar o outro.
- Também tem som de alerta nos últimos 10 s, som do portal e som do Creeper.

## c) Trilha sonora (1 ponto)
- **Audio → TrilhaSonora** é outro Audio Source, com `loop = true`.
- Cada fase tem sua música, e o Menu, o Game Over e a Vitória também têm (`TelaSimples.musica`).
- **Pitch**: começa em **1** (`trilhaSonora.pitch = pitchInicial` no `Start`). Cada poção de velocidade faz `trilhaSonora.pitch += 0.1f`. A teia faz o contrário, mas nunca fica abaixo de 1.

## d) Personagem (1 ponto) — `PlayerController.cs`
- Usa o componente **CharacterController** e o método `controller.Move(...)`, que já trata a colisão com as paredes.
- A entrada vem do `InputHelper.Movimento()` (WASD/setas). A direção é `new Vector3(x, 0, y)`.
- A velocidade vem do `LevelManager.Velocidade`, que os itens alteram.
- O personagem gira para onde anda (`Quaternion.LookRotation` + `Slerp`) e tem uma animação simples de andar: o modelo pula e balança usando `Mathf.Sin`.
- A gravidade mantém o player encostado no chão.

## e) Pontuação (1 ponto) — `GameManager.cs`
- `GameManager` é um **Singleton** com `DontDestroyOnLoad`, então os pontos continuam de uma fase para a outra.
- Diamante = +10. Ao passar de fase, cada segundo que sobrou vale +1 de bônus.
- `AdicionarPontos` só aceita valores positivos, porque **nenhum item tira pontos** (exigência do trabalho).

## f) Tempo regressivo (1 ponto) — `LevelManager.Update()`
- `TempoRestante -= Time.deltaTime;` a cada frame, começando em 60.
- O relógio soma +10 s. Nos últimos 10 s o texto pisca em vermelho e toca um bip por segundo.
- Quando chega em 0 → `FimDeJogo()` → cena **GameOver**.

## g) Troca de fase (1 ponto)
- Os diamantes são contados no `Start` do LevelManager, usando a lista estática `Collectible.Todos`.
- Ao pegar o último diamante → `portal.DefinirAberto(true)`, que troca o material e liga a luz.
- O player entra no trigger do portal → `LevelManager.PortalAlcancado()` → `GameManager.ProximaFase()` → `SceneManager.LoadScene("Fase2")`.
- Depois da Fase3 vai para a cena **Vitoria**.
- **Game Over** (`TelaSimples.cs`): fundo preto, texto GAME OVER, música própria, "Aperte ENTER para continuar". O Enter recomeça a fase onde você morreu, com vida cheia.

## h) Modelos 3D próprios (1 ponto) — pasta `Modelos/`
12 modelos (o mínimo pedido é 6):

| Pedido no trabalho | Modelo |
|---|---|
| Player | `player_steve.obj` |
| Coletável de pontos | `item_diamante.obj` |
| Coletável de vida | `item_maca.obj` |
| Coletável de velocidade | `item_pocao_velocidade.obj` |
| Decoração A | `decoracao_arvore.obj` |
| Decoração B | `decoracao_tocha.obj` |
| Extras | `item_relogio`, `item_tnt`, `item_teia`, `decoracao_cacto`, `decoracao_flor`, `creeper` |

**Como foram feitos** (`tools/gerar_modelos_texturas.py`):
- **Modelos de blocos** (Steve, Creeper, árvore, tocha, cacto, TNT): são caixas, como no Minecraft. O Steve, por exemplo, tem 6 caixas (cabeça 8×8×8, tronco 8×12×4, 2 braços e 2 pernas 4×12×4, em "pixels").
- **Modelos de item** (diamante, maçã, poção, relógio, teia, flor): desenhei o item em pixel art 16×16 e cada pixel virou um cubinho (voxel) extrudado. É assim que o próprio Minecraft faz os itens 3D.
- Todos são `.obj` normais e abrem no **Blender** (File → Import → Wavefront .obj) se o professor quiser ver a malha e o UV.
- Dentro da Unity, o gerador lê cada `.obj` (função `LerObj` em `GeradorDoJogo.cs`) e cria a malha (`Mesh`): vértices, UV, normais e triângulos. Como a Unity usa sistema de coordenadas de "mão esquerda", o X é invertido e a ordem dos triângulos também.

## i) Material e textura (1 ponto)
- **Mapeamento UV**: cada face de cada caixa recebe uma região própria numa imagem (**atlas de textura**), por exemplo `player_steve_textura.png`. O rosto do Steve está mapeado só na face da frente da cabeça.
- **Texturas dos blocos** 16×16 (grama, folhas, areia, arenito, netherrack, tijolo do nether, obsidiana, portal, pedra luminosa).
- Na importação: **Filter Mode = Point** (pixels nítidos, sem borrar), **sem mipmap** e **sem compressão**.
- Os materiais são criados pelo gerador. Ele usa o shader **Standard** (Built-in) ou **URP/Lit**, conforme o projeto. O chão usa **Tiling** (`SetTextureScale`) para repetir a textura uma vez por bloco.
- O portal aberto usa um material **Unlit** (brilha mesmo sem luz). Também há luzes pontuais nas tochas e no portal.

---

## Perguntas que o professor pode fazer
- **Por que CharacterController e não Rigidbody?** Porque ele colide com as paredes sem física "escorregadia". É o mais usado para personagem controlado pelo jogador.
- **Como o item sabe que o player encostou?** O item tem um `BoxCollider` com **Is Trigger** marcado e um Rigidbody cinemático. A Unity chama `OnTriggerEnter`, e o código confere `other.CompareTag("Player")`.
- **Como os pontos passam de uma cena para outra?** Pelo `GameManager` com `DontDestroyOnLoad`: o objeto não é destruído na troca de cena.
- **Onde muda o pitch?** `LevelManager.ColetarItem`, no `case TipoItem.Velocidade`.
- **Como a câmera é fixa?** Ela foi posicionada pelo gerador para enquadrar o labirinto inteiro e não segue o player. Só treme rapidinho ao levar dano (`CameraTremor`) e volta para a posição original.
- **Para que serve o `Editor/GeradorDoJogo.cs`?** É um script de editor: o menu "Gerar Jogo Completo" monta as cenas lendo o labirinto desenhado em texto. Cada letra vira um objeto (`#` parede, `D` diamante etc.). O `GeradorAutomatico.cs` roda esse gerador sozinho na primeira vez que o projeto é aberto.
- **Os labirintos são justos?** Todos os diamantes e o portal podem ser alcançados sem passar por TNT. A rota mínima de cada fase leva cerca de 20 a 30 segundos na velocidade inicial (6), então dá tempo de sobra em 60 s.
