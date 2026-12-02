# Avaliação IV — Labirinto Craft em Realidade Virtual

Conversão da **Fase 1 (Floresta)** do Trabalho II para VR, começando pelo **template VR da Unity**.

## Como montar (cerca de 15 minutos)
1. **Unity Hub → New project →** template **VR** (se aparecer "Download template", baixe). Crie o projeto.
2. Copie a pasta **`LabirintoMinecraft`** (deste pacote) para dentro da pasta **`Assets`** do projeto novo e espere compilar.
   Esse é o passo "os objetos devem ser reimportados": os modelos, as texturas e os sons do Trabalho II entram no projeto VR.
3. No menu do topo, clique em **Labirinto Minecraft → VR: Montar Fase 1 na cena aberta**.
   - Se a cena aberta já tiver um **XR Origin** (a cena de exemplo do template), o labirinto é montado nela.
   - Se não tiver, o script **cria sozinho uma cena nova** com o XR Origin do template e salva em
     **`Assets/LabirintoMinecraft/Cenas/Fase1_VR`**.
4. Aperte **Play**.

**Apareceu a mensagem "Este projeto NAO tem o kit de VR"?** O projeto não foi criado pelo template VR.
Tem duas saídas:
- Crie o projeto de novo pelo template **VR**.
- Ou instale o kit no projeto atual:
  1. Abra **Window → Package Manager → Unity Registry** e instale **XR Interaction Toolkit** (aceite reiniciar se pedir).
  2. Na aba **Samples** dele, importe **Starter Assets**.
  3. Rode o menu de novo.

O labirinto é montado 80 m à frente do cenário de exemplo do template, e o jogador (XR Origin) já começa dentro dele, de frente para o baú.

### Sem óculos de VR: modo teste (mais fácil)
Quando não há óculos conectado, o script **`ModoTesteSemVR`** liga sozinho (não precisa instalar nada):
| Ação | Tecla |
|---|---|
| Começar (prender o mouse) | clique na tela do jogo |
| Andar | **WASD** |
| Olhar | mover o mouse |
| Pegar / soltar o item mirado (mira `+` no centro) | **E** |
| Arremessar o item na mão | **clique esquerdo** |
| Soltar o mouse | **Esc** |
| Ligar / desligar o modo teste | **F2** |

Com o óculos conectado ele fica desligado e valem as mãos do VR.

### Sem óculos de VR (simulador do XR Interaction Toolkit, opcional)
Dá para testar tudo com mouse e teclado usando o **simulador** do XR Interaction Toolkit.

**Ligar o simulador**
- **Jeito mais fácil:** em **Edit → Project Settings → XR Plug-in Management → XR Interaction Toolkit**, marque
  **"Use XR Device Simulator in scenes"** (nas versões novas: **"Use XR Interaction Simulator in scenes"**).
  O simulador aparece sozinho em todo Play.
- **Se a opção não existir:**
  1. Abra **Window → Package Manager → XR Interaction Toolkit → aba Samples**.
  2. Importe **XR Device Simulator** (ou **XR Interaction Simulator**).
  3. Arraste o prefab dele para a cena.

**Controles** (no Play aparece um painel com todos os atalhos; eles mudam um pouco entre as versões). No simulador clássico:
| Ação | Tecla |
|---|---|
| Olhar em volta | segurar o **botão direito do mouse** e mover |
| Andar | **WASD** |
| Controlar a mão esquerda / direita | **Shift esquerdo** / **Espaço** (o mouse move a mão) |
| Agarrar / soltar (soltar em movimento arremessa) | **G** |
| Gatilho | **T** |

**Teste rápido**
1. Vá até um pedestal, mire o raio da mão no diamante e aperte **G**.
2. Ande até o baú e solte o diamante lá dentro.
3. Confira se o placar sobe (+10) e se o som toca.
4. Pegue uma TNT e solte com força contra a parede: ela deve explodir.

### Se der erro
Clique na linha vermelha do **Console**, selecione o texto que aparece embaixo, copie (**Ctrl+C**) e envie.

## O que tem na fase
| Elemento | Em VR |
|---|---|
| Labirinto da Fase 1 | Mesmas paredes de folhas, árvores, tochas com luz, flores e Creepers andando |
| Movimento | Primeira pessoa com o XR Origin do template: andar contínuo e **teleporte** (o chão tem *Teleportation Area*) |
| 💎 Diamante (6) | **Pegável e arremessável**. Colocar ou jogar no baú = **+10 pontos** + som |
| 🍎 Maçã, 🧪 Poção, ⏰ Relógio | Pegáveis e arremessáveis. No baú = **+5 pontos** + o som de cada um |
| 🧨 TNT | Pegável. Se for **arremessada** e bater forte em algo, **explode**: som de explosão e empurra os objetos em volta. Jogada no baú, também explode (não tira pontos) |
| Baús (2) | Um no início e um no fim do labirinto. Têm luz e um **placar** flutuando em cima (Canvas World Space) com PONTOS e DIAMANTES x/6 |
| Áudio | **Música** da Floresta em loop e **efeitos sonoros** (cada item no baú, explosão da TNT) |

Os itens ficam em **pedestais** de pedra, na altura da mão. Se algum cair para fora do mapa, ele volta para o lugar.

## Requisitos da Avaliação IV → onde estão
| Requisito | Como foi feito |
|---|---|
| Iniciar pelo template VR da Unity | A cena é a de exemplo do template. O script só acrescenta o labirinto nela |
| Interações em primeira pessoa | Pegar e arremessar com as mãos (`XR Grab Interactable`), andar e teleportar com o XR Origin |
| Objetos reimportados | Os mesmos modelos `.obj`, texturas e sons do Trabalho II, importados no projeto VR |
| Apenas uma fase | Fase 1 (Floresta) |
| Pontuação funcionando | `PlacarVR.cs` + `BauDeposito.cs`: item no baú soma pontos e atualiza os placares |
| Áudio (música e efeitos) | `AudioSource` da trilha em loop + `PlayOneShot` no baú + som 3D da explosão |
| Cronômetro, Game Over e executável | Não necessários (o professor dispensou) |

## Scripts novos
- **`Scripts/VR/ItemVR.cs`**: item físico (Rigidbody).
  - Guarda o tipo, os pontos e o som.
  - A TNT explode no impacto (`OnCollisionEnter` com `relativeVelocity`) e usa `AddExplosionForce` nos objetos em volta.
  - Se o item cair do mapa, volta para o lugar de origem.
- **`Scripts/VR/BauDeposito.cs`**: área de entrega (trigger) do baú.
  - `OnTriggerEnter` → soma pontos, toca o som do item e o item some.
- **`Scripts/VR/PlacarVR.cs`**: guarda os pontos e atualiza os textos dos placares.
- **`Editor/GeradorVR.cs`**: o menu "VR: Montar Fase 1". Ele:
  - lê o mesmo desenho do labirinto da Fase 1;
  - cria paredes, pedestais, itens e baús;
  - coloca o `XR Grab Interactable` em cada item e a `Teleportation Area` no chão;
  - move o XR Origin para o início.

Pegar e arremessar quem faz é o **XR Interaction Toolkit** (o componente `XR Grab Interactable`, com *Throw On Detach*). Os scripts só cuidam do que acontece com o item: pontos, sons e explosão.
