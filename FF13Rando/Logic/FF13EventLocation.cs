using Bartz24.RandoWPF;
using System.Collections.Generic;

namespace FF13Rando;

public sealed class FF13EventLocation : FF13ItemLocation
{
    [RowIndex(0)]
    public override string ID { get; set; }
    public override string Name { get; set; }
    public override string LocationImagePath { get; set; }
    [RowIndex(1)]
    public override List<string> Areas { get; set; }
    [RowIndex(2)]
    public override ItemReq Requirements { get; set; }
    public override List<string> Traits { get; set; } = ["Fake", "Same"];

    public FF13EventLocation(SeedGenerator generator, string[] row) : base(generator, row)
    {
        Name = ID;
    }

    protected override (string Item, int Amount)? GetStoredItem(bool orig) => (ID, 1);

    public override void SetItem(string newItem, int newCount)
    {
    }

    public override bool CanReplace(ItemLocation location) => this == location;
}
