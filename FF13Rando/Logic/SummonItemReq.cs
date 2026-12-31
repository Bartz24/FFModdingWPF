using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;

namespace FF13Rando;

public class SummonItemReq : AndItemReq
{
    private readonly int minStage;

    public SummonItemReq(int minStage) : base([
        FF13ItemReq.StageUnlock(minStage),
        Or(And("key_chr_lig", "key_c_odin"),
            And("key_chr_sno", "key_c_shiva"),
            And("key_chr_saz", "key_c_bryn"),
            And("key_chr_fan", "key_c_baha"),
            And("key_chr_hop", "key_c_alexa"),
            And("key_chr_van", "key_c_hecat"))
    ])
    {
        if (minStage is < 1 or > 10)
        {
            throw new RandoException("SUMMON expects a Crystarium stage from 1 to 10.", "Invalid summon requirement");
        }

        this.minStage = minStage;
    }

    public static SummonItemReq FromArguments(List<string> arguments)
    {
        if (arguments.Count != 1 || !int.TryParse(arguments[0], out int minStage))
        {
            throw new RandoException("Expected SUMMON(minStage).", "Invalid summon requirement");
        }

        return new SummonItemReq(minStage);
    }

    public override string GetDisplay(Func<string, string> itemNameFunc) => $"Summon at Stage {minStage}";}
