# NPCs do Botanical Expansion — infraestrutura

## Camadas (uma responsabilidade por classe)
| Camada | Classe | Papel |
|---|---|---|
| Definição | `Definitions/BotanicalNPC`, `NPCDefinition` | Um NPC = id + definição composta |
| Dados | `NPCData/*` | Identidade (inclui regra de aniversário), spawn, conteúdo (pastas), desbloqueio, presentes |
| Registro | `Systems/NPCManager` | Lista de NPCs e residências. **Novo NPC = nova classe + 1 linha em `RegisterNPCs`** |
| Assets | `Systems/NPCAssetManager` | Data/Characters, texturas, retratos, gostos, diálogos, agendas, noivado, eventos |
| Residência | `Systems/NPCResidenceManager`, `Residences/*` | Local do interior, mapa exterior colado (sem substituir mapas) |
| Narrativa | `Storyline/SiblingsStorylineManager` | Cartas, etapas, momento exato em que os NPCs passam a existir |

## Conteúdo futuro (já tem onde entrar)
- Diálogo: `NPCs/Dialogues/Characters/<Pasta>/Default.json` e `Marriage.json` (dicionário chave → texto).
- Noivado: `.../Engagement.json` (publicado em Data/EngagementDialogue).
- Agenda: `NPCs/Schedules/Characters/<Pasta>.json`.
- Eventos/cenas: `NPCs/Events/Shared/SiblingEvents.json` no formato `{ "WizardHouse": { "<ID>/<precondições>": "<script>" } }`.
  Os IDs das cenas obrigatórias estão em `SiblingsStorylineManager` (`SeedSceneEventId`, `EmergenceEventId`).
- Cartas: `NPCs/Storyline/Mail.json` (texto atual é PROVISÓRIO).
- Presentes: `NPCGiftData` na classe do NPC. Loja: o balcão do interior já existe; a loja entra depois.
- Festivais (`Festivals.json`): sem mecanismo ainda (o jogo os define em Data/Festivals).

## Depuração (console do SMAPI)
- `botanical_story` — estado; `botanical_story scene1|scene2|day` — força etapas.
- `botanical_house` — onde a casa foi colocada.

## Assets (convenção `assets/<IdDoNPC>_*.png`)
`_sprites.png` (64×128: 4 direções × 4 quadros), `_retratos.png` (128×192: 6 expressões em 2 colunas).
Faltam, para casamento/dança: quadros extras do spritesheet (beijo, casamento, Dança das Flores, dormir).
Os rascunhos originais (`NPCs_Botanicos_Etapa_Sprites_Rascunho`) NÃO foram sobrescritos; os sprites foram redesenhados.
