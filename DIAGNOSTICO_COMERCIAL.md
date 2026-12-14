# Botanical Expansion — relatório da revisão e correção do comércio

## Escopo analisado

Foram comparados os dois ZIPs fornecidos:
- `BotanicalExpansion(10)(1).zip` — projeto original.
- `BotanicalExpansion_corrigido(2).zip` — projeto anteriormente refatorado.

A implementação final parte do projeto refatorado, preserva os demais sistemas e altera apenas a integração comercial necessária. Os diretórios gerados `bin/` e `obj/` não foram copiados para o pacote final, para evitar distribuir DLLs e saídas de build antigas que não correspondem ao código-fonte entregue.

## Diagnóstico comparativo

### Projeto original

1. `SeedData` separava `ShopId` de `ShopTradeData`, e `ShopTradeData` aceitava somente um item exigido. Não era possível descrever uma receita composta.
2. `AssetManager` adicionava sementes com `ShopId` às lojas vanilla por ouro. A `MuddyRoot` estava associada à `ShadowShop`, contrariando a regra comercial definida para o mod.
3. Havia inconsistência de construtores: `ModEntry` instanciava `ShopManager` com uma loja e `EventManager` com dois argumentos, mas as versões originais dessas classes expunham construtores incompatíveis. O `EventManager` original também atribuía `shopManager` sem recebê-lo como parâmetro.
4. A loja noturna e o cadastro de lojas já existiam; não havia motivo para substituir toda a arquitetura de lojas.

### Projeto anteriormente refatorado

Alterações úteis que foram preservadas:
- Receita de escambo passou a ser parte de `SeedData`.
- `ShopTradeData` passou a aceitar uma coleção de requisitos.
- Foi criada a classe `ShopTradeRequirement`.
- O cadastro explícito de lojas em `ShopManager` passou a corresponder ao uso em `ModEntry`.
- A semente Raiz-de-Lodo deixou de ser adicionada à loja vanilla por ouro.
- A loja noturna passou a registrar Silas e Selene como proprietários.

Problemas identificados e corrigidos:
1. `AssetManager` exportava apenas o primeiro ingrediente para `TradeItemId`. Os demais não eram apresentados no catálogo.
2. O diálogo de Silas continha o preço completo da Mandrágora Carmesim; essa informação foi removida do diálogo.
3. O `EventManager` acumulava validação, cálculo e cobrança de escambo. Essa lógica foi extraída para `ShopTradeManager`.
4. A quantidade validada era calculada a partir do máximo que o inventário permitia pagar, em vez de validar a quantidade que o clique do `ShopMenu` realmente tentaria comprar. Isso poderia permitir uma compra em lote maior que a quantidade validada.
5. O `ShopMenu` calcula a quantidade de compra consultando a moeda da loja. Como o preço do produto é zero, a compra em lote ainda podia depender do ouro do jogador. Foi incluído um patch limitado às lojas do mod para que o ouro não interfira no cálculo.
6. A loja agora declara explicitamente `SalableItemTags` vazio, impedindo que itens do jogador sejam vendidos ali.

## Implementação entregue

### Receita de escambo

A receita permanece declarada junto aos dados da semente, não dentro do código de renderização:

| Ingrediente | Quantidade por semente |
|---|---:|
| Essência Nula — `(O)769` | 1 |
| Asa de Morcego — `(O)767` | 5 |
| Cogumelo Vermelho — `(O)420` | 2 |

Os três identificadores foram mantidos no formato qualificado de item do Stardew Valley. As demais sementes continuam sem receita inventada; poderão receber uma receita posteriormente por meio de `SeedData.Trade`.

### Separação de responsabilidades

- `ShopTradeData` e `ShopTradeRequirement`: representam a receita.
- `SeedData`: associa a receita à semente.
- `ShopTradeManager`: valida a receita inteira e coordena a cobrança.
- `ShopMenuPatches`: contém os patches Harmony relacionados à apresentação e ao cálculo de quantidade do menu.
- `EventManager`: abre a loja e conecta o menu ao serviço de escambo.
- `AssetManager`: registra a loja e os proprietários nos dados do jogo.

### Apresentação no menu

O menu nativo continua sendo aberto por `Utility.TryOpenShopMenu`.
- O primeiro ingrediente continua usando o mecanismo nativo `TradeItemId`, que exibe e cobra esse item.
- Os ingredientes adicionais são desenhados como ícones com suas quantidades na linha do produto.
- O patch de desenho é aplicado somente às lojas registradas pelo mod.
- A receita não é apresentada no diálogo de Silas.

### Compra e cobrança

- A validação verifica a quantidade efetiva solicitada pelo menu: uma unidade no clique normal ou até cinco com Shift, respeitando o limite de pilha e o estoque informado pelo menu.
- Todos os requisitos são validados antes da compra.
- O primeiro requisito é consumido pelo mecanismo nativo do Stardew Valley.
- Os requisitos restantes são consumidos no callback de compra.
- Requisitos com o mesmo ID são agrupados durante a validação para evitar dupla contagem.
- O preço em ouro permanece zero; o patch de moeda só altera o cálculo de quantidade enquanto uma loja do mod está aberta.
- A loja declara uma lista vazia de tags de venda, para não aceitar itens do jogador.

Para três unidades da Mandrágora Carmesim, a validação exige 3 Essências Nulas, 15 Asas de Morcego e 6 Cogumelos Vermelhos.

## Testes e validação

### Verificações executadas neste ambiente

- Comparação de arquivos-fonte entre os ZIPs.
- Verificação de sintaxe JSON nos arquivos JSON não vazios: todos os arquivos não vazios passaram.
- Verificação XML dos dois mapas TMX: ambos passaram.
- Conferência estática da receita e dos cálculos por unidade.
- Conferência estática dos pontos de integração do `ShopMenu`, dos callbacks de compra e do registro Harmony.

Há oito arquivos JSON vazios no projeto recebido (diálogos de casamento/festivais e agendas dos irmãos). Eles foram preservados; não foram preenchidos porque isso extrapolaria o escopo comercial solicitado.

### Verificações que não puderam ser executadas

**Não foi possível compilar o projeto neste ambiente:** não há `dotnet`, `csc` ou `msbuild` disponível. Também não há uma instalação executável do Stardew Valley/SMAPI para abrir a loja e validar a interface em jogo.

Portanto, não declaro como testados:
- compilação;
- assinatura e execução dos patches Harmony no runtime 1.6.15;
- posição visual final dos ícones em diferentes resoluções;
- compra real, cobrança e bloqueio em jogo;
- regressão das lojas vanilla.

Esses pontos precisam ser confirmados no ambiente local com Stardew Valley 1.6.15 e SMAPI compatível. A solução foi implementada com as APIs e assinaturas já usadas pelo projeto refatorado, mas a ausência de compilador/runtime impede certificar o comportamento em execução.

## Limitações conhecidas

1. O menu nativo apresenta o primeiro ingrediente pelo seu próprio mecanismo; os ingredientes adicionais são desenhados pelo patch Harmony na linha do produto. A disposição exata deve ser conferida em jogo.
2. A compra em lote segue o limite do `ShopMenu` vanilla (até cinco unidades por clique com Shift).
3. A receita da Mandrágora Carmesim é a única cadastrada. As outras sementes continuam sem escambo até que suas receitas sejam definidas.
4. Agendas, rotinas e verificações de presença de Silas e Selene não foram implementadas, conforme solicitado.

