using Bartz24.RandoWPF;

namespace FF13Rando;

public abstract class FF13ItemLocation : ItemLocation
{
    private (string Item, int Amount)? sourceItem;

    public FF13ItemLocation(SeedGenerator generator, string[] row) : base(generator, row)
    {
    }

    public void SetSourceItem(string item, int amount)
    {
        sourceItem = (item, amount);
        SetItem(item, amount);
    }

    public override (string Item, int Amount)? GetItem(bool orig) => orig && sourceItem.HasValue ? sourceItem : GetStoredItem(orig);

    protected abstract (string Item, int Amount)? GetStoredItem(bool orig);

    public override bool CanReplace(ItemLocation location)
    {
        TreasureRando treasureRando = Generator.Get<TreasureRando>();

        bool acceptsKeys = location.Traits.Contains("Mission") ? FF13Flags.Items.KeyPlaceMissions.Enabled : FF13Flags.Items.KeyPlaceTreasure.Enabled;
        bool sourceKey = treasureRando.IsImportantKeyItem(ID);
        bool targetKey = treasureRando.IsImportantKeyItem(location.ID);
        if (sourceKey && !targetKey && !acceptsKeys)
        {
            return false;
        }

        if (!sourceKey && targetKey && !FF13Flags.Items.KeyPlaceTreasure.Enabled && !FF13Flags.Items.KeyPlaceMissions.Enabled)
        {
            return false;
        }

        if (Traits.Contains("Party") && (location.Areas.Contains("Initial") || location.Traits.Contains("Repeatable")))
        {
            return false;
        }

        // Gil only works in treasure boxes
        if (GetItem(true)?.Item == "" && (location.Traits.Contains("Mission") || location is BattleDropData || location is EnemyDropData))
        {
            return false;
        }

        if (location.Traits.Contains("Repeatable") && treasureRando.IsImportantKeyItem(ID) && !treasureRando.IsRepeatableAllowed(ID))
        {
            // Shops can only stay in their repeatable vanilla spots when key items are limited to key item locations
            return treasureRando.IsShop(ID) && !FF13Flags.Items.KeyPlaceTreasure.Enabled && !FF13Flags.Items.KeyPlaceMissions.Enabled;
        }

        return true;
    }
}
