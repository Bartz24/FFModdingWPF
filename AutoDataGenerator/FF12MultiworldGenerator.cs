using Bartz24.Data;
using Bartz24.RandoWPF;
using FF12Rando;

namespace AutoDataGenerator;
internal class FF12MultiworldGenerator : BaseMultiworldGenerator
{
    TreasureRando TreasureRando { get; }
    EquipRando EquipRando { get; }
    PartyRando PartyRando { get; }
    ShopRando ShopRando { get; }

    Dictionary<ItemLocation, string> locations = new();

    public FF12MultiworldGenerator(string inputDir, string outputDir) : base(outputDir)
    {
        SetupData.Paths["12"] = "G:\\SteamLibrary\\steamapps\\common\\FINAL FANTASY XII THE ZODIAC AGE\\x64\\FFXII_TZA.exe";
        DataExtensions.Mode = ByteMode.LittleEndian;
        FF12Flags.Init();
        var seedGenerator = new FF12SeedGenerator();
        TreasureRando = seedGenerator.Get<TreasureRando>();
        EquipRando = seedGenerator.Get<EquipRando>();
        PartyRando = seedGenerator.Get<PartyRando>();
        ShopRando = seedGenerator.Get<ShopRando>();

        // Set working directory to the input directory
        Directory.SetCurrentDirectory(inputDir);

        // Enable starting inv flag
        FF12Flags.Items.KeyStartingInv.Enabled = true;
        PartyRando.Load();
        EquipRando.Load();
        TreasureRando.Load();
        ShopRando.Load();
    }

    protected override void GenerateItemsScript()
    {
        // Auto generate the Items.py script
        string script =
            "from typing import Dict, NamedTuple, Optional\n" +
            "from BaseClasses import Item, ItemClassification\n" +
            "\n" +
            "\n" +
            "class FF12OpenWorldItem(Item):\n" +
            "    game: str = \"Final Fantasy 12 Open World\"\n" +
            "\n" +
            "\n" +
            "class FF12OpenWorldItemData(NamedTuple):\n" +
            "    code: Optional[int] = None\n" +
            "    classification: ItemClassification = ItemClassification.filler\n" +
            "    category: str = \"\"\n" +
            "    weight: int = 0\n" +
            "    amount: int = 1\n" +
            "    duplicateAmount: int = 1\n" +
            "    traits: list = []\n" +
            "\n" +
            "\n" +
            "item_data_table: Dict[str, FF12OpenWorldItemData] = {\n";

        EquipRando.itemData.Values.ForEach(i =>
        {
            if (!i.Traits.Contains("Ignore") || i.Traits.Contains("APExport"))
            {
                string type = "filler";
                int weight = 0;
                int duplicates = 1;
                if ((i.Category == "Key" || i.Category == "Esper" || i.Category == "Board") && !i.Traits.Contains("Trophy"))
                {
                    type = "progression";
                    int count = TreasureRando.ItemLocations.Values.Where(l => l.GetItem(true) != null && l.GetItem(true)?.Item == i.ID).Count();
                    // Allow duplicates except for writ of transit
                    if (count > 1 && i.IntID != 0x8070)
                    {
                        duplicates = count;
                        type = "progression_skip_balancing";
                    }
                }
                else if (i.Category == "Ability")
                {
                    type = "useful";
                }
                else if (i.Category == "Loot")
                {
                    weight = 10;
                }
                else if (i.Traits.Contains("Trophy"))
                {
                    // The Phon Coast turn-ins gate on HasTraitRule("Trophy", N), so the trophies have
                    // to be progression to be counted. As filler they were never placed as progression
                    // and, with no weight, never picked as filler either, leaving those checks
                    // unreachable. Shelled Trophy carries no Trophy trait and is handled by the Key
                    // branch above, matching the rules that require it on its own.
                    type = "progression";
                    weight = 0;
                }
                else
                {
                    // Weight is a value based on rank using exponential decay from 200 to 10
                    // Rank goes up to 10 using this formula
                    // Weapons and armor are weighted lower for ranks 0-3
                    weight = i.Rank > 10 ? 1 :
                    i.Rank <= 3 && (i.Category == "Weapon" || i.Category == "Armor") ? 5 :
                    (int)Math.Ceiling(20 * Math.Pow(0.7, i.Rank) * 10);

                    if (i.Category == "Item")
                    {
                        weight *= 2;
                    }
                }

                script = AddItemToItemsScript(script, i.Name, i.IntID + 1, type, i.Category, weight, 1, duplicates, i.Traits);
            }
        });

        int[] gilAmounts = new[] { 1, 500, 1000, 5000, 10000, 25000 };
        int[] gilWeights = new[] { 250, 900, 1150, 800, 500, 200 };
        for (int i = 0; i < gilAmounts.Length; i++)
        {
            script = AddItemToItemsScript(script, $"{gilAmounts[i]} Gil", 0x18000 + i + 1, "filler", "Gil", gilWeights[i], gilAmounts[i], 0, new List<string>());
        }

        script += "}\n";

        script += "\n" +
            "item_table = {name: data.code for name, data in item_data_table.items()}\n" +
            "inv_item_table = {data.code: name for name, data in item_data_table.items()}\n" +
            "\n" +
            "filler_items = [name for name, data in item_data_table.items()\n" +
            "                if data.classification == ItemClassification.filler and data.weight > 0]\n" +
            "filler_weights = [item_data_table[name].weight for name in filler_items]\n";

        File.WriteAllText(Path.Combine(OutputDir, "Items.py"), script);
    }

