# Auditoria técnica e arquitetural — Botanical Expansion

**Projeto:** Botanical Expansion  
**ID:** `Expedito.BotanicalExpansion`  
**Versão do manifesto:** `1.0.0`  
**Alvo .NET:** `net6.0`  
**SMAPI mínimo declarado:** `4.5.2`  
**Escopo:** código-fonte, Furniture, catálogos, assets, eventos, Harmony, animações, NPCs, lojas, efeitos e integração entre subsistemas.

---

## 1. Resumo executivo

A revisão identificou uma mistura de responsabilidades em algumas habilidades, uma incompatibilidade importante entre o modelo de Furniture usado pelo código e o formato de dados do Stardew Valley 1.6, falhas de integração entre eventos e alterações no mundo, além de pontos onde os catálogos poderiam sobrescrever itens silenciosamente.

Foram feitas alterações para:

- adequar o registro de Furniture ao formato de `Data/Furniture` da linha 1.6;
- dividir catálogo, dados, interação e patches dos móveis;
- separar a instalação dos patches Harmony do registro de eventos SMAPI;
- retirar ações de lojas do `EventManager` e colocá-las em `ShopActionManager`;
- retirar um comando de diagnóstico de dentro do `NPCAssetManager` e colocá-lo em `NPCConsoleManager`;
- extrair renderização e patches visuais de algumas habilidades;
- corrigir a finalização de estados de animação;
- evitar invalidar a enumeração de `terrainFeatures` durante propagação de cultivos;
- detectar colisões de IDs em `Data/Objects` antes de publicar os dados;
- tornar os catálogos mais consistentes na validação de IDs e duplicatas.

**Estado geral:** a estrutura ficou mais separada e vários problemas identificáveis por inspeção estática foram corrigidos. Após esta primeira revisão, o usuário executou `dotnet build` e encontrou cinco erros e cinco avisos que não haviam sido detectados sem compilador. As causas foram analisadas e corrigidas nesta revisão complementar. A compilação posterior às correções ainda precisa ser confirmada no ambiente com o SDK .NET instalado.

## 2. Limitações da auditoria

O ambiente usado para esta revisão não possui `dotnet`, `msbuild`, `csc`, `mcs` ou `mono`. Portanto, **não foi possível executar uma compilação C# real**. As validações realizadas foram estáticas: análise do código, conferência de assinaturas conhecidas, verificação de delimitadores, `git diff --check`, parsing de JSON/XML/TMX e inspeção dos arquivos PNG.

Isso significa que este relatório não afirma que o projeto compila ou que foi testado dentro do Stardew Valley. A etapa final ainda precisa ser feita no ambiente de desenvolvimento que possui o SDK .NET 6, as referências do Stardew Valley e o SMAPI.

O ZIP original continha alterações locais e arquivos não rastreados. Eles foram preservados; apenas diretórios gerados (`.git`, `bin`, `obj` e caches) foram excluídos do pacote final.

---

## 3. Furniture — revisão detalhada

### 3.1 Problema estrutural encontrado

O código original tentava trabalhar com um modelo `FurnitureData`, incompatível com o formato de Furniture da linha 1.6 usado pelo projeto. Em Stardew Valley 1.6, `Data/Furniture` é um dicionário `string -> string`: a chave é o ID não qualificado e o valor contém os campos separados por `/`.

O registro agora usa:

```csharp
asset.AsDictionary<string, string>().Data
```

e monta os 12 campos no formato legado:

| Índice | Campo | Valor registrado |
|---:|---|---|
| 0 | Name | ID interno |
| 1 | Type | `decor` |
| 2 | Tilesheet size | largura e altura em tiles ou `-1` |
| 3 | Bounding box size | largura e altura em tiles ou `-1` |
| 4 | Rotations | `1`, `2` ou `4` |
| 5 | Price | preço |
| 6 | Placement restriction | `-1`, `0`, `1` ou `2` |
| 7 | Display name | nome exibido |
| 8 | Sprite index | índice no spritesheet |
| 9 | Texture | nome do asset da textura |
| 10 | Exclude from random sale | `true` ou `false` |
| 11 | Context tags | tags separadas por espaço |

