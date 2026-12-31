using Bartz24.FF13;
using FF13Rando;

namespace Bartz24.RandoWPF.Tests;

[TestClass]
public class ChapterFlagsTests
{
    [TestMethod]
    public void ChapterFlagsUseStableSaveIndicesAndScriptNames()
    {
        DataStoreWDB<DataStoreEventFlag> eventFlags = new();
        eventFlags.Add(new DataStoreEventFlag { ID = "stock", iFlagIndex = 6099 });
        EventFlagsRando.AddChapterFlags(eventFlags);

        Assert.AreEqual(6099u, eventFlags["stock"].iFlagIndex);
        Assert.AreEqual(111, eventFlags.Keys.Count);
        uint expectedIndex = 6100;
        for (int chapter = 1; chapter <= 13; chapter++)
        {
            for (int bitIndex = 0; bitIndex < 4; bitIndex++)
            {
                Assert.AreEqual(expectedIndex, eventFlags[$"r_ch{chapter:D2}_p{bitIndex}"].iFlagIndex);
                expectedIndex++;
            }
            Assert.AreEqual(expectedIndex, eventFlags[$"r_ch{chapter:D2}_done"].iFlagIndex);
            expectedIndex++;
        }
        Assert.AreEqual(expectedIndex, eventFlags["r_reward_init"].iFlagIndex);
        Assert.AreEqual(6166u, eventFlags["r_ch03_e1"].iFlagIndex);
        Assert.AreEqual(6180u, eventFlags["r_ch10_e2"].iFlagIndex);
        Assert.AreEqual(6184u, eventFlags["r_ch11_e12"].iFlagIndex);
        Assert.AreEqual(6187u, eventFlags["r_ch13_e3"].iFlagIndex);
        Assert.AreEqual(6188u, eventFlags["r_bt01001"].iFlagIndex);
        Assert.AreEqual(6209u, eventFlags["r_bt12083"].iFlagIndex);
        CollectionAssert.AreEquivalent(
            Enumerable.Range(6099, 111).Select(index => (uint)index).ToArray(),
            eventFlags.Values.Select(flag => flag.iFlagIndex).ToArray());
        Assert.IsTrue(eventFlags.Keys.All(flagName => flagName.Length < 16));
    }

    [DataTestMethod]
    [DataRow("r_ch13_done", 4000)]
    [DataRow("other_mod", 6164)]
    [DataRow("r_ch11_e12", 4000)]
    [DataRow("other_mod", 6187)]
    [DataRow("r_bt06022", 4000)]
    [DataRow("other_mod", 6209)]
    public void ConflictsLeaveExistingFlagsUntouched(string existingName, int existingIndex)
    {
        DataStoreWDB<DataStoreEventFlag> eventFlags = new();
        eventFlags.Add(new DataStoreEventFlag { ID = existingName, iFlagIndex = (uint)existingIndex });

        Assert.ThrowsException<InvalidOperationException>(() => EventFlagsRando.AddChapterFlags(eventFlags));
        Assert.AreEqual(1, eventFlags.Keys.Count);
        Assert.AreEqual((uint)existingIndex, eventFlags[existingName].iFlagIndex);
    }
}
