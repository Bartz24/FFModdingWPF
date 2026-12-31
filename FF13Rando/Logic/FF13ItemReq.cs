using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public abstract class FF13ItemReq : ItemReq
{
    private ItemReq resolved;
    protected string Value { get; }
    protected int MaxStage { get; }

    protected FF13ItemReq(string value, int maxStage = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxStage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxStage, 10);
        Value = value;
        MaxStage = maxStage;
    }

    public static IEnumerable<T> FindRequirements<T>(ItemReq requirement) where T : FF13ItemReq
    {
        return requirement is T root ? new[] { root } : requirement.GetOf<T>();
    }

    public void Resolve(SeedGenerator generator)
    {
        ItemReq[] alternatives = GetAlternatives(generator).ToArray();
        resolved = alternatives.Length == 0 ? FALSE : Or(alternatives);
    }

    protected abstract IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator);

    protected IEnumerable<ItemReq> GetAbilityAlternatives(CrystariumRando crystarium, Func<string, bool> matchesAbility)
    {
        foreach (var (character, nodes) in crystarium.crystariums)
        {
            foreach (ItemReq alternative in GetMemberAbilityAlternatives(character[..3], nodes.Values, matchesAbility))
            {
                yield return alternative;
            }
        }
    }

    protected IEnumerable<ItemReq> GetMemberAbilityAlternatives(string member, IEnumerable<DataStoreCrystarium> nodes, Func<string, bool> matchesAbility)
    {
        var matchingRoles = nodes
            .Where(node => node.iType == CrystariumType.Ability && node.iStage <= MaxStage && matchesAbility(node.sAbility))
            .GroupBy(node => node.iRole);
        foreach (var role in matchingRoles)
        {
            int firstStage = role.Min(node => node.iStage);
            yield return And(Item($"key_chr_{member}"), RoleUnlock(member, role.Key), StageUnlock(firstStage));
        }
    }

    protected static ItemReq RoleUnlock(string member, Role role)
    {
        return Item($"rol_{member}_{role.ToString()[..3].ToLowerInvariant()}");
    }

    protected internal static ItemReq StageUnlock(int stage) => stage <= 1 ? TRUE : Item("cry_stage", stage - 1);

    protected override bool IsMet(ProgressionState state) => resolved.IsValid(state);
    protected override List<string> GetPossibleRequirementsImpl() => resolved.GetPossibleRequirements();
    public override int GetPossibleRequirementsCount() => resolved.GetPossibleRequirementsCount();
    public override string GetArchipelagoRule(Func<string, string> itemNameFunc) => resolved.GetArchipelagoRule(itemNameFunc);
    public override IEnumerable<string> GetArchipelagoPreamble(string gameName) => resolved.GetArchipelagoPreamble(gameName);
    public override List<T> GetOf<T>() => new();
    public override bool Equals(object obj) => obj is FF13ItemReq other && GetType() == other.GetType() && Value == other.Value && MaxStage == other.MaxStage;
    public override int GetHashCode() => HashCode.Combine(GetType(), Value, MaxStage);
}