Os valores de tamanho são formatados como `largura altura`; `-1` pede ao jogo o tamanho padrão do tipo. A restrição `0` representa colocação somente em interiores. O esquema e os valores foram conferidos na documentação de modding do jogo.

### 3.2 Separação implementada

O Furniture foi dividido em responsabilidades distintas:

- `FurnitureItemData`: dados e validação da definição;
- `BotanicalFurniture`: entidade de definição do móvel;
- `FurnitureManager`: catálogo, busca por ID e proteção contra duplicatas;
- `FurnitureAbility`: tipo-base de comportamento sem dependências de SMAPI;
- `FixedDecorAbility`: configuração das mensagens e do comportamento de decorativo fixo;
- `AssetManager`: publicação em `Data/Furniture` e carregamento da textura;
- `FurnitureInteractionManager`: eventos específicos, patches Harmony, identificação de móveis fixos e diálogo;
- `AbilityPatchManager`: coordenação da instalação dos patches no início do mod.

Os métodos Harmony usados para a interação foram conferidos contra a implementação de `Furniture`: `canBeRemoved(Farmer)` e `checkForAction(Farmer, bool)`. Os patches só interceptam os móveis marcados com as chaves de `modData` do mod; os demais continuam usando o comportamento vanilla.

### 3.3 Integração das duas texturas recebidas nesta revisão

O novo ZIP contém as duas texturas solicitadas:

- `assets/WizardSeedPotDecor_furniture.png` — vaso com a semente;
- `assets/WizardPlantPotDecor_furniture.png` — vaso com a muda.

Ambos os arquivos foram verificados: são PNG RGBA de **16×32 pixels**, exatamente o tamanho esperado por uma peça configurada como `1×2` tiles. Foram adicionadas duas definições separadas ao catálogo:

- `WizardSeedPotDecor`, para o estágio da semente;
- `WizardPlantPotDecor`, para o estágio após a germinação.

Os IDs foram prefixados com `Expedito.BotanicalExpansion_` para reduzir risco de colisão com IDs vanilla ou de outros mods. `FurnitureManager` registra as duas definições; `AssetManager` publica ambas em `Data/Furniture` e carrega cada textura pelo sufixo correspondente. Os nomes dos arquivos, os sufixos e os caminhos de asset coincidem.

**Pendência de cena:** o código ainda não instancia automaticamente nenhum dos dois móveis em uma localização. Também não há chamada a `FurnitureInteractionManager.MarkAsFixed(...)`. Portanto, as duas definições e texturas ficam registradas e prontas para serem instanciadas, mas não aparecem espontaneamente no mapa nem recebem a proteção/interação especial até que uma instância seja criada e marcada. Não foram inventadas coordenadas nem comandos de evento porque o ZIP não especifica em qual mapa/posição cada estágio deve aparecer.

---

## 4. Separação de eventos, patches, assets e animações

### 4.1 Eventos SMAPI e patches Harmony

Foi criado `AbilityPatchManager` para coordenar patches Harmony das habilidades de plantas, objetos e Furniture. O `EventManager` não instala mais esses patches.

O `EventManager` ficou responsável pelos eventos transversais do jogo e pelo encaminhamento para as habilidades de plantas e objetos: início/fim do dia, atualização periódica, mudança de mapa, retorno ao título, renderização e entrada do jogador.

Eventos especializados continuam nos managers dos subsistemas que os utilizam. Isso é intencional: por exemplo, solo aquático, efeitos ambientais, lojas, NPCs e interações de Furniture mantêm seus próprios managers. Centralizar tudo no `EventManager` criaria um ponto único excessivamente acoplado.

### 4.2 Lojas

A inscrição de ações de tile das lojas customizadas foi retirada do `EventManager` e passou para `ShopActionManager`. A integração de escambo no `ShopMenu` continua em `ShopMenuBarterIntegration` e seus patches específicos.

### 4.3 NPCs

O comando de diagnóstico `check_npc` estava sendo registrado dentro do `NPCAssetManager`, misturando depuração com carregamento de assets. Ele foi movido para `NPCConsoleManager`. O `NPCAssetManager` continua responsável por dados, diálogos, agendas, retratos, sprites e eventos compartilhados dos NPCs.