    private static string AddItemToItemsScript(string script, string name, int id, string type, string category, int weight, int amount, int duplicates, List<string> traits)
    {
        script +=
            $"    \"{name}\": FF12OpenWorldItemData(\n" +
            $"        code={id},\n" +
            $"        classification=ItemClassification.{type},\n" +
            $"        category=\"{category}\"";
        if (weight > 0)
        {
            script += $",\n" +
                $"        weight={weight}";
        }


        if (amount != 1)
        {
            script += $",\n" +
                $"        amount={amount}";
        }

        if (duplicates != 1)
        {
            script += $",\n" +
                $"        duplicateAmount={duplicates}";
        }

        if (traits != null && traits.Count > 0)
        {
            string traitList = string.Join(", ", traits.Select(t => $"\"{t}\""));
            script += $",\n" +
                $"        traits=[{traitList}]";
        }

        script += "\n    ),\n";
        return script;
    }

    protected override void GenerateLocationsScript()
    {
        string script =
            "from typing import Dict, NamedTuple, Optional\n" +
            "from BaseClasses import Location, LocationProgressType\n" +
            "\n" +
            "\n" +
            "class FF12OpenWorldLocation(Location):\n" +
            "    game: str = \"Final Fantasy 12 Open World\"\n" +
            "\n" +
            "\n" +
            "class FF12OpenWorldLocationData(NamedTuple):\n" +
            "    region: str\n" +
            "    type: str\n" +
            "    str_id: str\n" +
            "    address: Optional[int] = None\n" +
            "    classification: LocationProgressType = LocationProgressType.DEFAULT\n" +
            "    secondary_index: int = 0\n" +
            "    difficulty: int = 0" +
            "\n" +
            "\n" +
            "location_data_table: Dict[str, FF12OpenWorldLocationData] = {\n";

        locations.Clear();

        // Reuse the addresses of the last generated file so adding or removing a location does not
        // shift everything after it onto a different address.
        FF12LocationIDMapper idMapper = new();
        idMapper.LoadAPScript(Path.Combine(OutputDir, "Locations.py"));

        TreasureRando.ItemLocations.Values
            .Where(l => (!l.Traits.Contains("Missable") || l is not TreasureLocation) && l is not FakeLocation)
            .ToList()
            .ForEach(l =>
            {
                string classification = l.Traits.Contains("Missable") ? "EXCLUDED" : "DEFAULT";
                string regionName = l.Areas != null && l.Areas.Count > 0 ? l.Areas[0] : "Initial";

                string name;
                switch (l)
                {
                    case RewardLocation r:
                        name = $"{r.Name} ({r.Index + 1})";
                        script = AddLocationToLocationsScript(script, name, regionName, idMapper.GetAPCode($"{r.IntID.ToString("X4")}|{r.Index}"), classification, "reward", r.IntID.ToString("X4"), r.Index, l.BaseDifficulty);
                        break;
                    case TreasureLocation t:
                        name = $"{t.Name} {t.Index + 1}";
                        script = AddLocationToLocationsScript(script, name, regionName, idMapper.GetAPCode($"{t.MapID}|{t.Index}"), classification, "treasure", t.MapID, t.Index, l.BaseDifficulty);
                        break;
                    case StartingInvLocation s:
                        name = $"{s.Name} ({s.Index + 1})";
                        script = AddLocationToLocationsScript(script, name, regionName, idMapper.GetAPCode($"{s.IntID}|{s.Index}"), classification, "inventory", s.IntID.ToString(), s.Index, l.BaseDifficulty);
                        break;
                    default:
                        throw new Exception("Unknown location type");
                }

                locations.Add(l, name);
            });

        script += "}\n";

        script += "\nlocation_table = {location_name: location_data.address for location_name, location_data in location_data_table.items()}";

        File.WriteAllText(Path.Combine(OutputDir, "Locations.py"), script);
    }

