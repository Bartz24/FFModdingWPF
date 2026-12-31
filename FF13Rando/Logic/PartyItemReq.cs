using Bartz24.Data;
using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class PartyItemReq : FF13ItemReq
{
    private static readonly Role[] Roles = Enum.GetValues<Role>().Where(role => role != Role.None).ToArray();
    private readonly int partySize;
    private readonly int rolesPerMember;
    private readonly int? minStage;
    private readonly Role[] requiredRoles;
    private readonly string[] requiredAbilities;
    private string[] abilityNames;

    public PartyItemReq(int partySize, int rolesPerMember, int? minStage = null, string roles = "", string abilities = "")
        : base($"{partySize}|{rolesPerMember}|{minStage}|{roles}|{abilities}", 10)
    {
        if (partySize is < 1 or > 3 || rolesPerMember < 0 || rolesPerMember > Roles.Length || minStage is < 1 or > 10)
        {
            throw new RandoException("PARTY expects 1–3 members, 0–6 roles per member and a stage from 1 to 10.", "Invalid party requirement");
        }

        this.partySize = partySize;
        this.rolesPerMember = rolesPerMember;
        this.minStage = minStage;
        requiredRoles = SplitList(roles).Select(ParseRole).Distinct().ToArray();
        requiredAbilities = SplitList(abilities);
    }

    public static PartyItemReq FromArguments(List<string> arguments)
    {
        if (arguments.Count is < 2 or > 5)
        {
            throw new RandoException("Expected PARTY(size|rolesPerMember|minStage|roles|abilities).", "Invalid party requirement");
        }

        string stage = arguments.ElementAtOrDefault(2);
        return new PartyItemReq(int.Parse(arguments[0]), int.Parse(arguments[1]), string.IsNullOrWhiteSpace(stage) ? null : int.Parse(stage),
            arguments.ElementAtOrDefault(3) ?? "", arguments.ElementAtOrDefault(4) ?? "");
    }

    private static string[] SplitList(string values)
    {
        return values.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
    }

    private static Role ParseRole(string name)
    {
        foreach (Role role in Roles)
        {
            if (role.ToString()[..3].Equals(name, StringComparison.OrdinalIgnoreCase) || role.ToString().Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return role;
            }
        }

        throw new RandoException($"Unknown PARTY role '{name}'.", "Invalid party requirement");
    }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        abilityNames = requiredAbilities.Select(ability => crystarium.abilityData.GetValueOrDefault(ability)?.Name ?? ability).ToArray();
        List<string> members = crystarium.chars.Select(character => character[..3]).ToList();
        Dictionary<string, ItemReq> eligible = members.ToDictionary(member => member, GetMemberRequirement);
        ItemReq stage = StageUnlock(minStage ?? 1);
        if (requiredRoles.Length == 0 && requiredAbilities.Length == 0)
        {
            yield return And(stage, Select(partySize, eligible.Values.ToArray()));
            yield break;
        }

        var abilitySources = requiredAbilities.Select(ability => crystarium.crystariums.ToDictionary(
            character => character.Key[..3],
            character => GetMemberAbilityAlternatives(character.Key[..3], character.Value.Values, abilityId => abilityId == ability).ToArray())).ToList();

        foreach (List<string> party in members.GetAllSubsets(partySize))
        {
            var partyAbilities = abilitySources.Select(sources => party.Where(sources.ContainsKey)
                .SelectMany(member => sources[member]).ToArray()).ToList();
            if (partyAbilities.Any(options => options.Length == 0))
            {
                continue;
            }

            List<ItemReq> requirements = new() { stage };
            requirements.AddRange(party.Select(member => eligible[member]));
            foreach (Role role in requiredRoles)
            {
                requirements.Add(Or(party.Select(member => RoleUnlock(member, role)).ToArray()));
            }

            requirements.AddRange(partyAbilities.Select(options => Or(options)));
            yield return And(requirements.ToArray());
        }
    }

    private ItemReq GetMemberRequirement(string member)
    {
        ItemReq recruited = Item($"key_chr_{member}");
        return rolesPerMember == 0 ? recruited : And(recruited, Select(rolesPerMember, Roles.Select(role => RoleUnlock(member, role)).ToArray()));
    }

    public override string GetDisplay(Func<string, string> itemNameFunc)
    {
        List<string> parts = new() { $"Party of {partySize}" };
        if (rolesPerMember > 0)
        {
            parts.Add($"{rolesPerMember} roles each");
        }

        parts.AddRange(requiredRoles.Select(role => role.ToString()));
        parts.AddRange(abilityNames ?? requiredAbilities);
        if (minStage.HasValue)
        {
            parts.Add($"Stage {minStage}");
        }

        return string.Join(", ", parts);
    }
}
