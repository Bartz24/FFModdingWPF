using Bartz24.Data;
using Bartz24.Docs;
using Bartz24.FF13;
using Bartz24.FF13Series;
using Bartz24.RandoWPF;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using File = System.IO.File;

namespace FF13Rando;

public partial class BattleRando : Randomizer
{
    public DataStoreWDB<DataStoreBtScene> btscene = new();
    private const string ScriptPath = @"\db\resident\script.wdb";
    private const string LindblumPath = @"scene\lay\scene00003\bin\scene00003.win32.lyb";
    private readonly DataStoreWDB<DataStoreScript> scripts = new() { AlignStringTable = true };
    private readonly DataStoreLYB lindblum = new();

    public DataStoreWDB<DataStoreBtConstant> battleConsts = new();

    public SortedDictionary<string, DataStoreWDB<DataStoreBtSc>> btscs = new();
    public SortedDictionary<string, DataStoreWDB<DataStoreBtSc>> btscsOrig = new();

    public Dictionary<string, BattleData> battleData = new();
    public Dictionary<string, EnemyData> enemyData = new();

    public BattleRando(SeedGenerator randomizers) : base(randomizers) { }

    public override void Load()
    {
        RandoUI.SetUIProgressDeterminate("Loading Battle Data...", 0, 100);
        btscene.LoadWDB(Generator, "13", @"\db\resident\bt_scene.wdb");

        if (FF13Flags.Enemies.EnemiesFlag.FlagEnabled)
        {
            scripts.LoadWDB(Generator, "13", ScriptPath);
        }

        battleConsts.LoadWDB(Generator, "13", @"\db\resident\bt_constants.wdb");

        string btscWDBPath = Nova.GetNovaFile("13", @"btscene\wdb\btsc_wdb.bin", SetupData.Paths["Nova"], SetupData.Paths["13"]);
        string btscWDBOutPath = Generator.DataOutFolder + @"\btscene\wdb\btsc_wdb.bin";
        FileHelpers.CopyFile(btscWDBPath, btscWDBOutPath);
        Nova.UnpackWPD(btscWDBOutPath, SetupData.Paths["Nova"]);

        RandoUI.SetUIProgressDeterminate("Loading Battle Data...", 10, 100);

        FileHelpers.ReadCSVFile(@"data\battlescenes.csv", row =>
        {
            BattleData battle = new(row);
            battleData.Add(battle.ID, battle);
        }, FileHelpers.CSVFileHeader.HasHeader);

        RandoUI.SetUIProgressDeterminate("Loading Battle Data...", 20, 100);

        btscs = LoadBtscs();
        btscsOrig = LoadBtscs();

        RandoUI.SetUIProgressDeterminate("Loading Battle Data...", 90, 100);
        FileHelpers.ReadCSVFile(@"data\enemies.csv", row =>
        {
            EnemyData enemy = new(row);
            enemyData.Add(enemy.ID, enemy);
        }, FileHelpers.CSVFileHeader.HasHeader);

        string layoutPath = Nova.GetNovaFile("13", LindblumPath, SetupData.Paths["Nova"], SetupData.Paths["13"]);
        lindblum.LoadData(File.ReadAllBytes(layoutPath));
    }

