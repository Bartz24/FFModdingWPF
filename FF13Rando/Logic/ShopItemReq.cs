using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class ShopItemReq : FF13ItemReq
{
    public ShopItemReq(string itemId) : base(itemId) { }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        ShopRando shops = generator.Get<ShopRando>();
        foreach (var shop in shops.shops.Values)
        {
            if (ShopRando.ShopKeys.TryGetValue(shop.ID[..^1], out string shopKey) && shop.GetItems().Contains(Value))
            {
                yield return Item(shopKey, int.Parse(shop.ID[^1..]) + 1);
            }
        }
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"{itemNameFunc(Value)} in a shop";
}
