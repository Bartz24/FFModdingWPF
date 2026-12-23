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
        Assert.AreEqual(66, eventFlags.Keys.Count);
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
        Assert.IsTrue(expectedIndex <= 8192);
    }

    [DataTestMethod]
    [DataRow("r_ch13_done", 4000)]
    [DataRow("other_mod", 6164)]
    public void ConflictsLeaveExistingFlagsUntouched(string existingName, int existingIndex)
    {
        DataStoreWDB<DataStoreEventFlag> eventFlags = new();
        eventFlags.Add(new DataStoreEventFlag { ID = existingName, iFlagIndex = (uint)existingIndex });

        Assert.ThrowsException<InvalidOperationException>(() => EventFlagsRando.AddChapterFlags(eventFlags));
        Assert.AreEqual(1, eventFlags.Keys.Count);
        Assert.AreEqual((uint)existingIndex, eventFlags[existingName].iFlagIndex);
    }
}
