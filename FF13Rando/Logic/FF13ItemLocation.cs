using Bartz24.RandoWPF;
using System.Collections.Generic;

namespace FF13Rando;

public abstract class FF13ItemLocation : ItemLocation
{
    public FF13ItemLocation(SeedGenerator generator, string[] row) : base(generator, row)
    {
    }

    public abstract List<string> Characters { get; set; }

    public override List<ItemLocationReqComponent> GetComponents()
    {
        List<ItemLocationReqComponent> components = base.GetComponents();
        components.Add(new CrystariumReqComponent(this));
        return components;
    }

    public override bool CanReplace(ItemLocation location)
    {
        TreasureRando treasureRando = Generator.Get<TreasureRando>();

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
