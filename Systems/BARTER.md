# Escambo sequencial

## Cadastrar uma receita
Na classe da planta, passe `trade:` ao `SeedData` — quantos ingredientes quiser, na ordem de entrega:

```csharp
trade: new ShopTradeData(
    NightSeedShop.DefaultShopId,
    new TradeStepData("(O)388", 3),   // 3 Madeiras de Lei
    new TradeStepData("(O)769", 1),
    new TradeStepData("(O)771", 10),
    new TradeStepData("(O)338", 2))
```
Não é preciso mexer em nenhuma máquina de estados, no AssetManager ou na loja. Use IDs qualificados.
Opcional: `new ShopTradeData(shopId, "CONDIÇÃO GSQ", steps...)`.

## Peças
- `Data/TradeStepData`, `Data/ShopTradeData`: dados da receita.
- `Systems/BarterManager`: máquina de estados + regras da transação (sem UI).
- `Systems/BarterProgressStore`: progresso em `Farmer.modData` (por jogador, por loja+semente).
- `Systems/ShopMenuBarterIntegration`: atualiza o item de escambo do ShopMenu, bloqueia venda.
- `Systems/ShopMenuBarterPatches`: único patch Harmony (só em lojas do mod).
- Console: `botanical_barter [reset]`.