Arquivos JSON vazios são tratados como placeholders e convertidos em dicionários vazios, sem tentar desserializar conteúdo de zero bytes. Isso evita warnings de sintaxe falsos enquanto os diálogos e agendas ainda estão incompletos.

### 4.4 Animações

A lógica compartilhada de seleção e temporização dos frames permanece em `AnimationManager`.

- `FurrowWandererRenderer` concentra carregamento/uso da textura e desenho da Peregrina do Sulco; `FurrowWandererAbility` mantém a máquina de estados e o movimento.
- `InsectivoraVisualController` concentra atualização do estado visual, cache visual e desenho/patch do spritesheet da Insectivora; a habilidade mantém alimentação, digestão e integração com os eventos.
- `LunariaPatches` concentra os patches e o desenho especial da Lunária; `LunariaAbility` mantém o progresso de crescimento.
- `LunarLotusPatches` concentra o patch e a composição dos sprites do Lótus-Lunar; `LunarLotusAbility` mantém o estado da flor, colheita e rebrota.

O uso de `Game1.content.Load` dentro de um renderer/patch é consumo de um asset já publicado pelo `AssetManager`, não registro duplicado do asset. Os registros de textura do mod ficam centralizados nos managers de assets.

### 4.5 Big Craftables

`BigCraftableAbility` tinha callbacks vazios de eventos que nenhum manager encaminhava. Como o Ídolo Lunar atualmente usa sua habilidade apenas como configuração consultada por `MoonlightEffect`, esses callbacks não utilizados foram removidos para não sugerir uma integração que não existia.

---

## 5. Bugs e correções adicionais

### 5.1 Enumeração de terrenos durante propagação

O processamento de `DayStarted` percorre os `terrainFeatures` das localizações. A habilidade `Propagation` pode inserir novos `HoeDirt` durante esse processamento. Alterar a coleção durante a enumeração podia invalidá-la e causar `InvalidOperationException`.

A iteração agora usa uma cópia (`Pairs.ToList()`) no ponto em que há possibilidade de inserir novos terrenos. Isso permite que a propagação adicione o novo cultivo sem invalidar o enumerador atual.

### 5.2 Estado de animação ao fechar

Ao terminar a animação `CloseRest`, `AnimationManager` mudava o modo para `Idle`, mas mantinha a faixa de spritesheet e o frame final. O controller da Insectivora não necessariamente chamava `SetIdle` imediatamente depois, então o tempo continuava sendo acumulado em estado ocioso e a próxima abertura podia começar no frame incorreto.

A conclusão de `CloseRest` agora reinicia o frame, zera o tempo acumulado e limpa a faixa ativa. `Update` também interrompe explicitamente o acúmulo de tempo quando recebe um estado `Idle`.

### 5.3 IDs de objetos

Sementes, colheitas e objetos comuns são publicados no mesmo asset `Data/Objects`. Antes, definições de catálogos separados podiam usar o mesmo ID e uma escrita posterior sobrescrever a anterior sem aviso.

`AssetManager` agora valida todos esses IDs em conjunto, sem diferenciar maiúsculas/minúsculas, antes de registrar o evento de assets. Uma colisão passa a gerar uma exceção com o ID conflitante, em vez de sobrescrever silenciosamente o dado.

Também foram reforçadas as validações de duplicidade e busca nos managers de plantas, Big Craftables, objetos comuns, Furniture, lojas, efeitos e NPCs.

### 5.4 Correções pontuais de código e integração

Durante a revisão foram corrigidos também:

- referência a uma variável `helper` inexistente no carregamento de texturas do patch do Lótus-Lunar;
- caminhos de retorno do método de interação do Lótus-Lunar, que agora retornam `bool` em todos os fluxos;
- chamada de reflexão usada para localizar um método sem parâmetros nos patches da Lunária;
- incompatibilidade de acesso a dados de objetos na lógica de terreno da Peregrina do Sulco;
- leitura do estado ativo da missão entomológica, que agora diferencia `true`, `false` e ausência de informação;
- responsabilidades do comando de depuração de NPC e dos registros de ação das lojas.


