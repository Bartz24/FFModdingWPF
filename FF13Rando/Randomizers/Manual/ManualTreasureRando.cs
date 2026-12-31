using Bartz24.RandoWPF;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class ManualTreasureRando : TreasureRando
{
    public ManualTreasureRando(SeedGenerator randomizers) : base(randomizers) { }

    public override void Load()
    {
        base.Load();
        foreach (FF13ItemLocation location in ItemLocations.Values)
        {
            if (location is FF13EventLocation || FF13ItemReq.FindRequirements<FF13ItemReq>(location.Requirements).Any())
            {
                continue;
            }

            List<string> requirements = location.Requirements.GetPossibleRequirements();
            if (requirements.RemoveAll(item => item.StartsWith("key_chr_") || item.StartsWith("key_c_")) > 0)
            {
                location.Requirements = requirements.Count == 0 ? ItemReq.TRUE : ItemReq.And(requirements.ToArray());
            }
        }
    }

    public override void Randomize()
    {
        CrystariumRando crystariumRando = Generator.Get<CrystariumRando>();

        // Get the first roles of each character, these will be skipped
        List<string> ignoreList = new();
        foreach (string charName in crystariumRando.chars)
        {
            string firstRole = crystariumRando.GetFirstRole(charName);
            string itemName = $"z_ran_{charName.Substring(0, 3).ToLower()}_{firstRole.Substring(0, 3).ToLower()}";
            ignoreList.Add(itemName);

            string weapName = $"z_ini_{charName.Substring(0, 3)}_wea";
            ignoreList.Add(weapName);
        }

        foreach (FF13ItemLocation loc in ItemLocations.Values)
        {
            if (loc is FF13EventLocation || ignoreList.Contains(loc.ID))
            {
                continue;
            }

            loc.SetItem("ap_item", 1);
        }
    }
}
