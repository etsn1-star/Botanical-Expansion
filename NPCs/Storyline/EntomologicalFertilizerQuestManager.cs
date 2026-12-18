namespace BotanicalExpansion.NPCs.Storyline;

using System.Collections;
using BotanicalExpansion.NPCs.Characters;
using BotanicalExpansion.Objects.Definitions;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

/// <summary>
/// Coordena a carta, a missão de entrega ao Silas e o aprendizado da receita.
/// O registro dos eventos continua centralizado no EventManager.
/// </summary>
public sealed class EntomologicalFertilizerQuestManager
{
    public const string LetterMailId =
        "Expedito.BotanicalExpansion_SilasEntomologicalLetter";

    public const string QuestId =
        "Expedito.BotanicalExpansion_SilasEntomologicalResearch";

    public const string QuestStartedFlag =
        "Expedito.BotanicalExpansion_SilasEntomologicalResearchStarted";

    public const int RequiredHearts = 6;

    /// <summary>
    /// Formato nativo de Data/Quests: ItemDelivery / NPC / item / quantidade.
    /// A missão não pode ser cancelada, pois o desaparecimento de uma missão aceita
    /// é usado como fallback de conclusão em versões do jogo sem questsCompleted.
    /// </summary>
    public const string QuestData =
        "ItemDelivery/Uma amostra para Silas/" +
        "Silas quer estudar as propriedades da Essência Entomológica. Leve uma unidade até ele./" +
        "Entregue 1 Essência Entomológica a Silas./" +
        "BotanicalBrother (O)EntomologicalEssence 1//0//false/" +
        "Você conseguiu, @! A essência conserva nutrientes liberados durante a digestão da Insectivora. " +
        "Com os testes concluídos, posso compartilhar a fórmula que desenvolvi. Agora você pode fabricar " +
        "o Adubo Entomológico!$h";

    private readonly SiblingsStorylineManager siblingsStorylineManager;
    private readonly IMonitor monitor;

    public EntomologicalFertilizerQuestManager(
        SiblingsStorylineManager siblingsStorylineManager,
        IMonitor monitor)
    {
        this.siblingsStorylineManager = siblingsStorylineManager
            ?? throw new ArgumentNullException(nameof(siblingsStorylineManager));
        this.monitor = monitor
            ?? throw new ArgumentNullException(nameof(monitor));
    }

    /// <summary>Envia a carta uma única vez, depois que Silas e o nível de amizade exigido existirem.</summary>
    public void OnDayStarted()
    {
        if (!Context.IsWorldReady || !this.siblingsStorylineManager.HasEmerged)
            return;

        Farmer player = Game1.player;

        if (player.craftingRecipes.ContainsKey(EntomologicalFertilizer.ObjectId)
            || player.mailReceived.Contains(EntomologicalFertilizer.UnlockConditionKey)
            || player.mailReceived.Contains(QuestStartedFlag)
            || player.mailReceived.Contains(LetterMailId)
            || player.mailbox.Contains(LetterMailId))
        {
            return;
        }

        if (player.getFriendshipHeartLevelForNPC(Brother.NpcId) < RequiredHearts)
            return;

        player.mailbox.Add(LetterMailId);
        this.monitor.Log(
            $"Carta de Silas enviada: amizade com {Brother.NpcId} atingiu {RequiredHearts} corações.",
            LogLevel.Debug);
    }

