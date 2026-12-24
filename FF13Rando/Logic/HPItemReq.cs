using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class HPItemReq : FF13ItemReq
{
    private readonly int minimumHP;

    public HPItemReq(int minimumHP, int maxStage) : base(minimumHP.ToString(), maxStage)
    {
        this.minimumHP = minimumHP;
    }

    protected override IEnumerable<ItemReq> GetAlternatives(SeedGenerator generator)
    {
        TreasureRando treasures = generator.Get<TreasureRando>();
        EquipRando equipment = generator.Get<EquipRando>();
        foreach (var (character, nodes) in generator.Get<CrystariumRando>().crystariums)
        {
            string member = character[..3];
            int initialHP = (int)treasures.treasures[$"z_ini_{member}_hp"].iItemCount;
            List<DataStoreEquip> weapons = equipment.equip.Values.Where(weapon => weapon.ID.StartsWith($"wea_{member}_", StringComparison.Ordinal)).ToList();
            List<DataStoreCrystarium> hpNodes = nodes.Values.Where(node => node.iType == CrystariumType.HP && node.iStage <= MaxStage).ToList();
            foreach (int stage in hpNodes.Select(node => (int)node.iStage).Append(0).Distinct().Order())
            {
                var roleBonuses = hpNodes.Where(node => node.iStage <= stage).GroupBy(node => node.iRole)
                    .Select(group => (Role: group.Key, HP: group.Sum(node => node.iValue))).ToList();

                // At most six roles. Keep each weapon's minimal combinations of role unlocks.
                for (int roleMask = 0; roleMask < 1 << roleBonuses.Count; roleMask++)
                {
                    var roles = roleBonuses.Where((bonus, index) => (roleMask & (1 << index)) != 0).ToList();
                    int hp = initialHP + roles.Sum(bonus => bonus.HP);
                    int smallestBonus = roles.Count == 0 ? 0 : roles.Min(bonus => bonus.HP);
                    ItemReq[] choices = weapons.Where(weapon => GetEquippedHP(hp, weapon) >= minimumHP &&
                        (roles.Count == 0 || GetEquippedHP(hp - smallestBonus, weapon) < minimumHP))
                        .Select(weapon => Item(weapon.ID)).ToArray();
                    if (choices.Length == 0)
                    {
                        continue;
                    }

                    List<ItemReq> requirements = new() { Item($"key_chr_{member}"), Or(choices), StageUnlock(stage) };
                    requirements.AddRange(roles.Select(bonus => RoleUnlock(member, bonus.Role)));
                    yield return And(requirements.ToArray());
                }
            }
        }
    }

    private static int GetEquippedHP(int hp, DataStoreEquip weapon)
    {
        return (weapon.u1StatType1, weapon.u8StatType2) switch
        {
            (2, 1) => hp + weapon.i8StatInitial, // HP +/- X
            (3, 1) => hp * (100 + weapon.i8StatInitial) / 100, // HP +/- X% (Silk/Paper Tiger)
            _ => hp
        };
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"{minimumHP}+ HP by Crystarium stage {MaxStage}";
}
