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

    protected override (int min, int max)? GetCustomItemTypeRange(string itemTypeName)
    {
        // PARTY lists every eligible role. Counting those references puts nearly all roles first.
        if (itemTypeName == "key_wrath" && !FF13Flags.Items.KeyPlaceTreasure.Enabled)
        {
            return (25, 100);
        }

        return itemTypeName.StartsWith("key_ch_") || itemTypeName.StartsWith("key_chr_") ? (0, 60) : (0, 100);
    }

    protected override bool UpdatedUnlockedLocations()
    {
        bool changed = base.UpdatedUnlockedLocations();
        if (RemainingToPlace.Count < 2)
        {
            return changed;
        }

        IEnumerable<FF13ItemLocation> open = UnlockedLocations.Values.SelectMany(group => group);
        TreasureRando treasures = Generator.Get<TreasureRando>();
        bool separateKeys = !FF13Flags.Items.KeyPlaceTreasure.Enabled && !FF13Flags.Items.KeyPlaceMissions.Enabled;
        if (separateKeys)
        {
            open = open.Where(location => treasures.IsImportantKeyItem(location.ID));
        }

        List<FF13ItemLocation> slots = open.Take(2).ToList();
        if (slots.Count != 1)
        {
            return changed;
        }

        FF13ItemLocation lastLocation = slots[0];
        FF13ItemLocation unlock = RemainingToPlace
            .Where(source => source.CanReplace(lastLocation))
            .DistinctBy(source => source.GetItem(true))
            .FirstOrDefault(source => OpensAnotherLocation(source, lastLocation, separateKeys));
        if (unlock != null && unlock != RemainingToPlace.Peek())
        {
            RemainingToPlace = new(RemainingToPlace.Where(source => source != unlock).Prepend(unlock));
        }

        return changed;
    }

    private bool OpensAnotherLocation(FF13ItemLocation source, FF13ItemLocation lastLocation, bool separateKeys)
    {
        ProgressionState state = new(ProgState);
        AddFoundItem(source, state);
        HashSet<FF13ItemLocation> pending = new(RemainingFixed);
        while (true)
        {
            state.AreasAccessible = AreaGraph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
            if (PossibleLocations.Any(location => location != lastLocation && !FinalPlacement.ContainsKey(location)
                && location.AreItemReqsMet(state) && (!separateKeys || source.CanReplace(location))))
            {
                return true;
            }

            List<FF13ItemLocation> accessible = pending.Where(location => location.AreItemReqsMet(state)).ToList();
            if (accessible.Count == 0)
            {
                return false;
            }

            foreach (FF13ItemLocation location in accessible)
            {
                AddFoundItem(location, state);
                pending.Remove(location);
            }
        }
    }

    protected override bool TryPlaceItems()
    {
        if (!base.TryPlaceItems())
        {
            return false;
        }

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
