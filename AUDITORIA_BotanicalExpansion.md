# Auditoria técnica — Botanical Expansion

## Escopo

Revisão concentrada no catálogo de objetos comuns, no Adubo Entomológico, na integração com `AssetManager`/`EventManager`, no desbloqueio por Silas e na preservação dos Big Craftables. O projeto completo recebido também contém outras alterações recentes (Insectivora, Xadrezal, animações e assets); essas partes foram preservadas, sem reescrita fora do escopo necessário.

## Problemas encontrados e correções

### 1. Objetos comuns não estavam integrados ao fluxo de assets

O projeto já continha `BotanicalObject`, `ObjectItemData`, `ObjectManager` e a definição do fertilizante, mas o catálogo não estava conectado ao ciclo de inicialização e publicação de dados.

**Correção:**

- `ModEntry` instancia `ObjectManager` e o injeta em `AssetManager` e `EventManager`.
- `AssetManager` publica objetos comuns em `Data/Objects`.
- Receitas desses objetos entram em `Data/CraftingRecipes` com `isBigCraftable=false`.
- A textura é carregada pelo nome configurado em `ObjectItemData.TextureName`.
- O projeto copia todos os arquivos sob `assets/**` para a saída, e não apenas os assets de efeitos. Isso inclui `assets/entomologicalFertilizer.png`.

### 2. Modelo de dados incompatível com fertilizantes

`ObjectItemData` usava `ProduceType` como representação da categoria. Isso não é adequado para um fertilizante, cuja categoria do Stardew Valley é `-19`. A definição também passava `category` ao construtor, embora o construtor anterior não aceitasse esse parâmetro.

**Correção:** `ObjectItemData.Category` agora é um `int`, aceita a categoria nativa `-19` e permite definir tipo e textura. O fertilizante é publicado como objeto comum do tipo `Basic`, não comestível (`Edibility=-300`) e categoria de fertilizante.

### 3. Responsabilidade de eventos estava na habilidade do objeto

A habilidade do fertilizante tentava registrar/interceptar o evento por conta própria. Além de contrariar a arquitetura central do projeto, o rascunho usava `e.Suppress()`, método que não pertence ao padrão atual de `ButtonPressedEventArgs`.

**Correção:**

- `ObjectAbility` não registra eventos.
- `EventManager` registra `ButtonPressed` uma única vez e encaminha o evento às habilidades dos objetos.
- A habilidade retorna `true` quando tratou a interação; o `EventManager` chama `helper.Input.Suppress(e.Button)`.
- Antes de processar a entrada, o gerenciador verifica `e.IsSuppressed(e.Button)`.

Isso separa a regra do objeto da infraestrutura do SMAPI.

### 4. Aplicação do fertilizante

O adubo é aplicado com o botão de uso de ferramenta sobre `HoeDirt`. O código reconhece terra arada comum e o solo interno de `IndoorPot`.

- Funciona em solo vazio, antes do plantio, ou com uma cultura já plantada.
- Consome uma unidade do item apenas quando consegue aplicar.
- Uma segunda aplicação no mesmo solo é bloqueada e não consome outro item.
- O marcador persistente fica no `modData` do `HoeDirt`, então o efeito acompanha o solo e permanece entre colheitas de plantas de rebrota.

### 5. Bônus de colheita e rebrota

A lógica anterior tinha problemas de temporização: reduzir contadores diariamente pode interferir nas fases de crescimento e a tentativa de bônus precisa ocorrer somente quando a colheita realmente foi concluída.

**Correção:** a habilidade aplica um postfix em `Crop.harvest` e só modifica a colheita após confirmar sucesso. O adubo não reduz fases de crescimento nem altera o contador em dias comuns.

Distribuição implementada (parâmetro de balanceamento escolhido, pois a especificação não fixou percentuais):

| Resultado | Probabilidade |
|---|---:|
| +1 item | 45% |
| +2 itens | 25% |
| +3 itens | 10% |
| Sem item extra | 20% |

Assim, uma colheita-base de 1 unidade pode resultar em 1, 2, 3 ou 4 unidades no total. Para culturas de rebrota, cada colheita bem-sucedida reduz em 1 o contador de rebrota recém-definido, com limite mínimo de zero. O bônus é independente da redução do contador.

O tratamento de itens extras considera inventário cheio (os extras caem no chão), colheita com foice e colheita por Junimos (os extras são enviados ao depósito da cabana). A redução de rebrota também é aplicada se uma cultura não tiver um ID de produto válido para gerar bônus.

