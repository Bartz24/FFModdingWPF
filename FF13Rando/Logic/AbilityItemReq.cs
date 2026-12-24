using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class AbilityItemReq : FF13ItemReq
{
    private string abilityName;

    public AbilityItemReq(string abilityId, int maxStage) : base(abilityId, maxStage) { }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        abilityName = crystarium.abilityData.GetValueOrDefault(Value)?.Name ?? Value;
        foreach (var (character, nodes) in crystarium.crystariums)
        {
            string member = character[..3];
            foreach (DataStoreCrystarium node in nodes.Values.Where(node => node.iType == CrystariumType.Ability && node.sAbility == Value && node.iStage <= MaxStage))
            {
                yield return And(Item($"key_chr_{member}"), RoleUnlock(member, node.iRole), StageUnlock(node.iStage));
            }
        }
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"{abilityName ?? Value} by Crystarium stage {MaxStage}";
}