    /// <summary>
    /// Inicia a missão depois que o jogador lê a carta e libera a receita após a conclusão.
    /// É chamado pelo EventManager em intervalos regulares de atualização.
    /// </summary>
    public void OnUpdateTicked()
    {
        if (!Context.IsWorldReady)
            return;

        Farmer player = Game1.player;

        if (player.mailReceived.Contains(LetterMailId)
            && !player.mailReceived.Contains(QuestStartedFlag)
            && !player.mailReceived.Contains(EntomologicalFertilizer.UnlockConditionKey))
        {
            player.addQuest(QuestId);

            if (GetQuestActiveStatus(player) == true || HasCompletedQuest(player))
            {
                player.mailReceived.Add(QuestStartedFlag);
                this.monitor.Log("Missão de pesquisa entomológica adicionada ao diário.", LogLevel.Debug);
            }
            else
            {
                this.monitor.Log(
                    $"Não foi possível iniciar a missão '{QuestId}'. Verifique o registro de Data/Quests.",
                    LogLevel.Error);
            }
        }

        if (player.mailReceived.Contains(QuestStartedFlag)
            && HasCompletedQuest(player))
        {
            this.TeachRecipe(player);
        }
    }

    private void TeachRecipe(Farmer player)
    {
        if (!player.craftingRecipes.ContainsKey(EntomologicalFertilizer.ObjectId))
        {
            // O campo de desbloqueio da receita é "null"; portanto ela só aparece
            // no menu quando inserida explicitamente no dicionário pessoal do jogador.
            player.craftingRecipes[EntomologicalFertilizer.ObjectId] = 0;
            this.monitor.Log("Receita do Adubo Entomológico ensinada pelo Silas.", LogLevel.Info);
            Game1.addHUDMessage(new HUDMessage(
                "Silas ensinou você a fabricar o Adubo Entomológico!",
                HUDMessage.newQuest_type));
        }

        if (!player.mailReceived.Contains(EntomologicalFertilizer.UnlockConditionKey))
            player.mailReceived.Add(EntomologicalFertilizer.UnlockConditionKey);
    }

    private static bool HasCompletedQuest(Farmer player)
    {
        // Stardew Valley 1.6.16+ mantém IDs concluídos diretamente no Farmer.
        // A leitura por reflexão mantém compatibilidade com versões 1.6 anteriores.
        object? completedQuests = GetMemberValue(player, "questsCompleted");
        if (completedQuests is IEnumerable completedEntries)
        {
            foreach (object? completedId in completedEntries)
            {
                if (string.Equals(
                    Convert.ToString(completedId),
                    QuestId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        // Em versões sem a coleção acima, a missão não cancelável é removida do diário
        // quando concluída. Algumas versões mantêm ainda o objeto com completed=true.
        if (!player.mailReceived.Contains(QuestStartedFlag))
            return false;

        // Em versões anteriores à 1.6.16, uma missão concluída é removida do diário.
        // O status é nullable para não confundir uma falha de reflexão com uma missão ausente.
        bool? isActive = GetQuestActiveStatus(player);
        return IsQuestMarkedComplete(player) || isActive == false;
    }

    private static bool? GetQuestActiveStatus(Farmer player)
    {
        object? questLog = GetMemberValue(player, "questLog");
        if (questLog is not IEnumerable quests)
            return null;

        foreach (object? quest in quests)
        {
            if (quest == null)
                continue;

            string? id = Convert.ToString(
                GetMemberValue(quest, "id") ?? GetMemberValue(quest, "questId"));

            if (string.Equals(id, QuestId, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsQuestMarkedComplete(Farmer player)
    {
        object? questLog = GetMemberValue(player, "questLog");
        if (questLog is not IEnumerable quests)
            return false;

        foreach (object? quest in quests)
        {
            if (quest == null)
                continue;

            string? id = Convert.ToString(
                GetMemberValue(quest, "id") ?? GetMemberValue(quest, "questId"));
            if (!string.Equals(id, QuestId, StringComparison.OrdinalIgnoreCase))
                continue;

            object? completed = GetMemberValue(quest, "completed");
            if (completed is bool completedValue)
                return completedValue;

            object? netValue = completed == null ? null : GetMemberValue(completed, "Value");
            return netValue is bool value && value;
        }

        return false;
    }

    private static object? GetMemberValue(object instance, string name)
    {
        var field = AccessTools.Field(instance.GetType(), name);
        if (field != null)
            return field.GetValue(instance);

        var property = AccessTools.Property(instance.GetType(), name);
        return property?.GetValue(instance);
    }
}
