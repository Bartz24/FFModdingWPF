using Bartz24.Data;
using Bartz24.RandoWPF.Data.Areas;
using FF13Rando;

namespace Bartz24.RandoWPF.Tests;

[TestClass]
public class FF13RecruitmentTests
{
    private static readonly string DataDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../FF13Rando/bin/data"));

    [TestMethod]
    public void EachCharacterHasOneSourceAndOneEidolonRequirement()
    {
        using FF13SeedGenerator generator = new();
        List<ItemData> members = new();
        List<TreasureData> sources = new();
        List<BattleDropData> battles = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "items.csv"), row => members.Add(new(row)), FileHelpers.CSVFileHeader.HasHeader);
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "treasures.csv"), row => sources.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "battledrops.csv"), row => battles.Add(new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        members.RemoveAll(item => !item.Traits.Contains("Party"));
        sources.RemoveAll(location => !location.Traits.Contains("Party"));
        battles.RemoveAll(battle => !battle.Traits.Contains("Eidolon"));

        Assert.AreEqual(6, members.Count);
        Assert.IsTrue(members.All(member => member.Category == "Key" && member.Classification == ItemClassification.Progression));
        Assert.AreEqual(members.Count, sources.Count);
        TreasureData starter = sources.Single(source => source.Traits.Contains("Starter"));
        Assert.AreEqual("z_ini_party", starter.ID);
        Assert.IsTrue(starter.Traits.Contains("Same"));
        Assert.IsTrue(starter.Areas.Contains("Initial"));
        AreaGraph graph = new(generator);
        graph.ReadFromCSVs(Path.Combine(DataDirectory, "areas.csv"), Path.Combine(DataDirectory, "areaConnections.csv"));
        graph.VerifyIntegrity();
        Dictionary<string, FF13EventLocation> events = new();
        FileHelpers.ReadCSVFile(Path.Combine(DataDirectory, "fakeChecks.csv"), row => events.Add(row[0], new(generator, row)), FileHelpers.CSVFileHeader.HasHeader);
        List<string> requiredMembers = new();
        foreach (BattleDropData battle in battles)
        {
            string eidolon = battle.Name[..^" Drop".Length];
            FF13EventLocation defeat = events[$"Defeat {eidolon}"];
            Assert.IsTrue(battle.Requirements.GetPossibleRequirements().Contains(defeat.ID), battle.Name);
            Assert.AreEqual(battle.Areas.Single(), defeat.Areas.Single());
            IEnumerable<AmountItemReq> itemRequirements = defeat.Requirements is AmountItemReq member
                ? [member]
                : defeat.Requirements.GetOf<AmountItemReq>();
            requiredMembers.Add(itemRequirements.SelectMany(requirement => requirement.GetPossibleRequirements())
                .Single(item => item.StartsWith("key_chr_")));
        }

        CollectionAssert.AreEquivalent(members.Select(member => member.ID).ToArray(), requiredMembers);
    }
}