### 5.5 Diagnósticos de compilação reportados pelo usuário e correções

Depois da primeira entrega, o usuário executou `dotnet build` no projeto e forneceu os diagnósticos abaixo. A análise foi feita contra os arquivos e as alterações desta auditoria; os cinco erros e os cinco avisos foram tratados individualmente.

| Diagnóstico | Causa real | Correção aplicada |
|---|---|---|
| `LunariaAbility.cs(184) CS0103`: `EnvironmentalEffectManager` não existe no contexto | A habilidade passou a consultar o manager de efeitos ambientais após a separação de responsabilidades, mas o arquivo não importava `BotanicalExpansion.EnvironmentalEffects`. | Adicionado `using BotanicalExpansion.EnvironmentalEffects;`. A consulta continua na habilidade porque ela pergunta ao sistema ambiental se o tile está sob luar; o registro e a gestão dos efeitos permanecem no manager. |
| `InsectivoraVisualController.cs(92,162) CS0103`: `Context` não existe | `Context` é fornecido pelo namespace `StardewModdingAPI`, mas o controller só importava `StardewModdingAPI.Events`. | Adicionado `using StardewModdingAPI;`. Não foi criado wrapper ou estado duplicado para contornar a dependência. |
| `AssetManager.cs(132,432) CS0176`: método estático acessado por referência de instância | `GetFurnitureTextureAssetName` e `GetFurnitureTextureKey` foram corretamente declarados `static`, mas as duas chamadas continuaram usando `this.`. | As chamadas agora são qualificadas por `AssetManager`, mantendo os helpers puros e sem estado. |
| `InsectivoraVisualController.cs(99,165) CS8600`: possível atribuição nula a `GameLocation` não anulável | `Game1.currentLocation` é anulável; o guard anterior lia a propriedade e depois ela era consultada novamente na atribuição, então o compilador não podia manter a garantia de não nulidade. | A propriedade agora é capturada uma única vez em `GameLocation? location` e validada antes do uso. |
| `InsectivoraVisualController.cs(103,168) CS8602`: possível desreferência nula | Avisos em cascata da atribuição potencialmente nula de `location`; a coleção `terrainFeatures` era acessada depois da leitura insegura. | O acesso só ocorre após o guard `if (location == null) return;`. Isso também evita reler `Game1.currentLocation` durante uma transição de mapa. |
| `FurnitureInteractionManager.cs(127) CS8604`: possível argumento nulo para `ShowDialogue` | `TryGetFixedAbility` retornava `bool`, mas declarava o parâmetro `out FixedDecorAbility?` sem contrato de nulabilidade. O compilador não sabia que `true` implicava uma habilidade válida. | Adicionado `[NotNullWhen(true)]` ao parâmetro `out`, com `System.Diagnostics.CodeAnalysis`. O retorno verdadeiro agora comunica formalmente a garantia que o método já implementava. |

Nenhum aviso foi silenciado com `!` nem com supressões do compilador. As correções alinham o fluxo de nulabilidade e os contratos reais dos métodos.

**Limite de validação:** o container desta revisão continua sem `dotnet`, `msbuild`, `csc`, `mcs` e `mono`; portanto, não foi possível executar um segundo build após aplicar as correções. O log fornecido confirma os diagnósticos da versão anterior, não o resultado da versão corrigida.

---

## 6. Revisão geral do projeto

### 6.1 Estrutura atual

Os principais limites de responsabilidade estão assim:

