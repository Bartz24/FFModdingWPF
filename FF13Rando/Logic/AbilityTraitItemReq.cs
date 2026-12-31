using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class AbilityTraitItemReq : FF13ItemReq
{
    public AbilityTraitItemReq(string trait, int maxStage) : base(trait, maxStage) { }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        HashSet<string> abilityIds = crystarium.abilityData.Values
            .Where(ability => ability.Traits.Contains(Value))
            .Select(ability => ability.ID)
            .ToHashSet();
        return GetAbilityAlternatives(crystarium, abilityIds.Contains);
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"{Value} Abilty by Stage {MaxStage}";
}
