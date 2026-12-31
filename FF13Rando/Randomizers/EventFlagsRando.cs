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
    // Append new events to preserve existing save indices. Each event pays its whole group together.
    private static readonly string[] RewardFlags =
    {
        "r_reward_init",
        "r_ch03_e1", "r_ch03_e5",
        "r_ch04_e1", "r_ch04_e2",
        "r_ch05_e1", "r_ch05_e2",
        "r_ch06_e1", "r_ch06_e2",
        "r_ch07_e1", "r_ch07_e2",
        "r_ch08_e1",
        "r_ch09_e1", "r_ch09_e2",
        "r_ch10_e1", "r_ch10_e2", "r_ch10_e3",
        "r_ch11_e1", "r_ch11_e3", "r_ch11_e12",
        "r_ch12_e1",
        "r_ch13_e1", "r_ch13_e3",
        "r_bt01001", "r_bt01016", "r_bt02001", "r_bt02017",
        "r_bt03013", "r_bt03037", "r_bt04026", "r_bt04036",
        "r_bt06022", "r_bt07031", "r_bt07050", "r_bt08008",
        "r_bt08012", "r_bt09041", "r_bt09042", "r_bt10060",
        "r_bt11100", "r_bt11412", "r_bt11628", "r_bt12014",
        "r_bt12042", "r_bt12083"
    };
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

        foreach (string rewardFlag in RewardFlags)
        {
            ReserveFlag(rewardFlag);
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
