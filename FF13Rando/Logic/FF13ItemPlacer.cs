using Bartz24.Data;
using Bartz24.RandoWPF;
using Bartz24.RandoWPF.Data.Areas;
using Bartz24.RandoWPF.Logic;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class FF13ItemPlacer : CombinedItemPlacer<FF13ItemLocation, ItemData>
{
    public ProgressionItemPlacer<FF13ItemLocation> ProgressionPlacer { get; set; }

    public FF13UsefulItemPlacer UsefulPlacer { get; set; }

    public FF13JunkItemPlacer JunkPlacer { get; set; }

    public FF13ItemPlacer(SeedGenerator generator, AreaGraph areaGraph) : base(generator, areaGraph)
    {
    }

    protected override int GetDifficultyIndex()
    {
        return FF13Flags.Items.KeyDepth.SelectedIndex;
    }

    public override bool IsFixedLocation(FF13ItemLocation location)
    {
        if (location.Traits.Contains("Same"))
        {
            return true;
        }

        TreasureRando treasureRando = Generator.Get<TreasureRando>();
        string id = location.ID;
        return (!FF13Flags.Items.KeyEidolith.Enabled && treasureRando.IsEidolon(id))
            || (!FF13Flags.Items.KeyInitRoles.Enabled && treasureRando.IsInitRole(id))
            || (!FF13Flags.Items.KeyRoles.Enabled && treasureRando.IsOtherRole(id))
            || (!FF13Flags.Items.KeyReins.Enabled && treasureRando.IsGysahlReins(id))
            || (!FF13Flags.Items.KeyShops.Enabled && treasureRando.IsShop(id))
            || (!FF13Flags.Items.KeyStages.Enabled && treasureRando.IsStage(id));
    }

    protected override OrderedSet<FF13ItemLocation> GetLocationsForPlacer(OrderedSet<FF13ItemLocation> usedLocations, ItemPlacer<FF13ItemLocation> placer)
    {
        var possible = PossibleLocations.Except(usedLocations).ToOrderedSet();

        if (placer == ProgressionPlacer)
        {
            return GetProgressionLocations(possible);
        }
        else if (placer == UsefulPlacer)
        {
            return possible.Where(l => !l.Traits.Contains("Missable")).ToOrderedSet();
        }
        else if (placer == JunkPlacer)
        {
            return possible;
        }
        else
        {
            throw new Exception("Unknown placer");
        }
    }

    private OrderedSet<FF13ItemLocation> GetProgressionLocations(OrderedSet<FF13ItemLocation> possible)
    {
        TreasureRando treasureRando = Generator.Get<TreasureRando>();
        return possible.Where(l =>
        {
            if (l.Traits.Contains("Missable") || l.Traits.Contains("Same"))
            {
                return false;
            }

            if (treasureRando.IsImportantKeyItem(l.ID))
            {
                return true;
            }

            return l.Traits.Contains("Mission") ? FF13Flags.Items.KeyPlaceMissions.Enabled : FF13Flags.Items.KeyPlaceTreasure.Enabled;
        }).ToOrderedSet();
    }

    protected override OrderedSet<FF13ItemLocation> GetReplacementsForPlacer(OrderedSet<FF13ItemLocation> usedReplacements, ItemPlacer<FF13ItemLocation> placer)
    {
        var remaining = Replacements.Except(usedReplacements).ToOrderedSet();
        if (placer == ProgressionPlacer)
        {
            return remaining.Where(l => GetOriginalClassification(l).IsProgression()).ToOrderedSet();
        }
        else if (placer == UsefulPlacer)
        {
            return remaining.Where(l => GetOriginalClassification(l) == ItemClassification.Useful).ToOrderedSet();
        }
        else if (placer == JunkPlacer)
        {
            return remaining;
        }
        else
        {
            throw new Exception("Unknown placer");
        }
    }

    protected override void RebuildPlacers()
    {
        Dictionary<string, double> areaMults = PossibleLocations.SelectMany(t => t.Areas).Distinct().ToDictionary(s => s, _ => RandomNum.NextInt(10, 201) * 0.01d);

        ProgressionPlacer = new(Generator, AreaGraph, GetDifficulty(), areaMults);
        ProgressionPlacer.FixedLocations = GetFixedLocations();
        UsefulPlacer = new(Generator, false);
        JunkPlacer = new(Generator)
        {
            ReservedWeapons = ProgressionPlacer.FixedLocations.Select(l => l.GetItem(true)?.Item).Where(i => i != null && GetItemData().TryGetValue(i, out ItemData data) && data.Category == "Weapon").ToHashSet()
        };

        Placers = new() { ProgressionPlacer, UsefulPlacer, JunkPlacer };
    }

    protected override Dictionary<string, ItemData> GetItemData()
    {
        return Generator.Get<EquipRando>().itemData;
    }

    protected override HashSet<string> GetReorderItemCategories()
    {
        return new() { "Weapon", "Accessory" };
    }

    protected override Dictionary<string, ItemData> GetReorderItems()
    {
        return Generator.Get<EquipRando>().itemData;
    }

    protected override void ReorderItems()
    {
        // Fixed locations hold the starting weapons, which must stay with their character
        ItemReorderer<FF13ItemLocation, ItemData> itemReorderer = new(Generator, GetReorderItemCategories(), GetReorderItems());
        itemReorderer.ReorderItems(PossibleLocations.Where(l => !IsFixedLocation(l)).ToOrderedSet(), SphereCalculator);
    }
}
