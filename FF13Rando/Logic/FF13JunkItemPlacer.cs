using Bartz24.RandoWPF;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class FF13JunkItemPlacer : JunkItemPlacer<FF13ItemLocation>
{
    private const int AnyCategoryAttempts = 20;

    private HashSet<string> usedWeapons = new();

    public HashSet<string> ReservedWeapons { get; set; } = new();

    public FF13JunkItemPlacer(SeedGenerator generator) : base(generator)
    {
    }

    public override void PlaceItems()
    {
        usedWeapons = new(ReservedWeapons);
        base.PlaceItems();
    }

    public override (string Item, int Amount) GetNewItem((string Item, int Amount) orig, FF13ItemLocation location)
    {
        EquipRando equipRando = Generator.Get<EquipRando>();
        if (!equipRando.itemData.TryGetValue(orig.Item, out ItemData origData))
        {
            return ModifyAmount(orig);
        }

        List<string> categories = equipRando.itemData.Values.Where(i => i.Classification == ItemClassification.Junk).Select(i => i.Category).Distinct().ToList();
        string repItem = null;
        for (int attempt = 0; repItem == null; attempt++)
        {
            bool anyCategory = FF13Flags.Items.ReplaceAny.Enabled && attempt < AnyCategoryAttempts;
            string category = anyCategory ? categories.Shuffle().First() : origData.Category;
            repItem = SelectItem(equipRando, origData, category, true);
            if (repItem == null && !anyCategory)
            {
                // Out of unused weapons in rank range, so allow a repeat
                repItem = SelectItem(equipRando, origData, category, false);
            }
        }

        if (equipRando.itemData[repItem].Category == "Weapon")
        {
            usedWeapons.Add(repItem);
            return (repItem, 1);
        }

        return ModifyAmount((repItem, orig.Amount));
    }

    private string SelectItem(EquipRando equipRando, ItemData origData, string category, bool uniqueWeapons)
    {
        int rankRange = FF13Flags.Items.ReplaceRank.Value;
        IEnumerable<ItemData> possible = equipRando.itemData.Values.Where(i =>
            i.Category == category &&
            i.Classification == ItemClassification.Junk &&
            i.Rank >= origData.Rank - rankRange &&
            i.Rank <= origData.Rank + rankRange &&
            (!uniqueWeapons || i.Category != "Weapon" || !usedWeapons.Contains(i.ID)));
        return RandomNum.SelectRandomOrDefault(possible)?.ID;
    }
}
