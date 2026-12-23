using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class EventFlagsRando : Randomizer
{
    private const string EventFlagsPath = @"\db\resident\eventflag.wdb";
    // DatabasePartyManager saves 256 words. Keep indices stable across seeds.
    private const uint EventFlagCapacity = 256 * 32;
    private const uint FirstChapterFlagIndex = 6100;
    private const int ChapterCount = 13;
    private const int ProgressBitCount = 4;
    private readonly DataStoreWDB<DataStoreEventFlag> eventFlags = new() { AlignStringTable = true };

    public EventFlagsRando(SeedGenerator generator) : base(generator) { }

    public override void Load()
    {
        RandoUI.SetUIProgressIndeterminate("Loading Event Flags...");
        eventFlags.LoadWDB(Generator, "13", EventFlagsPath);
        AddChapterFlags(eventFlags);
    }

    public override void Save()
    {
        RandoUI.SetUIProgressIndeterminate("Saving Event Flags...");
        eventFlags.SaveWDB(Generator, EventFlagsPath);
    }

    public static void AddChapterFlags(DataStoreWDB<DataStoreEventFlag> eventFlags)
    {
        HashSet<string> existingNames = eventFlags.Keys.ToHashSet();
        HashSet<uint> existingIndices = eventFlags.Values.Select(flag => flag.iFlagIndex).ToHashSet();
        List<DataStoreEventFlag> chapterFlags = new();
        for (int chapter = 1; chapter <= ChapterCount; chapter++)
        {
            for (int bitIndex = 0; bitIndex < ProgressBitCount; bitIndex++)
            {
                ReserveFlag($"r_ch{chapter:D2}_p{bitIndex}");
            }
            ReserveFlag($"r_ch{chapter:D2}_done");
        }

        foreach (DataStoreEventFlag chapterFlag in chapterFlags)
        {
            eventFlags.Add(chapterFlag);
        }

        void ReserveFlag(string flagName)
        {
            uint flagIndex = FirstChapterFlagIndex + (uint)chapterFlags.Count;
            if (flagIndex >= EventFlagCapacity || !existingIndices.Add(flagIndex) || !existingNames.Add(flagName))
            {
                throw new InvalidOperationException($"Cannot reserve chapter event flag {flagName} at index {flagIndex} in eventflag.wdb.");
            }
            chapterFlags.Add(new DataStoreEventFlag { ID = flagName, iFlagIndex = flagIndex });
        }
    }
}