    private string AddLocationToLocationsScript(string script, string name, string region, int id, string classification, string type, string strId, int index, int difficulty)
    {
        // Map ID and secondary index are optional
        script +=
            $"    \"{name}\": FF12OpenWorldLocationData(\n" +
            $"        region=\"{region}\",\n" +
            $"        address={id},\n" +
            $"        classification=LocationProgressType.{classification},\n" +
            $"        type=\"{type}\"";
        if (!string.IsNullOrEmpty(strId))
        {
            script += $",\n" +
                $"        str_id=\"{strId}\"";
        }

        if (index > 0)
        {
            script += $",\n" +
                $"        secondary_index={index}";
        }

        if (difficulty > 0)
        {
            script += $",\n" +
                $"        difficulty={difficulty}";
        }

        script += "\n    ),\n";
        return script;
    }

    protected override void GenerateEventsScript()
    {
        string script =
            "from typing import Dict, NamedTuple\n" +
            "\n" +
            "\n" +
            "class FF12OpenWorldEventData(NamedTuple):\n" +
            "    region: str\n" +
            "    item: str\n" +
            "    difficulty: int = 0\n" +
            "\n" +
            "\n" +
            "event_data_table: Dict[str, FF12OpenWorldEventData] = {\n";

        Dictionary<string, int> usedNames = new();
        TreasureRando.ItemLocations.Values.Where(l => l is FakeLocation).ForEach(l =>
        {
            FakeLocation fake = (FakeLocation)l;
            if (usedNames.ContainsKey(fake.Name))
            {
                usedNames[fake.Name]++;
            }
            else
            {
                usedNames.Add(fake.Name, 1);
            }
            string newName = $"{fake.Name} Event ({usedNames[fake.Name]})";
            string regionName = l.Areas != null && l.Areas.Count > 0 ? l.Areas[0] : "Initial";

            script += $"    \"{newName}\": FF12OpenWorldEventData(\n" +
                      $"        region=\"{regionName}\",\n" +
                      $"        item=\"{fake.FakeItem}\",\n" +
                      $"        difficulty={l.BaseDifficulty}\n" +
                      $"    ),\n";

            locations.Add(l, newName);
        });

        script += "}\n";
        File.WriteAllText(Path.Combine(OutputDir, "Events.py"), script);
    }

    protected override void GenerateRulesScript()
    {
        string gameName = "Final Fantasy 12 Open World";
        RuleModuleData data = CreateRuleModuleData();

        locations.Keys.ForEach(l => AddLocationRule(data, gameName, l, locations[l], TreasureRando.GetItemName));
        AddEntranceRules(data, gameName, TreasureRando.AreaGraph, TreasureRando.GetItemName);

        // Trial 100 needs elixirs, which only one clan shop sells per seed. The world picks that shop
        // and adds its rule to the trial 100 rewards, so every candidate's rule is written out.
        List<ShopData> elixirShops = TreasureRando.GetElixirShopCandidates().OrderBy(s => s.ID).ToList();
        elixirShops.ForEach(s =>
        {
            AddRequirementPreambles(data.PreambleParts, s.Requirements, gameName);
            AddUniqueRule(data.Rules, s.Requirements.GetArchipelagoRule(TreasureRando.GetItemName));
        });

        string script = BuildRulesModule(data, "rule_data_table", false, (sb, _) =>
        {
            sb.Append("\nentrance_rule_difficulty_table: Dict[Tuple[str, str], int] = {\n");
            TreasureRando.AreaGraph.Connections.ForEach(c =>
            {
                FF12AreaConnection conn = (FF12AreaConnection)c;
                sb.Append($"    (\"{conn.FromAreaName}\", \"{conn.ToAreaName}\"): {conn.BaseDifficulty},\n");
            });
            sb.Append("}\n");

            sb.Append("\nelixir_shop_rule_table: Dict[int, Rule[Any]] = {\n");
            elixirShops.ForEach(s =>
            {
                int index = data.Rules.IndexOf(s.Requirements.GetArchipelagoRule(TreasureRando.GetItemName));
                sb.Append($"    {s.ID}: rule_data_list[{index}],  # {s.Name}\n");
            });
            sb.Append("}\n");
        });

        File.WriteAllText(Path.Combine(OutputDir, "Rules.py"), script);
    }
    protected override void GenerateRegionsScript()
    {
        File.WriteAllText(
            Path.Combine(OutputDir, "Regions.py"),
            BuildRegionScript("FF12OpenWorldRegionData", "FF12OpenWorldRegion", "Final Fantasy 12 Open World", TreasureRando.AreaGraph));
    }
}