| Área | Responsabilidade principal |
|---|---|
| `PlantManager` | Catálogo e busca de plantas |
| `ObjectManager` | Catálogo e busca de objetos comuns |
| `BigCraftableManager` | Catálogo de Big Craftables |
| `FurnitureManager` | Catálogo de Furniture |
| `AssetManager` | Publicação dos dados de jogo e dos assets do mod |
| `EventManager` | Eventos transversais e encaminhamento a habilidades |
| `AbilityPatchManager` | Instalação dos patches Harmony das habilidades |
| `AnimationManager` | Temporização, seleção e desenho de frames reutilizáveis |
| `ShopActionManager` | Ações de tile das lojas |
| `ShopMenuBarterIntegration` | Integração da máquina de escambo ao menu de loja |
| `AquaticSoilManager` | Solo aquático, validação e integração do plantio |
| `EnvironmentalEffectManager` | Registro e consulta de efeitos ambientais |
| `EffectManager` | Efeitos aplicados ao jogador |
| `NPCManager` | Catálogo dos NPCs e residências |
| `NPCAssetManager` | Assets e dados dos NPCs |
| `NPCConsoleManager` | Comandos de diagnóstico de NPC |
| `NPCResidenceManager` | Criação e integração das residências |
| `SiblingsStorylineManager` | Progressão narrativa dos irmãos |

### 6.2 Memória e caches

Na inspeção não apareceu um cache que cresça indefinidamente sem critério. Os estados visuais da Insectivora removem chaves obsoletas e são limpos ao mudar de mapa, iniciar o dia ou voltar ao título. O cache de ídolos lunares é invalidado quando a lista de objetos muda e limpo nos eventos de ciclo de jogo. O estado de diálogo dos móveis é limpo no início do dia e ao retornar ao título. A lista de Peregrinas é removida quando cada atividade termina e também é limpa ao retornar ao título.

Isso não substitui uma medição de memória dentro do jogo, mas não foi encontrado, na leitura estática, um caminho óbvio de crescimento infinito nesses caches.

### 6.3 Pontos que ainda merecem refatoração futura

Estes pontos não foram tratados como bugs confirmados e não foram submetidos a uma extração ampla sem compilação/teste do jogo:

- `FurrowWandererAbility` ainda concentra uma máquina de estados extensa (877 linhas). A renderização já foi extraída; uma próxima etapa poderia separar planejamento de movimento e avaliação de terreno.
- `NPCResidenceManager` permanece extenso (696 linhas). Pode ser dividido entre edição/carregamento do mapa, posicionamento e ciclo de vida da residência.
- `AssetManager` reúne diversos editores de dados e carregadores de textura (527 linhas). Uma evolução possível é separar editores de `Data/*` do roteamento de assets gráficos, mantendo um único ponto de registro se desejado.
- `InsectivoraVisualController` percorre as `terrainFeatures` da localização atual a cada atualização para manter as animações sincronizadas. As coleções auxiliares foram reutilizadas e estados antigos são removidos, mas vale medir o custo em fazendas com muitas plantações.
- Habilidades que usam Harmony/reflection dependem de assinaturas internas do jogo. Os métodos foram conferidos para a versão-alvo disponível na pesquisa, mas devem ser verificados novamente quando o jogo/SMAPI for atualizado.

---

## 7. Verificações estáticas realizadas

| Verificação | Resultado |
|---|---|
| `git diff --check` | Passou, sem erros de whitespace |
| Delimitadores `{}`, `[]`, `()` nos arquivos C# | Sem desequilíbrios encontrados |
| Parsing do `.csproj` | Válido |
| Parsing dos mapas TMX | Os 2 mapas foram parseados |
| Referências de tilesheets nos mapas | Nenhuma referência ausente identificada na varredura anterior |
| Arquivos JSON | 13 arquivos: 5 não vazios válidos e 8 vazios; nenhum JSON não vazio malformado |
| PNGs | 36 arquivos na pasta `assets`; as duas texturas de Furniture foram verificadas em RGBA 16×32 |
| Subscrições SMAPI dentro de `Abilities`, `Furniture`, `Objects` e `BigCraftables` | Nenhuma subscrição direta encontrada |
| Registro de assets dentro dessas classes de domínio | Nenhum `LoadFromModFile` ou `ModContent.Load` encontrado |
| Referência a `FurnitureData` | Removida do código executável; comentário explica o formato 1.6 |
| Referência a variável `helper` inexistente no patch do Lótus-Lunar | Não encontrada |
| Duplicatas adjacentes de rótulos `case` | Nenhuma encontrada pela varredura heurística |
| Compilação C# real | O usuário executou um build e reportou 5 erros/5 avisos; todos foram corrigidos estaticamente nesta revisão, mas o build posterior não pôde ser executado aqui |

