using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;

namespace FF13Rando;

public class AbilityItemReq : FF13ItemReq
{
    private string abilityName;

    public AbilityItemReq(string abilityId, int maxStage) : base(abilityId, maxStage) { }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        abilityName = crystarium.abilityData.GetValueOrDefault(Value)?.Name ?? Value;
        return GetAbilityAlternatives(crystarium, abilityId => abilityId == Value);
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"{abilityName ?? Value} by Stage {MaxStage}";
}