### 6. Carta, missão e receita ensinada por Silas

Foi concluído o fluxo de desbloqueio:

1. Silas precisa já ter surgido na história dos irmãos.
2. Ao alcançar **6 corações** com Silas, o jogador recebe a carta `Uma pesquisa entomológica`.
3. Após ler a carta, a missão nativa `Uma amostra para Silas` é adicionada ao diário.
4. A missão exige entregar **1 Essência Entomológica** ao NPC cujo ID interno é `BotanicalBrother` (nome visível: Silas).
5. Quando a missão é concluída, o jogador aprende a receita e ela é inserida no livro pessoal de receitas.

A receita permanece oculta antes do desbloqueio (`unlockCondition="null"`). A fórmula mantida na definição é **1 Essência Entomológica + 5 Pedras → 5 unidades de Adubo Entomológico**. A descrição do item foi atualizada para explicar o bônus de colheita e a redução de rebrota.

O requisito de seis corações foi escolhido como valor inicial e está centralizado em `EntomologicalFertilizerQuestManager.RequiredHearts`, podendo ser ajustado sem alterar a lógica da missão.

### 7. Big Craftables

O registro de `Data/BigCraftables`, o carregamento das texturas de Big Craftables e o indicador `isBigCraftable=true` nas respectivas receitas foram preservados. A nova publicação de objetos comuns foi acrescentada em loops separados; não substitui nem altera os caminhos de `BigCraftableManager`.

O `LunarIdol` continua registrado pelo `BigCraftableManager` e permanece no fluxo de Big Craftables. A alteração ampla do `csproj` apenas garante que os assets de todas as pastas sob `assets/**` sejam copiados para a saída do mod.

## Arquivos principais alterados

- `Data/ObjectItemData.cs`
- `Objects/Abilities/ObjectAbility.cs`
- `Objects/Abilities/EntomologicalFertilizerAbility.cs`
- `Objects/Definitions/EntomologicalFertilizer.cs`
- `Systems/ObjectManager.cs`
- `Systems/AssetManager.cs`
- `Systems/EventManager.cs`
- `NPCs/Storyline/EntomologicalFertilizerQuestManager.cs`
- `NPCs/Storyline/Mail.json`
- `NPCs/Characters/Brother/Brother.cs`
- `ModEntry.cs`
- `BotanicalExpansion.csproj`

## Verificações executadas

- JSON preenchidos do projeto parseados com sucesso.
- `BotanicalExpansion.csproj` parseado como XML.
- 96 arquivos C# passaram pela verificação lexical de balanceamento de delimitadores.
- `git diff --check` sem erros.
- `assets/entomologicalFertilizer.png` conferido: 16×16 pixels, RGBA com transparência.
- Verificações estáticas confirmaram a ligação do `ObjectManager`, publicação do objeto/receita/missão, carregamento da textura, registro central de eventos, suporte a vasos e desbloqueio da receita por missão.

## Limitações de validação

Não foi possível executar `dotnet build` nem iniciar o Stardew Valley/SMAPI neste ambiente: `dotnet`, `msbuild`, `csc`, `mcs` e `csi` não estão instalados e as assemblies do jogo/SMAPI não estão disponíveis. Portanto, as verificações acima são estáticas; **não afirmo que o projeto foi compilado ou testado em execução**. A validação final deve incluir build com o SDK .NET 6 e teste no Stardew Valley com SMAPI, sobretudo aplicação do fertilizante em solo/vaso, colheitas de rebrota, entrega da missão a Silas e registro do Ídolo Lunar.

## Referências técnicas consultadas

- [Stardew Valley Wiki — Modding: Quest data](https://wiki.stardewvalley.net/Modding%3AQuest_data): formato dos campos de `Data/Quests` e requisito `ItemDelivery`.
- [Stardew Valley Wiki — Migração para 1.6.16](https://stardewvalleywiki.com/Modding%3AMigrate_to_Stardew_Valley_1.6.16): coleção `questsCompleted` disponível a partir da versão 1.6.16; o código usa reflexão e fallback para versões anteriores.
- [SMAPI — IInputHelper](https://github.com/Pathoschild/SMAPI/blob/develop/src/SMAPI/IInputHelper.cs): supressão de entrada através de `IInputHelper.Suppress`.
- [SMAPI Wiki — Eventos de entrada](https://wiki.stardewvalley.net/Modding%3AModder_Guide/APIs/Events): `ButtonPressedEventArgs`, `IsSuppressed` e posição `GrabTile`.