Os oito JSON vazios são placeholders existentes no projeto e são tratados pela leitura de conteúdo do `NPCAssetManager` como dicionários vazios. Eles não foram preenchidos com conteúdo inventado.

### Assets de Furniture

As texturas `WizardSeedPotDecor_furniture.png` e `WizardPlantPotDecor_furniture.png` estão presentes e foram integradas às respectivas definições. Ambas foram verificadas como PNG RGBA de 16×32. A ausência de textura registrada na primeira auditoria foi resolvida pelo novo ZIP; a pendência restante é a instanciação dos móveis na cena pretendida.

---

## 8. Roteiro de testes obrigatórios no jogo

Antes de distribuir ou considerar esta versão concluída, executar no ambiente real:

1. Compilar com o SDK .NET 6, Pathoschild.Stardew.ModBuildConfig 4.4.0 e referências de Stardew/SMAPI compatíveis.
2. Iniciar o jogo e confirmar que `Data/Furniture` contém as duas definições e que os assets `Expedito.BotanicalExpansion/WizardSeedPotDecor_furniture` e `Expedito.BotanicalExpansion/WizardPlantPotDecor_furniture` são carregados sem erro.
3. Quando as instâncias forem adicionadas ao mapa/cena planejada, marcar cada uma com `FurnitureInteractionManager.MarkAsFixed`, testar o diálogo de cada estágio e confirmar que a remoção é bloqueada.
4. Testar propagação no início do dia com várias plantas próximas e confirmar que não ocorre erro de enumeração.
5. Testar Insectivora: alimentação, persistência dos três dias, animação durante digestão, coleta da essência, nova alimentação e bloqueio de colheita vanilla.
6. Testar Adubo Entomológico: aplicação em `HoeDirt` e `IndoorPot`, colheita normal, colheita de foice, colheita por Junimo, bônus e redução do tempo de rebrota.
7. Testar Lunária em dia/noite e sob o raio do Ídolo Lunar; validar progresso, spritesheet e interação.
8. Testar Lótus-Lunar: flor noturna, baga, colheitas independentes, período de rebrota e fallback visual quando uma textura falhar.
9. Testar Peregrina do Sulco: saída da casa, movimento, obstáculos, replantação, mudança de mapa, fim do dia e retorno ao título.
10. Testar Xadrezal, Heteroflora, lojas/escambo, solo aquático, efeitos, NPCs, diálogos, residências, agendas e eventos em um save de teste.
11. Conferir o SMAPI log completo e observar CPU/memória durante uma sessão longa, especialmente com muitas Insectivoras e Peregrinas ativas.

---

## 9. Referências técnicas

- Stardew Valley Wiki — [Modding:Furniture data](https://stardewvalleywiki.com/Modding:Furniture_data): formato atual de `Data/Furniture`, campos, tamanhos e restrições de posicionamento.
- Stardew Valley Wiki — [Stardew Valley 1.7 migration notes](https://stardewvalleywiki.com/Modding:Migrate_to_1.7): referência para distinguir a estrutura atual da migração futura.
- Código de referência de `StardewValley.Objects.Furniture` — [StardewValleyDecompiled/Furniture.cs](https://github.com/Dannode36/StardewValleyDecompiled/blob/main/Stardew%20Valley/StardewValley.Objects/Furniture.cs): assinaturas de `canBeRemoved(Farmer)` e `checkForAction(Farmer, bool)`.

---

## 10. Conclusão

A arquitetura de Furniture, eventos, patches e animações ficou mais coerente. A revisão complementar corrigiu cada diagnóstico de compilação reportado, integrou as duas texturas de Furniture como definições distintas e manteve as responsabilidades de assets, catálogo e interação nos respectivos managers.

**O projeto ainda não deve ser considerado validado para distribuição.** O build posterior às correções precisa ser executado no ambiente com o SDK .NET 6 e as referências do jogo/SMAPI. Além disso, os dois móveis ainda precisam ser instanciados no mapa/cena correta e marcados como fixos para que a interação especial seja exercida. O ZIP desta entrega preserva o código e os assets, sem metadados Git ou artefatos de compilação.
