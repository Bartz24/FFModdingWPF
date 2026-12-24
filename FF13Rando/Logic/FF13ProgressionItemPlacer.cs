using Bartz24.RandoWPF;
using Bartz24.RandoWPF.Data.Areas;
using Bartz24.RandoWPF.Logic;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class FF13ProgressionItemPlacer : ProgressionItemPlacer<FF13ItemLocation>
{
    public FF13ProgressionItemPlacer(SeedGenerator generator, AreaGraph graph, int difficulty, Dictionary<string, double> areaMultipliers)
        : base(generator, graph, difficulty, areaMultipliers)
    {
    }

    protected override bool TryPlaceItems()
    {
        if (!base.TryPlaceItems())
        {
            return false;
        }

        // A second recruit can raise the role requirement. Verify simultaneous pickups before writing the seed.
        ProgressionState state = new();
        HashSet<FF13ItemLocation> remaining = FinalPlacement.Keys.ToHashSet();
        while (remaining.Count > 0)
        {
            state.AreasAccessible = AreaGraph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
            List<FF13ItemLocation> accessible = remaining.Where(location => location.AreItemReqsMet(state)).ToList();
            if (accessible.Count == 0)
            {
                return false;
            }

            foreach (FF13ItemLocation location in accessible)
            {
                var (item, amount) = FinalPlacement[location].GetItem(true).Value;
                state.ItemsAvailable[item] = state.ItemsAvailable.GetValueOrDefault(item) + amount;
                state.LocationsCompleted.Add(location.ID);
                remaining.Remove(location);
            }
        }

        return true;
    }
}