    private SortedDictionary<string, DataStoreWDB<DataStoreBtSc>> LoadBtscs()
    {
        IEnumerable<string> files = Directory.GetFiles(Generator.DataOutFolder + @"\btscene\wdb\_btsc_wdb.bin").Where(path => battleData.ContainsKey(Path.GetFileNameWithoutExtension(path)));
        int maxCount = files.Count();
        int count = 0;
        ConcurrentDictionary<string, DataStoreWDB<DataStoreBtSc>> dict = new();
        Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = 8 }, path =>
        {
            int completed = Interlocked.Increment(ref count);
            RandoUI.SetUIProgressDeterminate($"Loading Encounter... ({completed} of {maxCount})", completed, maxCount);
            DataStoreWDB<DataStoreBtSc> btsc = new()
            {
                AlignStringTable = true,
                ID = Path.GetFileNameWithoutExtension(path)
            };
            btsc.Load(path);
            dict.TryAdd(Path.GetFileNameWithoutExtension(path), btsc);
        });

        // Unused encounter with invalid display-only goblins.
        dict.Remove("btsc11457", out _);
        return new(dict);
    }

    public override void Randomize()
    {
        RandoUI.SetUIProgressIndeterminate("Randomizing Battle Data...");
        MoveLindblumChapterSelector();

        if (FF13Flags.Enemies.EnemiesFlag.FlagEnabled)
        {
            FF13Flags.Enemies.EnemiesFlag.SetRand();

            try
            {
                EnemyRando enemyRando = Generator.Get<EnemyRando>();
                EncounterRandomizer encounters = new(enemyData, enemyRando.btCharaSpec, FF13Flags.Enemies.EnemyRank.Value, FF13Flags.Enemies.EnemyVariety.SelectedIndex);
                encounters.RandomizeEncounters(btscs.Values, battleData, scripts);
            }
            finally
            {
                RandomNum.ClearRand();
            }
        }

        if (FF13Flags.Stats.RandTPBorders.FlagEnabled)
        {
            FF13Flags.Stats.RandTPBorders.SetRand();
            RandomizeTPBorders();
            RandomNum.ClearRand();
        }
    }

    private void MoveLindblumChapterSelector()
    {
        Vector3 acrossFromSavePoint = new(-1924.46f, 0.0f, -3.5f);
        lindblum.MoveInstanceGroup("en_npc_0006", acrossFromSavePoint, "pm_fld_0204", "bx_atcn_0057", "bx_tr_0057");
    }

    private void RandomizeTPBorders()
    {
        int max = 21;
        if (FF13Flags.Stats.RandTPMax.Enabled)
        {
            max = RandomNum.RandInt(10, 40);
        }

        int[] newValues = new int[5];

        string type = FF13Flags.Stats.TPBorderType.SelectedValue == "Random Type" ? FF13Flags.Stats.TPBorderType.Values.Take(FF13Flags.Stats.TPBorderType.Values.Count - 1).Shuffle().First() : FF13Flags.Stats.TPBorderType.SelectedValue;

        if (type == "Equal")
        {
            for (int i = 0; i < 5; i++)
            {
                newValues[i] = max * 100 / 5 * (i + 1);
            }
        }
        else
        {
            List<int> vals = Enumerable.Range(1, max - 1).Shuffle().Take(5).OrderBy(i => i).ToList();
            vals[vals.Count - 1] = max;

            List<int> sizes = Enumerable.Range(0, 5).Select(i => i == 0 ? vals[i] : vals[i] - vals[i - 1]).ToList();
            switch (type)
            {
                case "Increasing":
                    sizes = sizes.OrderBy(i => i).ToList();
                    break;
                case "Decreasing":
                    sizes = sizes.OrderByDescending(i => i).ToList();
                    break;
                case "Random Borders":
                    sizes = sizes.Shuffle();
                    break;
            }

            int total = 0;
            for (int i = 0; i < 5; i++)
            {
                newValues[i] = (sizes[i] + total) * 100;
                total += sizes[i];
            }
        }

        for (int i = 0; i < 5; i++)
        {
            battleConsts[$"iTpBorder{i + 1}"].u16UintValue = (uint)newValues[i];
        }
    }

    public override Dictionary<string, HTMLPage> GetDocumentation()
    {
        Dictionary<string, HTMLPage> pages = base.GetDocumentation();
        HTMLPage page = new("Encounters", "template/documentation.html");

        Dictionary<string, List<string>> formattedOrig = btscsOrig.ToDictionary(k => k.Key, k => k.Value.Values.Where(e => !e.sEntryBtChSpec.StartsWith("pc")).Select(e => enemyData.ContainsKey(e.sEntryBtChSpec) ? enemyData[e.sEntryBtChSpec].Name : e.sEntryBtChSpec + " (???)").GroupBy(e => e).Select(g => $"{g.Key} x {g.Count()}").ToList());

        page.HTMLElements.Add(new Table("Encounters", (new string[] { "ID", "Region / Name (If known)", "New Enemies", "Old Enemies" }).ToList(), (new int[] { 5, 15, 40, 40 }).ToList(), btscs.Keys.OrderBy(b => b).Select(b =>
        {
            List<string> names = btscs[b].Values.Where(e => !e.sEntryBtChSpec.StartsWith("pc")).Select(e => enemyData.ContainsKey(e.sEntryBtChSpec) ? enemyData[e.sEntryBtChSpec].Name : e.sEntryBtChSpec + " (???)").GroupBy(e => e).Select(g => $"{g.Key} x {g.Count()}").ToList();
            List<string> oldNames = formattedOrig[b];
            string region = battleData[b].Location + " - " + battleData[b].Name;
            return new string[] { b, region, string.Join(", ", names), string.Join(", ", oldNames) }.ToList();
        }).ToList()));

        pages.Add("encounters", page);
        return pages;
    }

    private void SaveEncounters(string directory)
    {
        bool shuffleEnemies = FF13Flags.Enemies.EnemiesFlag.FlagEnabled;
        string[] files = Directory.GetFiles(directory, "btsc*.wdb");
        int count = 0;
        Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = 8 }, path =>
        {
            int completed = Interlocked.Increment(ref count);
            RandoUI.SetUIProgressDeterminate($"Saving Encounter... ({completed} of {files.Length})", completed, files.Length);
            string sceneId = Path.GetFileNameWithoutExtension(path);
            bool shuffled = btscs.TryGetValue(sceneId, out DataStoreWDB<DataStoreBtSc> encounter) && shuffleEnemies;
            // Scripted fights can be absent from the enemy shuffle list.
            if (encounter == null)
            {
                if (!int.TryParse(sceneId.AsSpan(4), out int sceneNumber) || sceneNumber is < 1000 or >= 15000)
                {
                    return;
                }

                encounter = new() { AlignStringTable = true, ID = sceneId };
                encounter.Load(path);
            }

            if (AddMissingPartySlots(encounter) || shuffled)
            {
                encounter.Save(path);
            }
        });
    }

    public static bool AddMissingPartySlots(DataStoreWDB<DataStoreBtSc> encounter)
    {
        List<DataStoreBtSc> party = encounter.Values.Where(entry => entry.iKind == 0).ToList();
        if (party.Count is 0 or >= 3)
        {
            return false;
        }

        // The slot is stored in the row. A solo encounter can use the name pc1 for slot zero.
        Queue<string> rowNames = new(new[] { "pc0", "pc1", "pc2" }.Except(encounter.Keys));
        Queue<string> entryNames = new(new[] { "pc_entry", "pc_entry1", "pc_entry2" }.Except(party.Select(entry => entry.sEntryName)));
        float back = party.Min(entry => entry.fPosZ);
        float left = party.Min(entry => entry.fPosX);
        float right = party.Max(entry => entry.fPosX);
        for (uint slot = 0; slot < 3; slot++)
        {
            if (party.Any(entry => entry.iPartySlot == slot))
            {
                continue;
            }

            DataStoreBtSc added = encounter.Copy(party[0].ID, rowNames.Dequeue());
            added.sEntryName = entryNames.Dequeue();
            added.iPartySlot = slot;
            added.iEntryFlag2 = 0;
            if (party.Count == 1)
            {
                added.fPosX = left + (slot == 2 ? -1.5f : 1.5f);
                added.fPosZ = back - 1;
            }
            else if (left < 0 && right > 0)
            {
                added.fPosX = 0;
                added.fPosZ = back - 1;
            }
            else
            {
                added.fPosX = left < 0 ? -left : -right;
                added.fPosZ = back;
            }
        }

        return true;
    }

    public override void Save()
    {
        RandoUI.SetUIProgressDeterminate("Saving Battle Data...", 0, 100);
        btscene.SaveWDB(Generator, @"\db\resident\bt_scene.wdb");

        battleConsts.SaveWDB(Generator, @"\db\resident\bt_constants.wdb");

        RandoUI.SetUIProgressDeterminate("Saving Battle Data...", 10, 100);

        if (FF13Flags.Enemies.EnemiesFlag.FlagEnabled)
        {
            scripts.SaveWDB(Generator, ScriptPath);
        }

        SaveEncounters(Generator.DataOutFolder + @"\btscene\wdb\_btsc_wdb.bin");

        RandoUI.SetUIProgressDeterminate("Saving Battle Data...", 90, 100);
        Nova.RepackWPD(Generator.DataOutFolder + @"\btscene\wdb\btsc_wdb.bin", SetupData.Paths["Nova"]);

        string layoutPath = Path.Combine(Generator.DataOutFolder, LindblumPath);
        Directory.CreateDirectory(Path.GetDirectoryName(layoutPath));
        File.WriteAllBytes(layoutPath, lindblum.Data);
    }
}
