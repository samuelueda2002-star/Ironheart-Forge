[readme.md](https://github.com/user-attachments/files/36062400/readme.md)
# ⚒️ Ironheart Forge (Master Smith)

**Ironheart Forge** (desenvolvido sob o projeto *Master Smith*) é um jogo de simulação de ferraria medieval 2D isométrico/top-down com suporte a modo cooperativo local, construído na **Unity (URP 2D)**. 

Assuma o papel de um mestre ferreiro gerenciando sua própria oficina: aceite encomendas de clientes, selecione minérios, aqueça metais na forja, molde lâminas na bigorna com precisão rítmica (*Método dos Cem Refinos*), tempere o aço no tanque e monte armas lendárias.

---

## 🎮 Visão Geral e Mecânicas Principais

O loop principal de gameplay segue um fluxo linear e baseado em habilidade para cada encomenda:

```text
Pedido do Cliente ➔ Seleção de Material/Receita ➔ Aquecimento (Forja) ➔ Martelada (Bigorna) ➔ Têmpera (Tanque) ➔ Montagem ➔ Entrega & Recompensas
```

### Fases da Forja
1. **Pedidos e Materiais (`OrderManager` / `MaterialCrateStation`):** Clientes encomendam armas específicas (como *Espada Simples*, adagas ou machados). Cada receita exige um metal específico (ex.: *Ferro*) e define janelas ideais de temperatura, número de golpes e tempo de têmpera.
2. **Aquecimento (`ForgeFurnaceStation`):** Aqueça a barra de metal na fornalha até atingir a faixa de temperatura ideal. Metal frio dificulta a modelagem; superaquecer queima o material e exige descarte na lixeira (`TrashStation`).
3. **Martelada — *O Método dos Cem Refinos* (`AnvilStation`):** Golpeie o metal incandescente no tempo certo para moldá-lo e expurgar impurezas, acumulando níveis de refino:
   * **Metal Comum (10 – 49 acertos):** Qualidade padrão e durabilidade básica.
   * **Metal Refinado (50 – 99 acertos):** Alta durabilidade e condutividade mágica.
   * **Cem Refinos (100+ acertos):** Qualidade lendária com brilho de ressonância dourada e multiplicadores de atributos.
4. **Têmpera (`QuenchTankStation`):** Submirja a lâmina quente no tanque de resfriamento pelo tempo exato. Retirar cedo deixa o metal macio; tempo excessivo causa microfissuras.
5. **Montagem e Avaliação (`AssemblyStation` / `DeliveryStation`):** Encaixe empunhaduras e guardas na bancada de montagem e entregue ao cliente. A nota final (**S, A, B, C, F**) é calculada com base na precisão de cada etapa:
   $$\text{Pontuação Final} = (\text{Precisão de Calor} \times 0{,}25) + (\text{Precisão de Martelada} \times 0{,}50) + (\text{Precisão de Têmpera} \times 0{,}25)$$

---

## ✨ Destaques Técnicos do Projeto

* **Modo Cooperativo Local (`CoopControls.inputactions` / `CoopWorkshopLayout`):** Suporte para múltiplos jogadores compartilhando a oficina, com identificadores visuais (`PlayerVisualIdentifier`) e animações dedicadas de transporte (`CarryIdle`, `CarryWalk`).
* **Perspectiva Isométrica e Ordenação Dinâmica:** Sistema customizado de profundidade (`IsometricDepthSorter`, `SmithySlopedPropDepth`, `SmithyShopCustomerDepth`) e colisões mapeadas para movimentação fluida em 8 direções (`N, NE, E, SE, S, SW, W, NW`).
* **Arquitetura Orientada a Dados (ScriptableObjects):** Configuração modular de metais (`MetalDataSO`) e receitas (`RecipeDataSO`) facilitando o balanceamento e a criação de novos equipamentos.
* **UI Mundial e Feedback Tátil:** Barras de progresso contextuais nas estações (`StationWorldUI`), destaque de foco (`StationFocusFeedback`), cursores personalizados (`ForgeCursorController`) e *juice* de interface (`PixelButtonJuice`, `MainMenuJuice`).
* **Ferramentas de Editor Customizadas:** Scripts em `Assets/MasterSmith/Editor` (`MasterSmithPrototypeBuilder` e `SmithyWorkshopIntegrator`) para automação e montagem rápida da oficina.

---

## 📂 Estrutura do Repositório

```text
Ironheart-Forge/
├── Assets/
│   ├── MasterSmith/
│   │   ├── Animations/        # Controladores e clipes (Blacksmith 8-direções e CoopBlacksmith)
│   │   ├── Art/               # Sprites de personagens, estações (Bigorna, Forja, Bancadas) e UI
│   │   ├── Data/              # Input Actions (CoopControls) e ScriptableObjects (Ferro, Espada Simples)
│   │   ├── Editor/            # Ferramentas de automação do Editor da Unity
│   │   ├── Prefabs/           # Prefabs principais (Player, ItemTeste)
│   │   ├── Resources/         # Artes de itens, loja, ícones, cursores e trilha sonora (.wav/.mp3)
│   │   ├── Runtime/           # Scripts C# principais (Máquina de estados, estações, controles, UI)
│   │   └── Scenes/            # Cenas do jogo (MainMenu, Workshop, Shop, GameplayScene, ForgeGame)
│   ├── Scenes/                # Cenas base do template
│   ├── Settings/              # Configurações do Universal Render Pipeline (URP 2D) e Input System
│   └── TextMesh Pro/          # Fontes e shaders TMP
├── Packages/                  # Dependências e manifesto de pacotes da Unity
└── ProjectSettings/           # Configurações gerais do projeto Unity
```

---

## 🛠️ Tecnologias Utilizadas

* **Engine:** Unity (Universal Render Pipeline - URP 2D)
* **Linguagem:** C#
* **Pacotes Principais:**
  * Unity Input System (`CoopControls.inputactions` & `InputSystem_Actions.inputactions`)
  * TextMesh Pro (UI e textos in-world)
  * 2D Renderer & Shader Graph

---

## 🚀 Como Executar o Projeto

1. **Clone o repositório:**
   ```bash
   git clone https://github.com/samuelueda2002-star/ironheart-forge.git
   ```
2. **Abra no Unity Hub:**
   * Adicione a pasta raiz do projeto clonado no **Unity Hub**.
   * Abra o projeto utilizando a versão da Unity compatível especificada em `ProjectSettings/ProjectVersion.txt`.
3. **Inicie o jogo:**
   * No painel *Project* da Unity, navegue até `Assets/MasterSmith/Scenes/`.
   * Abra a cena `MainMenu.unity` (ou diretamente `Workshop.unity` / `GameplayScene.unity` para testar a oficina).
   * Pressione o botão **Play** no topo do editor.

---

## 🗺️ Roadmap de Desenvolvimento

- [x] **Fase 1 — Protótipo do Loop Principal:** Movimentação isométrica, máquina de estados da forja (`ForgingCoreStateMachine`), estações de trabalho e sistema de pedidos.
- [x] **Fase 2 — Oficina Modular e Co-op:** Suporte a controles cooperativos, sistema de interação com salas/loja (`Shop.unity`) e UI contextual nas bancadas.
- [ ] **Fase 3 — Shaders e Polimento Visual:** Shader 2D dinâmico de temperatura do metal, partículas de faíscas/vapor e *camera shake* nos impactos.
- [ ] **Fase 4 — Expansão de Conteúdo e Economia:** Adição de 10+ receitas, 4 tiers de metais, sistema de upgrades de ferramentas na loja e sistema de Save/Load.

---

## 📄 Licença

Este projeto está sob desenvolvimento. Consulte o autor do repositório ([@samuelueda2002-star](https://github.com/samuelueda2002-star)) para informações sobre uso e distribuição.
