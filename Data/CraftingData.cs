namespace BotanicalExpansion.Data;

public class CraftingData
{
    public string Ingredients { get; }
    public int OutputCount { get; }
    public bool IsBigCraftable { get; }
    public string UnlockCondition { get; }

    public CraftingData(
        string ingredients,
        int outputCount = 1,
        bool isBigCraftable = false,
        string unlockCondition = "default")
    {
        Ingredients = ingredients;
        OutputCount = outputCount;
        IsBigCraftable = isBigCraftable;
        UnlockCondition = unlockCondition;
    }
}
