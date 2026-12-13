using Bartz24.RandoWPF;

namespace FF13Rando;

public class FF13UsefulItemPlacer : UsefulItemPlacer<FF13ItemLocation>
{
    public FF13UsefulItemPlacer(SeedGenerator generator, bool logWarnings) : base(generator, logWarnings)
    {
    }

    public override (string Item, int Amount) GetNewItem((string Item, int Amount) orig)
    {
        return orig;
    }
}
