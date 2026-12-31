using Bartz24.Data;
using Bartz24.Docs;
using Bartz24.FF13;
using Bartz24.RandoWPF;
using Bartz24.RandoWPF.Data.Areas;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public partial class TreasureRando : Randomizer
{
    public DataStoreWDB<DataStoreTreasurebox> treasuresOrig = new();
    public DataStoreWDB<DataStoreTreasurebox> treasures = new();
    private readonly Dictionary<string, HintData> hintData = new();

    public Dictionary<string, FF13ItemLocation> ItemLocations = new();
    private readonly Dictionary<string, List<string>> hintsMain = new();

    public FF13ItemPlacer ItemPlacer { get; set; }
    public AreaGraph AreaGraph { get; set; }

    static TreasureRando()
    {
        ItemReq.RegisterMapping("HP", args => new HPItemReq(int.Parse(args[0]), int.Parse(args[1])));
        ItemReq.RegisterMapping("ABILITY", args => new AbilityItemReq(args[0], int.Parse(args[1])));
        ItemReq.RegisterMapping("ABILITYTRAIT", args => new AbilityTraitItemReq(args[0], int.Parse(args[1])));
        ItemReq.RegisterMapping("PARTY", PartyItemReq.FromArguments);
        ItemReq.RegisterMapping("SUMMON", SummonItemReq.FromArguments);
        ItemReq.RegisterMapping("SHOP", args => new ShopItemReq(args[0]));
        ItemReq.RegisterMapping("WRATH", _ => FF13Flags.Items.NarthexRequirement == 0
            ? ItemReq.TRUE
            : ItemReq.Item("key_wrath", FF13Flags.Items.NarthexRequirement));
    }

    public TreasureRando(SeedGenerator randomizers) : base(randomizers) { }

    public override void Load()
    {
        RandoUI.SetUIProgressIndeterminate("Loading Treasure Data...");
        treasuresOrig.LoadWDB(Generator, "13", @"\db\resident\treasurebox.wdb");
        treasures.LoadWDB(Generator, "13", @"\db\resident\treasurebox.wdb");

        ItemLocations.Clear();

        FileHelpers.ReadCSVFile(@"data\treasures.csv", row =>
        {
            TreasureData t = new(Generator, row);
            if (Generator is FF13ManualSeedGenerator && t.Traits.Contains("Starter"))
            {
                return;
            }
            ItemLocations.Add(t.ID, t);
        }, FileHelpers.CSVFileHeader.HasHeader);

        FileHelpers.ReadCSVFile(@"data\battledrops.csv", row =>
        {
            BattleDropData b = new(Generator, row);
            ItemLocations.Add(b.ID, b);
        }, FileHelpers.CSVFileHeader.HasHeader);

        FileHelpers.ReadCSVFile(@"data\enemydrops.csv", row =>
        {
            EnemyDropData e = new(Generator, row);
            ItemLocations.Add(e.ID, e);
        }, FileHelpers.CSVFileHeader.HasHeader);

        FileHelpers.ReadCSVFile(@"data\fakeChecks.csv", row =>
        {
            FF13EventLocation progressionEvent = new(Generator, row);
            ItemLocations.Add(progressionEvent.ID, progressionEvent);
        }, FileHelpers.CSVFileHeader.HasHeader);

        hintData.Clear();

        string[] chars = { "lig", "fan", "hop", "saz", "sno", "van" };
        string[] roles = { "com", "rav", "sen", "syn", "sab", "med" };
        int[] hp = { 200, 390, 170, 220, 350, 350 };
        int[] str = { 15, 28, 8, 12, 17, 23 };
        int[] mag = { 15, 22, 20, 12, 7, 35 };

        foreach (string c in chars)
        {
            foreach (string r in roles)
            {
                AddTreasure($"z_ran_{c}_{r}", $"rol_{c}_{r}", 1);
            }

            AddTreasure($"z_ini_{c}_hp", "", hp[chars.ToList().IndexOf(c)]);
            AddTreasure($"z_ini_{c}_str", "", str[chars.ToList().IndexOf(c)]);
            AddTreasure($"z_ini_{c}_mag", "", mag[chars.ToList().IndexOf(c)]);
            AddTreasure($"z_ini_{c}_wea", $"wea_{c}_001", 1);
        }

        AddTreasure("z_ini_cp", "", FF13Flags.Stats.InitCP.FlagEnabled ? FF13Flags.Stats.InitCPAmount.Value : 0);
        AddTreasure("z_ini_potion", "it_potion", 5);
        AddTreasure("z_ini_gil", "", 200);
        AddTreasure("z_ini_shop", "key_shop_00", 1);

        AddTreasure("z_ran_stg_03", "cry_stage", 1);
        AddTreasure("z_ran_stg_04", "cry_stage", 1);
        AddTreasure("z_ran_stg_05", "cry_stage", 1);
        AddTreasure("z_ran_stg_06", "cry_stage", 1);
        AddTreasure("z_ran_stg_07", "cry_stage", 1);
        AddTreasure("z_ran_stg_09", "cry_stage", 1);
        AddTreasure("z_ran_stg_10", "cry_stage", 1);
        AddTreasure("z_ran_stg_11", "cry_stage", 1);
        AddTreasure("z_ran_stg_13", "cry_stage", 1);

        AddTreasure("z_shp_03_06", "key_shop_06", 1);
        AddTreasure("z_shp_04_06", "key_shop_06", 1);
        AddTreasure("z_shp_05_00", "key_shop_00", 1);
        AddTreasure("z_shp_05_06", "key_shop_06", 1);
        AddTreasure("z_shp_06_02", "key_shop_02", 1);
        AddTreasure("z_shp_06_07", "key_shop_07", 1);
        AddTreasure("z_shp_07_00", "key_shop_00", 1);
        AddTreasure("z_shp_07_06", "key_shop_06", 1);
        AddTreasure("z_shp_07_12", "key_shop_12", 1);
        AddTreasure("z_shp_08_07", "key_shop_07", 1);
        AddTreasure("z_shp_08_10", "key_shop_10", 1);
        AddTreasure("z_shp_09_00", "key_shop_00", 1);
        AddTreasure("z_shp_09_06", "key_shop_06", 1);
        AddTreasure("z_shp_09_12", "key_shop_12", 1);
        AddTreasure("z_shp_10_00", "key_shop_00", 1);
        AddTreasure("z_shp_10_03", "key_shop_03", 1);
        AddTreasure("z_shp_10_06", "key_shop_06", 1);
        AddTreasure("z_shp_10_07", "key_shop_07", 1);
        AddTreasure("z_shp_10_10", "key_shop_10", 1);
        AddTreasure("z_shp_10_11", "key_shop_11", 1);
        AddTreasure("z_shp_11_00", "key_shop_00", 1);
        AddTreasure("z_shp_11_06", "key_shop_06", 1);
        AddTreasure("z_shp_11_07", "key_shop_07", 1);
        AddTreasure("z_shp_11_08", "key_shop_08", 1);
        AddTreasure("z_shp_11_10", "key_shop_10", 1);
        AddTreasure("z_shp_11_11", "key_shop_11", 1);
        AddTreasure("z_shp_11_02b", "key_shop_02", 1);
        AddTreasure("z_shp_11_03b", "key_shop_03", 1);
        AddTreasure("z_shp_11_06b", "key_shop_06", 1);
        AddTreasure("z_shp_11_12b", "key_shop_12", 1);
        AddTreasure("z_shp_12_03", "key_shop_03", 1);
        AddTreasure("z_shp_12_06", "key_shop_06", 1);
        AddTreasure("z_shp_13_03", "key_shop_03", 1);

        if (Generator is not FF13ManualSeedGenerator)
        {
            InitializePartyItems();
            InitializeChapterItems();
            InitializeWrathItems();
            foreach (FF13ItemLocation source in ItemLocations.Values.Where(location => location.Traits.Contains("MissionRank")))
            {
                source.SetSourceItem("key_mis_rank", 1);
            }

            ItemLocations["tre_ms_k002_01"].SetSourceItem("key_pal_namva", 1);
            ItemLocations["tre_ms_k003_01"].SetSourceItem("key_pal_haerii", 1);
            ItemLocations["tre_ms_n009_01"].SetSourceItem("key_pal_fault", 1);
        }

        AreaGraph = new(Generator);
        AreaGraph.ReadFromCSVs(@"data\areas.csv", @"data\areaConnections.csv");
        AreaGraph.VerifyIntegrity();
    }

    private void InitializeWrathItems()
    {
        List<FF13ItemLocation> sources = ItemLocations.Values.Where(location => location.Traits.Contains("Wrath")).ToList();
        if (sources.Count != FF13Flags.Items.WrathCount)
        {
            throw new InvalidOperationException($"Expected {FF13Flags.Items.WrathCount} Wrath of Ragnarok sources in treasures.csv.");
        }

        foreach (FF13ItemLocation source in sources)
        {
            source.SetSourceItem("key_wrath", 1);
        }

        AddTreasure("z_cfg_wrath", "key_wrath", FF13Flags.Items.NarthexRequirement);
    }

    private void InitializeChapterItems()
    {
        List<ItemData> keys = Generator.Get<EquipRando>().itemData.Values.Where(item => item.Traits.Contains("Chapter")).OrderBy(item => item.ID, StringComparer.Ordinal).ToList();
        List<FF13ItemLocation> sources = ItemLocations.Values.Where(location => location.Traits.Contains("Chapter")).ToList();
        if (sources.Count != keys.Count || sources.Count == 0 || sources[0].ID != "z_ini_chapter")
        {
            throw new InvalidOperationException("Each chapter unlock needs one source in treasures.csv, starting with z_ini_chapter.");
        }

        // The unshuffled layout follows CSV order. The starting check participates in normal placement.
        AddTreasure(sources[0].ID, keys[0].ID, 1);
        for (int sourceIndex = 1; sourceIndex < sources.Count; sourceIndex++)
        {
            sources[sourceIndex].SetSourceItem(keys[sourceIndex].ID, 1);
        }
    }

    private void InitializePartyItems()
    {
        List<ItemData> members = Generator.Get<EquipRando>().itemData.Values.Where(item => item.Traits.Contains("Party")).ToList();
        List<FF13ItemLocation> sources = ItemLocations.Values.Where(location => location.Traits.Contains("Party")).ToList();
        if (sources.Count != members.Count || sources.Count(location => location.Traits.Contains("Starter")) != 1)
        {
            throw new InvalidOperationException("Each recruit needs one source in treasures.csv, including exactly one starter.");
        }

        Xoshiro256StarStarRandom random = new(RandomNum.GetIntSeed(SetupData.Seed));
        foreach (FF13ItemLocation source in sources)
        {
            int memberIndex = random.Next(members.Count);
            string itemId = members[memberIndex].ID;
            members.RemoveAt(memberIndex);
            if (source.Traits.Contains("Starter"))
            {
                AddTreasure(source.ID, itemId, 1);
            }
            else
            {
                treasuresOrig[source.ID].sItemResourceId = itemId;
                treasuresOrig[source.ID].iItemCount = 1;
                treasures[source.ID].sItemResourceId = itemId;
                treasures[source.ID].iItemCount = 1;
            }
        }
    }

    public void AddTreasure(string newName, string item, int count)
    {
        AddTreasure(treasuresOrig, newName, item, count);
        AddTreasure(treasures, newName, item, count);
    }

    private void AddTreasure(DataStoreWDB<DataStoreTreasurebox> database, string newName, string item, int count)
    {
        database.Copy(database.Keys[0], newName);
        database[newName].sItemResourceId = item;
        database[newName].iItemCount = (uint)count;
    }

    public override void PostLoad()
    {
        BattleRando battleRando = Generator.Get<BattleRando>();
        EnemyRando enemyRando = Generator.Get<EnemyRando>();
        foreach (BattleDropData battleDrop in ItemLocations.Values.OfType<BattleDropData>())
        {
            battleDrop.MoveToTreasure(this, battleRando.btscene[battleDrop.ID]);
        }

        foreach (EnemyDropData enemyDrop in ItemLocations.Values.OfType<EnemyDropData>())
        {
            enemyDrop.MoveToTreasure(this, enemyRando.btCharaSpec);
        }

        if (Generator is FF13ManualSeedGenerator)
        {
            return;
        }

        RandoUI.SetUIProgressDeterminate("Randomizing Treasure Data...", 70, 100);
        ShuffleRoleItems();
        ShuffleShopKeys();
    }

    private void ShuffleRoleItems()
    {
        if (!FF13Flags.Items.ShuffleRoles.FlagEnabled)
        {
            return;
        }

        FF13Flags.Items.ShuffleRoles.SetRand();
        string[] roles = { "com", "rav", "sen", "syn", "sab", "med" };
        foreach (string character in new[] { "lig", "fan", "hop", "saz", "sno", "van" })
        {
            string firstRole = character == "saz" ? "rav" : RandomNum.SelectRandomWeighted(new List<string>() { "com", "rav" }, _ => 1);
            List<string> remainingRoles = roles.Where(role => role != firstRole).Shuffle();
            List<FF13ItemLocation> roleLocations = ItemLocations.Values
                .Where(location => location.ID.StartsWith($"z_ran_{character}_")).ToList();
            roleLocations.Single(location => location.Traits.Contains("Same")).SetSourceItem($"rol_{character}_{firstRole}", 1);
            int roleIndex = 0;
            foreach (FF13ItemLocation location in roleLocations.Where(location => !location.Traits.Contains("Same")))
            {
                location.SetSourceItem($"rol_{character}_{remainingRoles[roleIndex]}", 1);
                roleIndex++;
            }
        }

        RandomNum.ClearRand();
    }

    private void ShuffleShopKeys()
    {
        if (!FF13Flags.Items.ShuffleShops.FlagEnabled)
        {
            return;
        }

        FF13Flags.Items.ShuffleShops.SetRand();
        ItemLocations.Values.Where(location => IsShop(location.ID, false)).ToList().Shuffle((first, second) =>
        {
            string firstKey = first.GetItem(false).Value.Item;
            first.SetSourceItem(second.GetItem(false).Value.Item, 1);
            second.SetSourceItem(firstKey, 1);
        });
        RandomNum.ClearRand();
    }

    public override void Randomize()
    {
        RandoUI.SetUIProgressIndeterminate("Randomizing Treasure Data...");
        if (FF13Flags.Items.Treasures.FlagEnabled)
        {
            FF13Flags.Items.Treasures.SetRand();
            RandomizeWeapons();
            RandomNum.ClearRand();
        }

        FF13ItemPlacer placer = new(Generator, AreaGraph);
        ResolveRequirements(placer);
        if (FF13Flags.Items.Treasures.FlagEnabled)
        {
            FF13Flags.Items.Treasures.SetRand();
            ItemPlacer = placer;
            ItemPlacer.Replacements = ItemLocations.Values.ToOrderedSet();
            ItemPlacer.PossibleLocations = ItemLocations.Values.ToOrderedSet();
            ItemPlacer.PlaceItems();
            ItemPlacer.ApplyToGameData();
            RandomNum.ClearRand();
        }
    }

    private void ResolveRequirements(FF13ItemPlacer placer)
    {
        List<FF13ItemReq> requirements = AreaGraph.Connections.Select(connection => connection.Requirements)
            .Concat(ItemLocations.Values.Select(location => location.Requirements))
            .SelectMany(FF13ItemReq.FindRequirements<FF13ItemReq>).ToList();
        requirements.ForEach(requirement => requirement.Resolve(Generator));

        bool canRerollRoles = FF13Flags.Items.ShuffleRoles.FlagEnabled
            && (!FF13Flags.Items.Treasures.FlagEnabled || !FF13Flags.Items.KeyRoles.Enabled || !FF13Flags.Items.KeyInitRoles.Enabled);
        bool canRerollShops = FF13Flags.Items.ShuffleShops.FlagEnabled || FF13Flags.Items.ShopContents.FlagEnabled;
        for (int attempt = 0; !CanReachCombatRequirements(placer); attempt++)
        {
            if (attempt >= 100 || (!canRerollRoles && !canRerollShops))
            {
                throw new RandoException("The available roles, weapons and shop tiers cannot meet the combat requirements. Try another seed or allow more key items to move.", "Unreachable combat requirement");
            }

            if (canRerollRoles)
            {
                ShuffleRoleItems();
            }

            if (canRerollShops)
            {
                ShuffleShopKeys();
                Generator.Get<ShopRando>().Randomize();
                foreach (ShopItemReq requirement in requirements.OfType<ShopItemReq>())
                {
                    requirement.Resolve(Generator);
                }
            }
        }
    }

    private bool CanReachCombatRequirements(FF13ItemPlacer placer)
    {
        ProgressionState state = new();
        List<FF13ItemLocation> remaining = ItemLocations.Values.Where(location => !location.Traits.Contains("Missable")).ToList();
        int previousCount;
        do
        {
            previousCount = remaining.Count;
            state.AreasAccessible = AreaGraph.GetAllAccessibleAreas("Initial", state).Select(area => area.Name).ToHashSet();
            if (state.AreasAccessible.Count == AreaGraph.Areas.Count && !remaining.OfType<FF13EventLocation>().Any())
            {
                return true;
            }

            foreach (FF13ItemLocation location in remaining.ToList())
            {
                if ((!FF13Flags.Items.Treasures.FlagEnabled || placer.IsFixedLocation(location)) && !location.AreItemReqsMet(state))
                {
                    continue;
                }

                var (item, amount) = location.GetItem(true).Value;
                state.ItemsAvailable[item] = state.ItemsAvailable.GetValueOrDefault(item) + amount;
                state.LocationsCompleted.Add(location.ID);
                remaining.Remove(location);
            }
        } while (remaining.Count < previousCount);
        return false;
    }

    private void RandomizeWeapons()
    {
        EquipRando equipment = Generator.Get<EquipRando>();
        List<ItemData> weapons = equipment.itemData.Values.Where(item => item.Category == "Weapon").ToList();
        List<FF13ItemLocation> sources = ItemLocations.Values.Where(location =>
            equipment.itemData.TryGetValue(location.GetItem(true).Value.Item, out ItemData item) && item.Category == "Weapon").ToList();
        HashSet<string> used = new();
        int rankRange = FF13Flags.Items.ReplaceRank.Value;
        foreach (FF13ItemLocation source in sources.OrderByDescending(location => location.Traits.Contains("Same")))
        {
            ItemData original = equipment.itemData[source.GetItem(true).Value.Item];
            bool starting = source.Traits.Contains("Same");
            string weapon = original.ID;
            if (!starting || FF13Flags.Items.StartingEquip.FlagEnabled)
            {
                var candidates = weapons.Where(item => Math.Abs(item.Rank - original.Rank) <= rankRange &&
                    (!starting || item.ID.StartsWith(original.ID[..8], StringComparison.Ordinal))).ToList();
                weapon = RandomNum.SelectRandomOrDefault(candidates.Where(item => !used.Contains(item.ID)))?.ID ?? original.ID;
                source.SetSourceItem(weapon, 1);
            }
            used.Add(weapon);
        }
    }

    public bool IsImportantKeyItem(string location)
    {
        string itemId = ItemLocations[location].GetItem(true).Value.Item;
        return (Generator.Get<EquipRando>().itemData.TryGetValue(itemId, out ItemData item) && item.IsCustomKey)
            || IsInitRole(location) || IsOtherRole(location) || IsStage(location) || IsEidolon(location) || IsShop(location) || IsGysahlReins(location);
    }
    public bool IsInitRole(string t)
    {
        return ItemLocations[t].GetItem(true).Value.Item1.StartsWith("rol") && ItemLocations[t].Areas.Contains("Initial");
    }

    public bool IsOtherRole(string t)
    {
        return ItemLocations[t].GetItem(true).Value.Item1.StartsWith("rol") && !ItemLocations[t].Areas.Contains("Initial");
    }

    public bool IsStage(string t, bool orig = true)
    {
        return ItemLocations[t].GetItem(orig).Value.Item1 == "cry_stage";
    }

    public bool IsEidolon(string t, bool orig = true)
    {
        return ItemLocations[t].Traits.Contains("Eidolon");
    }
    public bool IsShop(string t, bool orig = true)
    {
        return ItemLocations[t].GetItem(orig).Value.Item1.StartsWith("key_shop") || ItemLocations[t].GetItem(orig).Value.Item1 == "key_ctool";
    }
    public bool IsGysahlReins(string t, bool orig = true)
    {
        return ItemLocations[t].GetItem(orig).Value.Item1 == "key_field_00";
    }

    private void SaveHints()
    {
    }

    public override void Save()
    {
        RandoUI.SetUIProgressIndeterminate("Saving Treasure Data...");
        SaveHints();
        treasures.SaveWDB(Generator, @"\db\resident\treasurebox.wdb");
    }

    public override Dictionary<string, HTMLPage> GetDocumentation()
    {
        Dictionary<string, HTMLPage> pages = base.GetDocumentation();
        HTMLPage page = new("Item Locations", "template/documentation.html");

        List<List<object>> rows = ItemLocations.Values
            .Where(location => location is not FF13EventLocation)
            .Select(CreateItemLocationRow).ToList();
        page.HTMLElements.Add(new Table("Item Locations", ["Name", "New Contents", "Sphere"], [45, 45, 10], rows, "itemlocations"));
        pages.Add("item_locations", page);
        return pages;
    }

    private List<object> CreateItemLocationRow(FF13ItemLocation location)
    {
        string locationName = $"{string.Join("/", location.Areas)} - {location.Name}";
        TableCellMultiple nameCell = new([]);
        nameCell.Elements.Add($"<div style=\"margin-right: auto\">{System.Net.WebUtility.HtmlEncode(locationName)}</div>");
        if (!string.IsNullOrEmpty(location.LocationImagePath))
        {
            nameCell.Elements.Add(new IconTooltip("common/images/map_white_48dp.svg", $"<img src='common/images/locations/{location.LocationImagePath}.jpg' height='200px'/>").ToString());
        }

        string requirements = location.Requirements.GetDisplay(GetItemName);
        if (requirements.StartsWith("(") && requirements.EndsWith(")"))
        {
            requirements = requirements[1..^1];
        }

        if (requirements != ItemReq.TRUE.GetDisplay())
        {
            nameCell.Elements.Add(new IconTooltip("common/images/lock_white_48dp.svg", "Requires: " + System.Net.WebUtility.HtmlEncode(requirements)).ToString());
        }

        var contents = location.GetItem(false).Value;
        string sphere = ItemPlacer?.SphereCalculator.Spheres.TryGetValue(location, out int sphereNumber) == true ? sphereNumber.ToString() : "N/A";
        return [nameCell, $"{GetItemName(contents.Item)} x {contents.Amount}", sphere];
    }

    private string GetItemName(string itemID)
    {
        if (ItemLocations.TryGetValue(itemID, out FF13ItemLocation location) && location is FF13EventLocation)
        {
            return location.Name;
        }

        EquipRando equipRando = Generator.Get<EquipRando>();
        TextRando textRando = Generator.Get<TextRando>();
        string name;
        if (itemID == "")
        {
            name = "Gil";
        }
        else
        {
            name = textRando.mainSysUS[equipRando.items[itemID].sItemNameStringId];
            if (name.Contains("{End}"))
            {
                name = name.Substring(0, name.IndexOf("{End}"));
            }
        }

        return name;
    }
}
