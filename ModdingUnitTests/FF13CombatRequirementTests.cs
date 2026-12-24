using Bartz24.Data;
using Bartz24.FF13;
using Bartz24.RandoWPF.Data.Areas;
using FF13Rando;

namespace Bartz24.RandoWPF.Tests;

[TestClass]
public class FF13CombatRequirementTests
{
    private static readonly string DataDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../FF13Rando/bin/data"));

    [TestMethod]
    public void LocationsUseExplicitRequirementsWithoutRoleOrStageThresholds()
    {
        using FF13SeedGenerator generator = new();
        List<EnemyDropData> drops = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "enemydrops.csv"), row => drops.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        EnemyDropData dahaka = drops.Single(drop => drop.ID == "m210");
        CollectionAssert.AreEqual(new[] { "m210_f", "m210_i", "m210_x1", "m210_z" }, dahaka.LinkedIDs);

        ProgressionState state = new();
        state.AreasAccessible.Add("Taejin's Tower");
        Assert.IsTrue(dahaka.AreItemReqsMet(state));

        TreasureData treasure = new(generator, ["chest", "Test chest", "Taejin's Tower", "I(key_field_00)", ""]);
        Assert.IsFalse(treasure.AreItemReqsMet(state));
        state.ItemsAvailable["key_field_00"] = 1;
        Assert.IsTrue(treasure.AreItemReqsMet(state));
    }

    [TestMethod]
    public void AreaConnectionsAcceptBothCsvLayouts()
    {
        using FF13SeedGenerator generator = new();
        AreaConnection connection = new(generator, ["Path", "Start", "End", "", "BothWays"]);
        AreaConnection ratedConnection = new(generator, ["Path", "Start", "End", "", "BothWays", "7"]);
        Assert.AreEqual(0, connection.BaseDifficulty);
        Assert.IsTrue(connection.Traits.Contains("BothWays"));
        Assert.AreEqual(7, ratedConnection.CreateReverse().BaseDifficulty);
    }

    [TestMethod]
    public void BetaBehemothRequiresHealthAndRenewableHealing()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        ItemReq gate = graph.Connections.Single(connection => connection.Name == "Beta Behemoth").Requirements;
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["wea_hop_001"] = 1;
        state.ItemsAvailable["key_shop_00"] = 2;
        state.ItemsAvailable["key_shop_02"] = 3;
        state.ItemsAvailable["cry_stage"] = 9;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        state.ItemsAvailable["wea_lig_001"] = 1;
        Assert.IsFalse(gate.IsValid(state), "Silk Tiger and no other weapon for Hope");

        state.ItemsAvailable["wea_hop_002"] = 1;
        Assert.IsTrue(gate.IsValid(state), "250 HP and tier 2 Potions");
        state.ItemsAvailable["key_shop_00"] = 1;
        state.ItemsAvailable["it_potion"] = 99;
        Assert.IsFalse(gate.IsValid(state), "Loose Potions do not count");
        state.ItemsAvailable["rol_hop_med"] = 1;
        Assert.IsFalse(gate.IsValid(state), "Cure is stage 2 for Hope");
        state.ItemsAvailable["rol_lig_med"] = 1;
        Assert.IsFalse(gate.IsValid(state), "Lightning has not joined");
        state.ItemsAvailable["key_chr_lig"] = 1;
        Assert.IsTrue(gate.IsValid(state), "Lightning can use Curasa while Hope meets the HP check");
        state.ItemsAvailable.Remove("rol_hop_rav");
        Assert.IsFalse(gate.IsValid(state), "Hope needs the HP node on Ravager");
    }

    [TestMethod]
    public void BetaBehemothBlocksOnlyTheLastTwoChapterOneTreasures()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<TreasureData> treasures = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => treasures.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        treasures.RemoveAll(treasure => !treasure.ID.StartsWith("tre_hang_"));
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["wea_hop_002"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        var before = graph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
        CollectionAssert.AreEquivalent(new[] { "tre_hang_007", "tre_hang_008" },
            treasures.Where(treasure => !treasure.Areas.Any(before.Contains)).Select(treasure => treasure.ID).ToArray());
        Assert.IsTrue(before.Contains("Pulse Vestige"));

        state.ItemsAvailable["key_shop_00"] = 2;
        var after = graph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
        Assert.AreEqual(8, treasures.Count(treasure => treasure.Areas.Any(after.Contains)));
        Assert.IsTrue(after.Contains("Pulse Vestige"));
    }

    [DataTestMethod]
    [DataRow("key_chr_sno", "Lake Bresha", "Lake Bresha after Shiva")]
    [DataRow("key_chr_lig", "Vile Peaks", "Vile Peaks after Odin")]
    [DataRow("key_chr_sno", "Palumpolum", "Palumpolum after Snow and Shiva")]
    [DataRow("key_c_shiva", "Palumpolum", "Palumpolum after Snow and Shiva")]
    [DataRow("key_chr_saz", "Nautilus", "Nautilus after Brynhildr")]
    [DataRow("key_chr_fan", "Fifth Ark", "Fifth Ark after Bahamut")]
    [DataRow("key_chr_hop", "Vallis Media", "Archylte Steppe")]
    [DataRow("key_chr_van", "Mah'habara", "Sulyya Springs")]
    [DataRow("key_chr_lig", "Eden", "Eden after Anavatapta Warmech")]
    [DataRow("key_c_odin", "Eden", "Eden after Anavatapta Warmech")]
    public void MissingFightRequirementOnlyBlocksLocalProgression(string missingItem, string beforeFight, string afterFight)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        ProgressionState state = new();
        foreach (string item in graph.Connections.SelectMany(connection => connection.Requirements.GetPossibleRequirements()))
        {
            state.ItemsAvailable[item] = 1;
        }

        Assert.IsTrue(graph.GetAllAccessibleAreas("Initial", state).Any(area => area.Name == afterFight));
        state.ItemsAvailable.Remove(missingItem);
        var reachable = graph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
        Assert.IsTrue(reachable.Contains(beforeFight));
        Assert.IsFalse(reachable.Contains(afterFight));
        var starts = graph.Connections.Where(connection => connection.FromAreaName == "Initial").Select(connection => connection.ToAreaName).ToHashSet();
        Assert.AreEqual(13, starts.Count);
        Assert.IsTrue(starts.IsSubsetOf(reachable));
    }

    [DataTestMethod]
    [DataRow(2, 49, 200, false)]
    [DataRow(2, 50, 200, true)]
    [DataRow(3, -40, 400, false)]
    [DataRow(3, -40, 420, true)]
    [DataRow(3, -60, 625, true)]
    [DataRow(3, -60, 620, false)]
    public void HealthUsesEquippedWeaponAtTheThreshold(int statType, int modifier, int baseHP, bool expected)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        generator.Get<TreasureRando>().treasures["z_ini_hop_hp"].iItemCount = (uint)baseHP;
        DataStoreEquip weapon = generator.Get<EquipRando>().equip["wea_hop_001"];
        weapon.u1StatType1 = (byte)statType;
        weapon.i8StatInitial = (short)modifier;
        HPItemReq requirement = new(250, 1);
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["wea_hop_001"] = 1;
        Assert.AreEqual(expected, requirement.IsValid(state));
    }

    [TestMethod]
    public void BothStageCapsAndActualExpansionsApply()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["wea_hop_002"] = 1;
        state.ItemsAvailable["rol_hop_med"] = 1;
        foreach (string expression in new[] { "HP(250|2)", "ABILITY(mw000_00|2)" })
        {
            FF13ItemReq requirement = (FF13ItemReq)ItemReq.Parse(expression);
            requirement.Resolve(generator);
            state.ItemsAvailable["cry_stage"] = 0;
            Assert.IsFalse(requirement.IsValid(state));
            state.ItemsAvailable["cry_stage"] = 1;
            Assert.IsTrue(requirement.IsValid(state));
        }

        foreach (string expression in new[] { "HP(250|1)", "ABILITY(mw000_00|1)" })
        {
            FF13ItemReq requirement = (FF13ItemReq)ItemReq.Parse(expression);
            requirement.Resolve(generator);
            Assert.IsFalse(requirement.IsValid(state));
        }
    }

    [TestMethod]
    public void ShopRequirementUsesActualInventoryAndTierForAnyItem()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        ShopItemReq requirement = new("it_phenxtal");
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_shop_00"] = 1;
        Assert.IsTrue(requirement.IsValid(state));
        state.ItemsAvailable.Clear();
        state.ItemsAvailable["key_shop_06"] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["key_shop_06"] = 2;
        Assert.IsTrue(requirement.IsValid(state));
    }

    private static AreaGraph LoadAreaGraph(FF13SeedGenerator generator)
    {
        AreaGraph graph = new(generator);
        graph.ReadFromCSVs(Path.Combine(DataDirectory, "areas.csv"), Path.Combine(DataDirectory, "areaConnections.csv"));
        foreach (FF13ItemReq requirement in graph.Connections.SelectMany(connection => FF13ItemReq.FindRequirements<FF13ItemReq>(connection.Requirements)))
        {
            requirement.Resolve(generator);
        }

        return graph;
    }

    private static FF13SeedGenerator CreateGenerator()
    {
        FF13SeedGenerator generator = new();
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        crystarium.crystariums["hope"] = new();
        crystarium.crystariums["lightning"] = new();
        AddNode("hope", Role.Ravager, 1, 50);
        AddNode("hope", Role.Medic, 2, 100);
        AddNode("hope", Role.Medic, 2, 0, "mw000_00");
        AddNode("lightning", Role.Medic, 1, 0, "mw020_00");
        TreasureRando treasures = generator.Get<TreasureRando>();
        treasures.treasures.Add("z_ini_hop_hp", new() { Data = new byte[12], iItemCount = 200 });
        treasures.treasures.Add("z_ini_lig_hp", new() { Data = new byte[12], iItemCount = 200 });
        EquipRando equipment = generator.Get<EquipRando>();
        equipment.equip.Add(new() { ID = "wea_hop_001", Data = new byte[128], u1StatType1 = 3, u8StatType2 = 1, i8StatInitial = -40 });
        equipment.equip.Add(new() { ID = "wea_hop_002", Data = new byte[128] });
        equipment.equip.Add(new() { ID = "wea_lig_001", Data = new byte[128] });
        ShopRando shops = generator.Get<ShopRando>();
        shops.shops.Add(new() { ID = "shop_item_a0", sItemLabel1 = "it_phenxtal" });
        shops.shops.Add(new() { ID = "shop_item_a1", sItemLabel1 = "it_potion", sItemLabel2 = "it_phenxtal" });
        shops.shops.Add(new() { ID = "shop_acc_a1", sItemLabel1 = "it_phenxtal" });
        shops.shops.Add(new() { ID = "shop_wea_a0", sItemLabel1 = "wea_hop_002" });
        return generator;

        void AddNode(string character, Role role, byte stage, ushort hp, string ability = "")
        {
            DataStoreCrystarium node = new() { Data = new byte[12] };
            node.iType = hp == 0 ? CrystariumType.Ability : CrystariumType.HP;
            node.iRole = role;
            node.iStage = stage;
            node.iValue = hp;
            node.sAbility = ability;
            crystarium.crystariums[character].Add($"{role}_{stage}_{ability}", node);
        }
    }
}
