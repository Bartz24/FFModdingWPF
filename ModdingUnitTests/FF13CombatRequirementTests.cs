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
        Assert.IsFalse(dahaka.AreItemReqsMet(state));
        state.ItemsAvailable["Defeat Dahaka"] = 1;
        Assert.IsFalse(dahaka.AreItemReqsMet(state));
        state.ItemsAvailable["Clear Missions 24-26"] = 1;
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
    public void ChapterSelectRequiresTheMatchingKeyAndKeepsTheLakeBreshaHealingCheck()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<ItemData> keys = new();
        List<TreasureData> sources = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "items.csv"), row => keys.Add(new(row)), FileHelpers.CSVFileHeader.HasHeader);
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => sources.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        keys.RemoveAll(item => !item.Traits.Contains("Chapter"));
        sources.RemoveAll(location => !location.Traits.Contains("Chapter"));

        Assert.AreEqual(13, keys.Count);
        Assert.AreEqual(keys.Count, sources.Count);
        Assert.AreEqual("z_ini_chapter", sources[0].ID);
        Assert.IsTrue(sources[0].Areas.Contains("Initial"));
        Assert.IsTrue(sources[0].Traits.Contains("Starter"));
        Assert.IsFalse(sources.Any(source => source.Traits.Contains("Missable")));
        Assert.IsFalse(sources.Skip(1).Any(source => source.Traits.Contains("Same")));

        for (int chapter = 1; chapter <= 13; chapter++)
        {
            ProgressionState state = CreateCombatReadyState();
            state.ItemsAvailable["key_shop_00"] = 2;
            ItemData key = keys.Single(item => item.ID == $"key_ch_{chapter:D2}");
            Assert.AreEqual($"Chapter {chapter}", key.Name);
            Assert.AreEqual("Key", key.Category);
            Assert.AreEqual(ItemClassification.Progression, key.Classification);
            if (chapter == 12)
            {
                state.ItemsAvailable["key_chr_lig"] = 1;
                state.ItemsAvailable["key_c_odin"] = 1;
                state.ItemsAvailable["cry_stage"] = 6;
            }

            Assert.AreEqual(1, graph.GetAllAccessibleAreas("Initial", state).Count());
            state.ItemsAvailable[key.ID] = 1;
            string destination = graph.Connections.Single(connection => connection.Name == key.Name).ToAreaName;
            CollectionAssert.AreEquivalent(new[] { "Initial", destination },
                graph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToArray());
        }

        ProgressionState withoutHealing = new();
        withoutHealing.ItemsAvailable["key_ch_03"] = 1;
        Assert.IsFalse(graph.GetAllAccessibleAreas("Initial", withoutHealing).Any(area => area.Name == "Lake Bresha"));
    }

    private static List<TreasureData> LoadTreasureChecks(FF13SeedGenerator generator)
    {
        List<TreasureData> treasures = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => treasures.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        foreach (FF13ItemReq requirement in treasures.SelectMany(treasure => FF13ItemReq.FindRequirements<FF13ItemReq>(treasure.Requirements)))
        {
            requirement.Resolve(generator);
        }
        return treasures;
    }

    [TestMethod]
    public void NarthexRequiresWrathWithoutTesseractsProgress()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<TreasureData> treasures = LoadTreasureChecks(generator);
        List<TreasureData> sources = treasures.Where(treasure => treasure.Traits.Contains("Wrath")).ToList();
        Assert.AreEqual(13, sources.Count);
        Assert.IsTrue(sources.All(source => source.ID.StartsWith("tre_lasd_") && source.ID != "tre_lasd_024"));
        TreasureData chest = treasures.Single(treasure => treasure.ID == "tre_lasd_024");
        TreasureData expansion = treasures.Single(treasure => treasure.ID == "z_ran_stg_13");
        ProgressionState state = new();
        state.ItemsAvailable["key_ch_13"] = 1;
        state.ItemsAvailable["key_wrath"] = 12;
        RefreshAccess(generator, graph, state);
        Assert.IsFalse(chest.AreItemReqsMet(state));

        state.ItemsAvailable["key_wrath"] = 13;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(chest.AreItemReqsMet(state));
        Assert.IsFalse(expansion.AreItemReqsMet(state));
        Assert.IsTrue(sources.All(source => !source.Requirements.GetPossibleRequirements().Contains("Enter the Narthex")));

        state.ItemsAvailable["Chapter 13 Fights"] = 1;
        Assert.IsTrue(expansion.AreItemReqsMet(state));
        Assert.IsTrue(sources.All(source => source.AreItemReqsMet(state)));
        state.ItemsAvailable.Remove("Enter the Narthex");
        Assert.IsFalse(expansion.AreItemReqsMet(state));
        Assert.IsFalse(chest.AreItemReqsMet(state));
    }

    [TestMethod]
    public void MissionRanksUnlockHuntsAndTheirRoutesProgressively()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<TreasureData> treasures = LoadTreasureChecks(generator);
        List<TreasureData> sources = treasures.Where(treasure => treasure.Traits.Contains("MissionRank")).ToList();
        Assert.AreEqual(4, sources.Count);
        Assert.IsTrue(sources.All(source => source.Areas.Contains("Archylte Steppe") && !source.Traits.Contains("Mission")));
        List<TreasureData> missions = treasures.Where(treasure => treasure.Traits.Contains("Mission")).ToList();
        ProgressionState state = CreateCombatReadyState();
        state.ItemsAvailable["key_ch_11"] = 1;
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["key_chr_van"] = 1;
        state.ItemsAvailable["key_field_00"] = 1;
        state.ItemsAvailable["key_pal_namva"] = 1;
        state.ItemsAvailable["key_pal_haerii"] = 1;
        state.ItemsAvailable["key_pal_fault"] = 1;
        int[] faultwarrensCounts = [0, 0, 4, 9, 17];
        int[] pathTreasureCounts = [0, 0, 2, 5, 7];
        for (int copies = 0; copies <= 4; copies++)
        {
            state.ItemsAvailable["key_mis_rank"] = copies;
            RefreshAccess(generator, graph, state);
            Assert.IsTrue(sources.All(source => source.AreItemReqsMet(state)));
            Assert.AreEqual(copies >= 3, state.AreasAccessible.Contains("Oerba"));
            Assert.AreEqual(pathTreasureCounts[copies], treasures.Count(treasure => treasure.ID.StartsWith("tre_gpoc_") && treasure.AreItemReqsMet(state)));
            Assert.AreEqual(faultwarrensCounts[copies] * 2, missions.Count(mission => mission.Areas.Contains("Faultwarrens") && mission.AreItemReqsMet(state)));
            foreach (TreasureData mission in missions)
            {
                int missionNumber = GetMissionNumber(mission);
                int requiredRank = missionNumber switch
                {
                    <= 5 => 1,
                    <= 15 or >= 18 and <= 22 or 28 or >= 35 and <= 37 or 39 or 56 or 57 => 2,
                    16 or 17 or >= 23 and <= 27 or >= 29 and <= 34 or 38 or 40 or 42 or 43 or 47 or 50 or 54 or 58 => 3,
                    _ => 4
                };
                string rankName = $"Rank {"DCBA"[requiredRank - 1]} Hunts";
                Assert.IsTrue(mission.Requirements.GetPossibleRequirements().Contains(rankName), mission.Name);
                int routeRank = missionNumber switch
                {
                    21 or 22 when mission.Traits.Contains("Missable") => 3,
                    28 => 3,
                    50 => 4,
                    _ => requiredRank
                };
                Assert.AreEqual(copies >= routeRank, mission.AreItemReqsMet(state), mission.Name);
            }
        }
    }

    [TestMethod]
    public void TaejinsTowerRequiresBothMenhirrimGroupsBeforeDahaka()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        LoadAreaGraph(generator);
        var events = generator.Get<TreasureRando>().ItemLocations;
        List<TreasureData> treasures = LoadTreasureChecks(generator);
        List<TreasureData> towerChests = treasures.Where(treasure => treasure.ID.StartsWith("tre_gptt_")).ToList();
        List<TreasureData> towerMissions = treasures.Where(treasure => treasure.ID.StartsWith("tre_ms_z")).ToList();
        ProgressionState state = CreateCombatReadyState();
        state.AreasAccessible.Add("Taejin's Tower");
        state.AreasAccessible.Add("Archylte Steppe");
        state.ItemsAvailable["Rank A Hunts"] = 1;
        state.ItemsAvailable["Rank B Hunts"] = 1;
        Assert.IsFalse(events["Clear Missions 21-23"].AreItemReqsMet(state));
        state.ItemsAvailable.Remove("Rank B Hunts");
        state.ItemsAvailable["Rank C Hunts"] = 1;
        Assert.IsFalse(events["Clear Missions 21-23"].AreItemReqsMet(state));
        Assert.AreEqual(2, towerMissions.Count(mission => mission.AreItemReqsMet(state)));

        state.ItemsAvailable["Rank B Hunts"] = 1;
        Assert.IsTrue(events["Clear Missions 21-23"].AreItemReqsMet(state));
        Assert.IsFalse(events["Clear Missions 24-26"].AreItemReqsMet(state));
        Assert.AreEqual(3, towerMissions.Count(mission => mission.AreItemReqsMet(state)));
        AssertAccessibleChests(1, 2, 3, 4);

        state.ItemsAvailable["Clear Missions 21-23"] = 1;
        Assert.IsTrue(events["Clear Missions 24-26"].AreItemReqsMet(state));
        Assert.IsFalse(events["Defeat Dahaka"].AreItemReqsMet(state));
        Assert.AreEqual(6, towerMissions.Count(mission => mission.AreItemReqsMet(state)));
        AssertAccessibleChests(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 18);

        state.ItemsAvailable["Clear Missions 24-26"] = 1;
        Assert.IsTrue(events["Defeat Dahaka"].AreItemReqsMet(state));
        Assert.AreEqual(6, towerMissions.Count(mission => mission.AreItemReqsMet(state)));
        AssertAccessibleChests(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 18, 19);
        List<TreasureData> lateMissions = treasures.Where(treasure => treasure.ID.StartsWith("tre_ms_n013_") || treasure.ID.StartsWith("tre_ms_n041_")).ToList();
        Assert.AreEqual(4, lateMissions.Count);
        Assert.IsFalse(lateMissions.Any(mission => mission.AreItemReqsMet(state)));

        state.ItemsAvailable["Defeat Dahaka"] = 1;
        Assert.AreEqual(12, towerMissions.Count(mission => mission.AreItemReqsMet(state)));
        Assert.IsTrue(lateMissions.All(mission => mission.AreItemReqsMet(state)));
        AssertAccessibleChests(Enumerable.Range(1, 19).ToArray());

        void AssertAccessibleChests(params int[] expected)
        {
            int[] accessible = towerChests.Where(chest => chest.AreItemReqsMet(state)).Select(chest => int.Parse(chest.ID[^3..])).ToArray();
            CollectionAssert.AreEquivalent(expected, accessible);
        }
    }

    [TestMethod]
    public void PalingsGateOnlyTheAreasBeyondTheirBarriers()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        Dictionary<string, TreasureData> checks = LoadTreasureChecks(generator).ToDictionary(treasure => treasure.ID);
        ProgressionState state = CreateCombatReadyState();
        state.ItemsAvailable["key_ch_11"] = 1;
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["key_field_00"] = 1;

        RefreshAccess(generator, graph, state);
        Assert.IsTrue(checks["tre_ms_k002_01"].AreItemReqsMet(state));
        Assert.IsTrue(checks["tre_ms_t006_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_k003_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n044_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n018_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n017_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n034_01"].AreItemReqsMet(state));

        state.ItemsAvailable["key_chr_van"] = 1;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(checks["tre_ms_k003_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n009_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_gpda_021"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n007_01"].AreItemReqsMet(state));

        state.ItemsAvailable["key_pal_fault"] = 1;
        RefreshAccess(generator, graph, state);
        Assert.IsFalse(checks["tre_gpoc_001"].AreItemReqsMet(state));
        state.ItemsAvailable["key_pal_haerii"] = 1;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(checks["tre_ms_n009_01"].AreItemReqsMet(state));
        Assert.IsTrue(checks["tre_gpda_026"].AreItemReqsMet(state));
        Assert.IsTrue(checks["tre_gpoc_001"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n012_01"].AreItemReqsMet(state));

        state.ItemsAvailable.Remove("key_pal_fault");
        state.ItemsAvailable["key_pal_namva"] = 1;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(checks["tre_ms_n009_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n036_01"].AreItemReqsMet(state));
        state.ItemsAvailable.Remove("key_field_00");
        RefreshAccess(generator, graph, state);
        Assert.IsFalse(checks["tre_ms_n009_01"].AreItemReqsMet(state));
        Assert.IsTrue(checks["tre_gpda_022"].AreItemReqsMet(state));
        Assert.IsTrue(checks["tre_ms_n007_01"].AreItemReqsMet(state));

        Assert.IsFalse(checks["tre_ms_k003_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n018_01"].AreItemReqsMet(state));
        Assert.IsFalse(checks["tre_ms_n016_01"].AreItemReqsMet(state));
    }

    [TestMethod]
    public void GysahlReinsUnlockOnlyTreasuresAndMissionsThatRequireRiding()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<TreasureData> treasures = LoadTreasureChecks(generator);
        ProgressionState state = CreateCombatReadyState();
        state.ItemsAvailable["key_ch_11"] = 1;
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["key_chr_van"] = 1;
        state.ItemsAvailable["key_pal_namva"] = 1;
        state.ItemsAvailable["key_pal_haerii"] = 1;
        state.ItemsAvailable["key_pal_fault"] = 1;

        RefreshAccess(generator, graph, state);
        Assert.IsTrue(state.AreasAccessible.Contains("Archylte Steppe"));
        Assert.IsFalse(state.AreasAccessible.Contains("Aggra's Pasture"));
        HashSet<TreasureData> onFoot = treasures.Where(treasure => treasure.AreItemReqsMet(state)).ToHashSet();
        state.ItemsAvailable["key_field_00"] = 1;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(state.AreasAccessible.Contains("Aggra's Pasture"));
        List<TreasureData> reachable = treasures.Where(treasure => treasure.AreItemReqsMet(state)).ToList();
        Assert.AreEqual(30, reachable.Count(treasure => treasure.ID.StartsWith("tre_gpda_")));
        Assert.AreEqual(7, reachable.Count(treasure => treasure.ID.StartsWith("tre_gpoc_")));
        Assert.AreEqual(128, reachable.Count(treasure => treasure.Traits.Contains("Mission")));

        foreach (TreasureData treasure in reachable)
        {
            bool needsChocobo = treasure.ID is "tre_gpda_004" or "tre_gpda_011" or "tre_gpda_019" or "tre_gpda_020"
                or "tre_gpda_024" or "tre_gpda_025" or "tre_gpda_026" or "tre_gpda_027" or "tre_gpda_028"
                or "tre_gpyu_017" or "tre_gpyu_018"
                || treasure.ID.StartsWith("tre_gpoc_");
            if (treasure.Traits.Contains("Mission"))
            {
                needsChocobo = GetMissionNumber(treasure) is 15 or 30 or 31 or >= 33 and <= 51 or 55 or 62;
            }

            Assert.AreEqual(!needsChocobo, onFoot.Contains(treasure), treasure.ID);
            if (treasure.ID is "tre_gpda_004" or "tre_gpda_011" or "tre_gpda_019" or "tre_gpda_020"
                or "tre_ms_n011_01" or "tre_ms_n011_02" or "tre_ms_n043_01" or "tre_ms_n043_02")
            {
                Assert.AreEqual("Archylte Steppe", treasure.Areas.Single());
                Assert.IsTrue(treasure.Requirements.GetPossibleRequirements().Contains("key_field_00"), treasure.ID);
            }
        }
    }

    [TestMethod]
    public void MissionRewardsRequireAccessToBothStoneAndMark()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<TreasureData> missions = LoadTreasureChecks(generator).Where(treasure => treasure.Traits.Contains("Mission")).ToList();
        Assert.AreEqual(64, missions.Count(mission => !mission.Traits.Contains("Missable")));
        Assert.AreEqual(64, missions.Count(mission => mission.Traits.Contains("Missable")));

        ProgressionState state = CreateCombatReadyState();
        state.ItemsAvailable["key_ch_11"] = 1;
        state.ItemsAvailable["key_field_00"] = 1;
        state.ItemsAvailable["key_pal_namva"] = 1;
        state.ItemsAvailable["key_pal_haerii"] = 1;
        state.ItemsAvailable["key_pal_fault"] = 1;
        state.ItemsAvailable["key_chr_van"] = 1;
        RefreshAccess(generator, graph, state);
        foreach (TreasureData mission in missions)
        {
            Assert.IsFalse(mission.AreItemReqsMet(state), mission.Name);
        }

        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable.Remove("key_chr_van");
        RefreshAccess(generator, graph, state);
        foreach (TreasureData mission in missions)
        {
            bool needsVanille = GetMissionNumber(mission) is >= 19 and <= 30 or 53 or 55 or 59 or 60 or 61 or 63 or 64;
            Assert.AreEqual(!needsVanille, mission.AreItemReqsMet(state), mission.Name);
        }

        state.ItemsAvailable["key_chr_van"] = 1;
        RefreshAccess(generator, graph, state);
        foreach (TreasureData mission in missions)
        {
            Assert.IsTrue(mission.AreItemReqsMet(state), mission.Name);
            foreach (string stoneArea in mission.Requirements.GetPossibleRequirements().Where(graph.Areas.ContainsKey))
            {
                state.AreasAccessible.Remove(stoneArea);
                Assert.IsFalse(mission.AreItemReqsMet(state), mission.Name);
                state.AreasAccessible.Add(stoneArea);
            }
        }
    }

    [TestMethod]
    public void BetaBehemothRequiresHealthAndRenewableHealing()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        LoadAreaGraph(generator);
        ItemReq gate = generator.Get<TreasureRando>().ItemLocations["Defeat Beta Behemoth"].Requirements;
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
        state.ItemsAvailable["key_ch_01"] = 1;
        state.ItemsAvailable["key_ch_02"] = 1;
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["wea_hop_002"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        RefreshAccess(generator, graph, state);
        CollectionAssert.AreEquivalent(new[] { "tre_hang_007", "tre_hang_008" },
            treasures.Where(treasure => !treasure.AreItemReqsMet(state)).Select(treasure => treasure.ID).ToArray());
        Assert.IsTrue(state.AreasAccessible.Contains("Pulse Vestige"));

        state.ItemsAvailable["key_shop_00"] = 2;
        RefreshAccess(generator, graph, state);
        Assert.AreEqual(8, treasures.Count(treasure => treasure.AreItemReqsMet(state)));
        Assert.IsTrue(state.AreasAccessible.Contains("Pulse Vestige"));
    }

    [TestMethod]
    public void ChapterFourOpeningRewardDoesNotRequireThePantheronEvent()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        List<TreasureData> treasures = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => treasures.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        ProgressionState state = new();
        state.AreasAccessible.Add("Vile Peaks");
        Assert.AreEqual("z_shp_04_06", treasures.Single(treasure => treasure.AreItemReqsMet(state)).ID);

        state.ItemsAvailable["Defeat Pantheron x4"] = 1;
        Assert.IsTrue(treasures.Single(treasure => treasure.ID == "tre_vpek_001").AreItemReqsMet(state));
        Assert.IsFalse(treasures.Single(treasure => treasure.ID == "z_ran_stg_04").AreItemReqsMet(state));
    }

    [DataTestMethod]
    [DataRow(5, "Gapra Whitewood", "tre_gapr_001")]
    [DataRow(6, "Sunleth Waterscape", "tre_snls_003")]
    [DataRow(7, "Palumpolum", "tre_pmpm_023")]
    [DataRow(8, "Nautilus", "tre_nati_001")]
    [DataRow(10, "Fifth Ark", "tre_fark_001")]
    [DataRow(13, "Orphan's Cradle", "tre_lasd_001")]
    public void ChapterFightsLeaveOpeningRewardsAccessible(int chapter, string area, string firstCombatTreasure)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        LoadAreaGraph(generator);
        string eventName = $"Chapter {chapter} Fights";
        Assert.AreEqual(area, generator.Get<TreasureRando>().ItemLocations[eventName].Areas.Single());
        List<TreasureData> rewards = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => rewards.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "battledrops.csv"), row => rewards.Add(new BattleDropData(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "enemydrops.csv"), row => rewards.Add(new EnemyDropData(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        ProgressionState state = new();
        state.AreasAccessible.Add(area);
        foreach (TreasureData reward in rewards.Where(location => location.Areas.Contains(area)))
        {
            if (reward.ID == "tre_lasd_024")
            {
                Assert.IsFalse(reward.Requirements.GetPossibleRequirements().Contains(eventName));
                continue;
            }

            bool openingReward = reward.ID.StartsWith("z_shp_") || reward.ID is
                "tre_snls_001" or "tre_snls_002" or "tre_snls_004" or "tre_snls_007" or "tre_snls_008" or
                "tre_pmpm_001" or "tre_pmpm_002" or "tre_pmpm_003" or "tre_pmpm_004" or "tre_pmpm_005" or "tre_pmpm_012" or
                "tre_nati_004" or "tre_nati_005" or
                "tre_lasd_005" or "tre_lasd_006" or "tre_lasd_007" or "tre_lasd_008" or "tre_lasd_009" or "tre_lasd_010" or "tre_lasd_012";
            Assert.AreEqual(openingReward, reward.AreItemReqsMet(state), reward.ID);
            Assert.AreEqual(!openingReward, reward.Requirements.GetPossibleRequirements().Contains(eventName), reward.ID);
        }

        state.ItemsAvailable[eventName] = 1;
        Assert.IsTrue(rewards.Single(reward => reward.ID == firstCombatTreasure).AreItemReqsMet(state));
    }

    [TestMethod]
    public void DefeatEventsUnlockRewardsAndRoutesInTheSameSphere()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        TreasureRando treasures = generator.Get<TreasureRando>();
        FF13ItemPlacer placer = new(generator, graph);
        List<FF13ItemLocation> locations = treasures.ItemLocations.Values.ToList();
        Assert.IsTrue(locations.All(placer.IsFixedLocation));
        foreach (var (item, amount) in CreateCombatReadyState().ItemsAvailable)
        {
            AddCheck(item, "Initial", "", item, (uint)amount);
        }
        AddCheck("chapter", "Initial", "", "key_ch_11");
        AddCheck("hope", "Initial", "", "key_chr_hop");
        AddCheck("vanille", "Initial", "", "key_chr_van");
        TreasureData reward = AddCheck("reward", "Vallis Media", "I(Defeat Alexander)", "it_potion");
        TreasureData springs = AddCheck("springs", "Sulyya Springs", "", "it_potion");

        SphereCalculator<FF13ItemLocation> calculator = new(generator, graph);
        calculator.CalculateSpheres(locations.ToOrderedSet(), false);
        Assert.AreEqual(1, calculator.Spheres[treasures.ItemLocations["Defeat Alexander"]]);
        Assert.AreEqual(1, calculator.Spheres[treasures.ItemLocations["Defeat Hecatoncheir"]]);
        Assert.AreEqual(1, calculator.Spheres[reward]);
        Assert.AreEqual(1, calculator.Spheres[springs]);

        TreasureData AddCheck(string id, string area, string requirements, string item, uint amount = 1)
        {
            TreasureData location = new(generator, [id, id, area, requirements, ""]);
            treasures.treasures.Add(id, new() { Data = new byte[12], sItemResourceId = item, iItemCount = amount });
            locations.Add(location);
            return location;
        }
    }

    [DataTestMethod]
    [DataRow("key_chr_sno", "Lake Bresha", "btsc03037")]
    [DataRow("key_chr_lig", "Vile Peaks", "btsc04036")]
    [DataRow("key_chr_sno", "Palumpolum", "btsc07042")]
    [DataRow("key_c_shiva", "Palumpolum", "btsc07042")]
    [DataRow("key_chr_saz", "Nautilus", "btsc08012")]
    [DataRow("key_chr_fan", "Fifth Ark", "btsc10060")]
    [DataRow("key_chr_hop", "Vallis Media", "btsc11100")]
    [DataRow("key_chr_van", "Mah'habara", "btsc11412")]
    [DataRow("key_chr_lig", "Initial", "btsc12001")]
    [DataRow("key_c_odin", "Initial", "btsc12001")]
    public void MissingFightRequirementOnlyBlocksLocalProgression(string missingItem, string beforeFight, string rewardId)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaGraph graph = LoadAreaGraph(generator);
        List<BattleDropData> rewards = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "battledrops.csv"), row => rewards.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        BattleDropData reward = rewards.Single(location => location.ID == rewardId);
        ProgressionState state = CreateCombatReadyState();
        for (int chapter = 1; chapter <= 13; chapter++)
        {
            state.ItemsAvailable[$"key_ch_{chapter:D2}"] = 1;
        }

        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["key_chr_van"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        state.ItemsAvailable["wea_hop_002"] = 1;
        state.ItemsAvailable["key_c_shiva"] = 1;
        state.ItemsAvailable["key_c_odin"] = 1;
        state.ItemsAvailable["key_shop_00"] = 2;
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(reward.AreItemReqsMet(state));
        state.ItemsAvailable.Remove(missingItem);
        RefreshAccess(generator, graph, state);
        Assert.IsTrue(state.AreasAccessible.Contains(beforeFight));
        Assert.IsFalse(reward.AreItemReqsMet(state));
        var starts = graph.Connections.Where(connection => connection.FromAreaName == "Initial").Select(connection => connection.ToAreaName).ToHashSet();
        Assert.AreEqual(13, starts.Count);
        if (missingItem is "key_chr_lig" or "key_c_odin")
        {
            starts.Remove("Eden");
            Assert.IsFalse(state.AreasAccessible.Contains("Eden"));
        }
        Assert.IsTrue(starts.IsSubsetOf(state.AreasAccessible));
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

    [DataTestMethod]
    [DataRow("key_chr_lig", "key_c_odin")]
    [DataRow("key_chr_sno", "key_c_shiva")]
    [DataRow("key_chr_saz", "key_c_bryn")]
    [DataRow("key_chr_fan", "key_c_baha")]
    [DataRow("key_chr_hop", "key_c_alexa")]
    [DataRow("key_chr_van", "key_c_hecat")]
    public void SummonRequiresMatchingCharacterAndEidolithAtOrAboveMinimumStage(string character, string eidolith)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaConnection connection = new(generator, ["Path", "Start", "End", "SUMMON(3)", ""]);
        ItemReq requirement = connection.Requirements;
        List<string> dependencies = requirement.GetPossibleRequirements();
        Assert.IsTrue(dependencies.Contains("cry_stage"));
        Assert.IsTrue(dependencies.Contains(character));
        Assert.IsTrue(dependencies.Contains(eidolith));

        ProgressionState state = new();
        state.ItemsAvailable["cry_stage"] = 2;
        state.ItemsAvailable[eidolith] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable.Remove(eidolith);
        state.ItemsAvailable[character] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        foreach (string otherEidolith in dependencies.Where(item => item.StartsWith("key_c_") && item != eidolith))
        {
            state.ItemsAvailable[otherEidolith] = 1;
        }

        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable[eidolith] = 1;
        Assert.IsTrue(requirement.IsValid(state));
        state.ItemsAvailable["cry_stage"] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["cry_stage"] = 3;
        Assert.IsTrue(requirement.IsValid(state));
    }

    [TestMethod]
    public void SummonAtStageOneNeedsNoExpansion()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        ItemReq requirement = ItemReq.Parse("AND(I(key_ch_11)|SUMMON(1))");
        Assert.IsFalse(requirement.GetPossibleRequirements().Contains("cry_stage"));
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_sno"] = 1;
        state.ItemsAvailable["key_c_shiva"] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["key_ch_11"] = 1;
        Assert.IsTrue(requirement.IsValid(state));
    }

    [DataTestMethod]
    [DataRow("SUMMON()")]
    [DataRow("SUMMON(0)")]
    [DataRow("SUMMON(11)")]
    [DataRow("SUMMON(2|3)")]
    public void SummonRequiresOneValidStage(string expression)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        Assert.ThrowsException<RandoException>(() => ItemReq.Parse(expression));
    }

    [TestMethod]
    public void PartyCountsDistinctRecruitsAndRolesPerMember()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        PartyItemReq requirement = (PartyItemReq)ItemReq.Parse("PARTY(2|2)");
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 2;
        state.ItemsAvailable["rol_hop_med"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        state.ItemsAvailable["rol_hop_syn"] = 1;
        state.ItemsAvailable["rol_lig_com"] = 2;
        state.ItemsAvailable["rol_lig_rav"] = 1;
        Assert.IsFalse(requirement.IsValid(state));

        state.ItemsAvailable["key_chr_lig"] = 1;
        state.ItemsAvailable.Remove("rol_lig_rav");
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["rol_lig_med"] = 1;
        Assert.IsTrue(requirement.IsValid(state));
        Assert.IsTrue(requirement.GetPossibleRequirements().Contains("rol_lig_med"));
        Assert.IsTrue(requirement.GetArchipelagoPreamble("FF13").Any(preamble => preamble.Contains("AtLeastRule")));
    }

    [TestMethod]
    public void PartyMustCoverEveryRoleAndAbilityWithinTheSameLineup()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        AreaConnection connection = new(generator, ["Path", "Start", "End", "AND(I(key_ch_11)|PARTY(2|1|2|SEN+SYN|mw000_00+mw020_00))", ""]);
        PartyItemReq requirement = FF13ItemReq.FindRequirements<PartyItemReq>(connection.Requirements).Single();
        requirement.Resolve(generator);

        ProgressionState state = new();
        state.ItemsAvailable["key_ch_11"] = 1;
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["key_chr_lig"] = 1;
        state.ItemsAvailable["key_chr_fan"] = 1;
        state.ItemsAvailable["rol_hop_med"] = 1;
        state.ItemsAvailable["rol_lig_med"] = 1;
        state.ItemsAvailable["rol_fan_sen"] = 1;
        state.ItemsAvailable["rol_hop_syn"] = 1;
        state.ItemsAvailable["cry_stage"] = 1;
        Assert.IsFalse(connection.Requirements.IsValid(state), "Only Fang has Sentinel, but Hope and Lightning are both needed.");

        state.ItemsAvailable["rol_hop_sen"] = 1;
        Assert.IsTrue(connection.Requirements.IsValid(state));
        state.ItemsAvailable.Remove("rol_hop_syn");
        Assert.IsFalse(connection.Requirements.IsValid(state));
        state.ItemsAvailable["rol_lig_syn"] = 1;
        state.ItemsAvailable.Remove("rol_lig_med");
        Assert.IsFalse(connection.Requirements.IsValid(state));
        state.ItemsAvailable["rol_lig_med"] = 1;
        Assert.IsTrue(connection.Requirements.IsValid(state));
    }

    [TestMethod]
    public void PartyChecksMinimumStageWithoutRoleOrAbilityLists()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        PartyItemReq requirement = (PartyItemReq)ItemReq.Parse("PARTY(1|0|3)");
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["cry_stage"] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["cry_stage"] = 2;
        Assert.IsTrue(requirement.IsValid(state));
        Assert.IsTrue(requirement.GetPossibleRequirements().Contains("cry_stage"));
    }

    [DataTestMethod]
    [DataRow("PARTY(1|1||MED)")]
    [DataRow("PARTY(1|1|||mw020_00)")]
    public void PartyAllowsOmittingMinimumStage(string expression)
    {
        using FF13SeedGenerator generator = CreateGenerator();
        PartyItemReq requirement = (PartyItemReq)ItemReq.Parse(expression);
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_lig"] = 1;
        state.ItemsAvailable["rol_lig_com"] = 1;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["rol_lig_med"] = 1;
        Assert.IsTrue(requirement.IsValid(state));
    }

    [TestMethod]
    public void PartyUsesTheRandomizedAbilityRoleAndStage()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        crystarium.abilityData.Add("mw000_00", new(["mw000_00", "Cure", "MED", "", "Healing", "", ""]));
        crystarium.crystariums["hope"]["Medic_2_mw000_00"].iRole = Role.Synergist;
        crystarium.crystariums["hope"]["Medic_2_mw000_00"].iStage = 4;
        PartyItemReq requirement = (PartyItemReq)ItemReq.Parse("PARTY(1|1|3||mw000_00)");
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["rol_hop_med"] = 1;
        state.ItemsAvailable["cry_stage"] = 3;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["rol_hop_syn"] = 1;
        Assert.IsTrue(requirement.IsValid(state), "A stage 4 ability can satisfy a party with a stage 3 minimum.");
        Assert.IsTrue(requirement.GetDisplay().Contains("Cure"));
        state.ItemsAvailable["cry_stage"] = 2;
        Assert.IsFalse(requirement.IsValid(state), "The minimum stage is unlocked but the ability is not.");
    }

    [TestMethod]
    public void AbilityTraitRequiresTheMatchingCharactersRoleAndStage()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        crystarium.abilityData.Add("ms200_00", new(["ms200_00", "Last Resort", "RAV", "h", "Required|Ranged", "", ""]));
        crystarium.abilityData.Add("ma000_00", new(["ma000_00", "Ruin", "COM", "", "Ranged", "", ""]));
        crystarium.crystariums["hope"]["Medic_2_mw000_00"].sAbility = "ms200_00";
        crystarium.crystariums["lightning"]["Medic_1_mw020_00"].sAbility = "ma000_00";

        AreaConnection connection = new(generator, ["Path", "Start", "End", "ABILITYTRAIT(Ranged|2)", ""]);
        AbilityTraitItemReq requirement = (AbilityTraitItemReq)connection.Requirements;
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["rol_lig_med"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        state.ItemsAvailable["cry_stage"] = 1;
        Assert.IsFalse(requirement.IsValid(state), "Last Resort moved from Ravager to Medic");
        state.ItemsAvailable["rol_hop_med"] = 1;
        Assert.IsTrue(requirement.IsValid(state));
        state.ItemsAvailable["cry_stage"] = 0;
        Assert.IsFalse(requirement.IsValid(state));
        state.ItemsAvailable["key_chr_lig"] = 1;
        Assert.IsTrue(requirement.IsValid(state), "Lightning has Ruin at stage 1");
    }

    [TestMethod]
    public void AbilityTraitIgnoresNonAbilityNodesAndAbilitiesAboveTheCap()
    {
        using FF13SeedGenerator generator = CreateGenerator();
        CrystariumRando crystarium = generator.Get<CrystariumRando>();
        crystarium.abilityData.Add("mw000_00", new(["mw000_00", "Cure", "MED", "", "Healing", "", ""]));
        crystarium.crystariums["hope"]["Ravager_1_"].sAbility = "mw000_00";
        AbilityTraitItemReq requirement = new("Healing", 1);
        requirement.Resolve(generator);
        ProgressionState state = new();
        state.ItemsAvailable["key_chr_hop"] = 1;
        state.ItemsAvailable["rol_hop_med"] = 1;
        state.ItemsAvailable["rol_hop_rav"] = 1;
        state.ItemsAvailable["cry_stage"] = 9;
        Assert.IsFalse(requirement.IsValid(state));
        Assert.AreEqual(0, requirement.GetPossibleRequirements().Count);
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

    private static int GetMissionNumber(TreasureData mission)
    {
        return int.Parse(mission.Name.Split(':')[0].Split(' ')[1]);
    }

    private static AreaGraph LoadAreaGraph(FF13SeedGenerator generator)
    {
        generator.Get<CrystariumRando>().abilityData.Add("mw020_00", new(["mw020_00", "Curasa", "MED", "", "Healing", "", ""]));
        AreaGraph graph = new(generator);
        graph.ReadFromCSVs(Path.Combine(DataDirectory, "areas.csv"), Path.Combine(DataDirectory, "areaConnections.csv"));
        TreasureRando treasures = generator.Get<TreasureRando>();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "fakeChecks.csv"), row =>
        {
            FF13EventLocation progressionEvent = new(generator, row);
            treasures.ItemLocations.Add(progressionEvent.ID, progressionEvent);
        }, FileHelpers.CSVFileHeader.HasHeader);

        var requirements = graph.Connections.Select(connection => connection.Requirements)
            .Concat(treasures.ItemLocations.Values.Select(location => location.Requirements));
        foreach (FF13ItemReq requirement in requirements.SelectMany(FF13ItemReq.FindRequirements<FF13ItemReq>))
        {
            requirement.Resolve(generator);
        }

        return graph;
    }

    private static ProgressionState CreateCombatReadyState()
    {
        ProgressionState state = new();
        state.ItemsAvailable["cry_stage"] = 9;
        state.ItemsAvailable["key_mis_rank"] = 4;
        state.ItemsAvailable["key_ctool"] = 1;
        foreach (string member in new[] { "lig", "sno", "saz", "fan" })
        {
            state.ItemsAvailable[$"key_chr_{member}"] = 1;
            foreach (string role in new[] { "com", "rav", "sen", "sab", "syn", "med" })
            {
                state.ItemsAvailable[$"rol_{member}_{role}"] = 1;
            }
        }

        return state;
    }

    private static void RefreshAccess(FF13SeedGenerator generator, AreaGraph graph, ProgressionState state)
    {
        var events = generator.Get<TreasureRando>().ItemLocations.Values.OfType<FF13EventLocation>().ToList();
        foreach (FF13EventLocation progressionEvent in events)
        {
            state.ItemsAvailable.Remove(progressionEvent.ID);
        }

        int previousCount;
        do
        {
            previousCount = state.ItemsAvailable.Count;
            state.AreasAccessible = graph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
            foreach (FF13EventLocation progressionEvent in events.Where(location => location.AreItemReqsMet(state)))
            {
                state.ItemsAvailable[progressionEvent.ID] = 1;
            }
        } while (state.ItemsAvailable.Count > previousCount);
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
