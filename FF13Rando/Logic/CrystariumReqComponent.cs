using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class CrystariumReqComponent : ItemLocationReqComponent
{
    private FF13ItemLocation Location { get; set; }

    public CrystariumReqComponent(FF13ItemLocation location)
    {
        Location = location;
    }

    public override bool AreItemReqsMet(ProgressionState state)
    {
        int stage = state.ItemsAvailable.GetValueOrDefault("cry_stage", 0) + 1;
        List<int> availableRoles = state.ItemsAvailable
            .Where(item => item.Value > 0 && item.Key.StartsWith("key_chr_", StringComparison.Ordinal))
            .Select(item => item.Key["key_chr_".Length..])
            .Select(member => state.ItemsAvailable.Count(role => role.Value > 0 && role.Key.StartsWith($"rol_{member}_", StringComparison.Ordinal)))
            .OrderDescending()
            .Take(3)
            .ToList();
        int roleCount = availableRoles.Sum();
        int partySize = Math.Max(1, availableRoles.Count);
        return Math.Max(0, Location.BaseDifficulty - FF13Flags.Items.DifficultyScaling.Value) switch
        {
            0 or 1 => stage >= 1 && roleCount >= 0 * partySize,
            2 => stage >= 1 && roleCount >= 1 * partySize,
            3 => stage >= 1 && roleCount >= 1 * partySize,
            4 => stage >= 2 && roleCount >= 1 * partySize,
            5 => stage >= 3 && roleCount >= 2 * partySize,
            6 => stage >= 4 && roleCount >= 2 * partySize,
            7 => stage >= 4 && roleCount >= 3 * partySize,
            8 => stage >= 5 && roleCount >= 3 * partySize,
            9 => stage >= 5 && roleCount >= 3 * partySize,
            10 => stage >= 6 && roleCount >= 3 * partySize,
            11 => stage >= 7 && roleCount >= 4 * partySize,
            12 => stage >= 8 && roleCount >= 5 * partySize,
            13 => stage >= 9 && roleCount >= 6 * partySize,
            _ => stage >= 9 && roleCount >= 6 * partySize,
        };
    }
}
