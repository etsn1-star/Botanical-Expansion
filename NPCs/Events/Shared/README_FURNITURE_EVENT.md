# Furniture ritualístico na primeira cutscene do Mago

O evento `Expedito.BotanicalExpansion_WizardSeedScene` usa o comando customizado `botanicalAddFurniture`.

Sintaxe:

```text
botanicalAddFurniture <x> <y> (F)<FurnitureId>
```

O vaso com semente aparece em `(5, 14)`:

```text
botanicalAddFurniture 5 14 (F)Expedito.BotanicalExpansion_WizardSeedPotDecor
```

A animação do Mago termina antes do efeito luminoso. O comando `glow 255 255 255 true` faz a entrada gradual; a pausa de 1000 ms mantém o brilho por pelo menos um segundo depois da entrada; `stopGlowing` inicia a saída gradual. Só depois da saída o móvel é instanciado e o jogador pula.

A textura é referenciada em `Data/Furniture` usando `Helper.ModContent.GetInternalAssetName(...).Name` para o arquivo `assets/WizardSeedPotDecor_furniture.png`. Não há um carregador manual separado para uma chave de textura construída.

`addObject` cria um sprite temporário a partir de `Data/Objects`; não instancia um móvel de `Data/Furniture`. O comando customizado cria o móvel com `ItemRegistry`, posiciona-o e adiciona-o à coleção de móveis da localização, depois chama `FurnitureInteractionManager.MarkAsFixed`.

A primeira cutscene não é marcada como `skippable`, pois o comando coloca um móvel persistente na localização. A segunda cutscene (`SiblingsEmergence`) permanece sem roteiro até ser implementada.
