using Bartz24.RandoWPF;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class FF13JunkItemPlacer : JunkItemPlacer<FF13ItemLocation>
{
    private const int AnyCategoryAttempts = 20;

    public FF13JunkItemPlacer(SeedGenerator generator) : base(generator)
    {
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
            int rankRange = FF13Flags.Items.ReplaceRank.Value;
            IEnumerable<ItemData> possible = equipRando.itemData.Values.Where(item =>
                item.Category == category && item.Classification == ItemClassification.Junk &&
                item.Rank >= origData.Rank - rankRange && item.Rank <= origData.Rank + rankRange);
            repItem = RandomNum.SelectRandomOrDefault(possible)?.ID;
        }

        return ModifyAmount((repItem, orig.Amount));
    }
}
