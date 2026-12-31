using Bartz24.RandoWPF;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace FF13Rando;

public class FF13Flags
{
    public enum FlagType
    {
        Debug = RandoFlags.FlagTypeDebug,
        All = RandoFlags.FlagTypeAll,
        Archipelago = RandoFlags.FlagTypeArchipelago,
        Stats,
        Equipment,
        Items,
        Enemies,
        Other
    }
    public class Stats
    {
        public static Flag RandCrystAbi, RandCrystStat, ShuffleCrystRole, RandInitStats, RandTPBorders, RunSpeedMult, ModifiedCPCosts, CPCostMult;
        public static ToggleFlagProperty RandCrystAbiAll, ShuffleCrystMisc, RandTPMax;
        public static ComboBoxFlagProperty TPBorderType, CPCostType;
        public static NumberFlagProperty RunSpeedMultValue, CPCostMultValue;
        public static Flag InitCP;
        public static NumberFlagProperty InitCPAmount;

        internal static void Init()
        {
            RandCrystAbi = new Flag(false)
            {
                Text = "Randomize Crystarium Abilities",
                FlagID = "RandCrystAbi",
                DescriptionFormat = "Randomizes the crystarium abilities in each role."
            }.Register(FlagType.Stats);

            RandCrystAbiAll = new ToggleFlagProperty(false)
            {
                Text = "Between All Roles",
                ID = "AbiAll",
                Description = "Crystarium abilities can appear for a different role."
            }.Register(RandCrystAbi);

            RandCrystStat = new Flag(false)
            {
                Text = "Randomize Crystarium Stats",
                FlagID = "RandCrystStat",
                DescriptionFormat = "Randomizes the crystarium HP, Strength, and Magic."
            }.Register(FlagType.Stats);

            ShuffleCrystMisc = new ToggleFlagProperty(false)
            {
                Text = "Shuffle Misc Crystarium Nodes",
                ID = "ShuffleCrystMisc",
                Description = "Randomizes the crystarium Accessory and ATB Level nodes. These nodes can replace stat nodes."
            }.Register(RandCrystStat);

            ShuffleCrystRole = new Flag(false)
            {
                Text = "Shuffle Crystarium Nodes Per Role",
                FlagID = "ShuffleCrystRole",
                DescriptionFormat = "Randomizes the order of the crystarium nodes in each role. Abilities may be out of order in terms of pre-required abilities."
            }.Register(FlagType.Stats);

            InitCP = new Flag(false)
            {
                Text = "Start with CP",
                FlagID = "InitCP",
                DescriptionFormat = "Each character starts with the selected amount of CP, including characters recruited later.",
                Aesthetic = true
            }.Register(FlagType.Stats);

            InitCPAmount = new NumberFlagProperty(500)
            {
                Text = "",
                ID = "InitCPAmt",
                Description = "",
                ValueText = "CP:",
                MinValue = 0,
                MaxValue = 10000,
                StepSize = 100
            }.Register(InitCP);

            ModifiedCPCosts = new Flag(false)
            {
                Text = "CP Cost Type",
                FlagID = "ModifyCPCosts",
                DescriptionFormat = "Modify the CP Costs. Vanilla is the default option if this is turned off. CP costs will always be adjusted to work with how roles are obtained."
            }.Register(FlagType.Stats);

            CPCostType = new ComboBoxFlagProperty("Vanilla-like")
            {
                Text = "",
                ID = "CPCostTypeVal",
                Description = "Types:\n" +
                "    Vanilla-like - CP costs will aim to match vanilla CP costs for primary and secondary roles.\n" +
                "    Lower Secondaries - CP costs will aim to match vanilla CP costs for primary but secondary costs will be lowered to primary costs.\n" +
                "    Rebalanced - CP costs will scale up per stage and will be the same across all characters.",
                Values = new string[] { "Vanilla-like", "Lower Secondaries", "Rebalanced" }.ToList()
            }.Register(ModifiedCPCosts);

            CPCostMult = new Flag(false)
            {
                Text = "CP Cost Multiplier",
                FlagID = "CPCostMult",
                DescriptionFormat = "CP Costs will be scaled by a percentage.\n" +
                "CP costs will have a minimum CP cost of 5."
            }.Register(FlagType.Stats);

            CPCostMultValue = new NumberFlagProperty(100)
            {
                Text = "",
                ID = "CPCostVal",
                Description = "",
                ValueText = "(%): ",
                MinValue = 0,
                MaxValue = 1000,
                StepSize = 10
            }.Register(CPCostMult);

            RandInitStats = new Flag(false)
            {
                Text = "Randomize Initial Stats",
                FlagID = "RandInitStats",
                DescriptionFormat = "Randomizes the initial HP, Strength, and Magic."
            }.Register(FlagType.Stats);

            RandTPBorders = new Flag(false)
            {
                Text = "Randomize TP Borders",
                FlagID = "RandTPBorder",
                DescriptionFormat = "Randomizes the borders where you get 1, 2, 3, 4, and 5 TP."
            }.Register(FlagType.Stats);

            RandTPMax = new ToggleFlagProperty(false)
            {
                Text = "Randomize Max TP Cost",
                ID = "RandTPMax",
                Description = "Randomizes the maximum needed to reach 5 TP."
            }.Register(RandTPBorders);

            TPBorderType = new ComboBoxFlagProperty("Equal")
            {
                Text = "TP Costs Type",
                ID = "TPBorderType",
                Description = "Determine how the TP borders are placed.\n\n" +
                "Types:\n" +
                "    Equal - All borders are equally spaced resulting in equal costs of each TP.\n" +
                "    Increasing - Each border is further away from the previous one like in the base game.\n" +
                "    Decreasing - Each border is closer to the previous one opposite of the base game.\n" +
                "    Random Borders - Each border is randomly placed.\n" +
                "    Random Type - One of the above types is randomly selected for the seed.",
                Values = new string[] { "Equal", "Increasing", "Decreasing", "Random Borders", "Random Type" }.ToList()
            }.Register(RandTPBorders);

            RunSpeedMult = new Flag(false)
            {
                Text = "Run Speed Multiplier",
                FlagID = "RunSpeedMult",
                DescriptionFormat = "Increases the run speed all the main party members by the percentage specified.\n" +
                "Hope's run speed will match the others."
            }.Register(FlagType.Stats);

            RunSpeedMultValue = new NumberFlagProperty(100)
            {
                Text = "",
                ID = "RunSpeedVal",
                Description = "",
                ValueText = "(%): ",
                MinValue = 100,
                MaxValue = 150,
                StepSize = 5
            }.Register(RunSpeedMult);
        }
    }

    public class Equip
    {
        public static Flag RandEquipPassives, RandEquipStats, RandEquipSynthGroup;
        public static ComboBoxFlagProperty EquipSamePassiveCategory;

        internal static void Init()
        {
            RandEquipStats = new Flag(false)
            {
                Text = "Randomize Weapon Stats",
                FlagID = "RandEqStat",
                DescriptionFormat = "Randomizes weapon strength and magic."
            }.Register(FlagType.Equipment);

            RandEquipPassives = new Flag(false)
            {
                Text = "Randomize Equipment Passives",
                FlagID = "RandEqPassive",
                DescriptionFormat = "Randomizes the passive abilities on weapons and accessories. The strength of numerical passives are based on the equipment's rank."
            }.Register(FlagType.Equipment);

            EquipSamePassiveCategory = new ComboBoxFlagProperty("Same Category Always")
            {
                Text = "Upgraded Equipment Behavior",
                ID = "EqPassiveUpg",
                Description = "Determines what happens to passives when upgrading weapons and accessories.\n\n" +
                "Same Category Always - Each upgrade will be the upgraded version of the same category. Caps at the highest tier of passive.\n" +
                "Switch Category At Cap (Acc. Only) - Each upgrade for accessories will be the upgraded version of the same category until reaching the highest tier of the passive. The next upgrade after will change to a random category. Weapons will follow the logic for 'Same Category Always'. This is the most vanilla-like option.\n" +
                "Switch Category At Cap (All) - Each upgrade will be the upgraded version of the same category until reaching the highest tier of the passive. The next upgrade after will change to a random category.\n" +
                "Random Always - Each upgrade is completely random and can change category.",
                Values = new string[] { "Same Category Always", "Switch Category At Cap (Acc. Only)", "Switch Category At Cap (All)", "Random Always" }.ToList()
            }.Register(RandEquipPassives);

            RandEquipSynthGroup = new Flag(false)
            {
                Text = "Randomize Equipment Synthesis Groups",
                FlagID = "RandEqSynth",
                DescriptionFormat = "Randomizes equipment synthesis groups. Does not modify the effects of synthesis groups themselves."
            }.Register(FlagType.Equipment);
        }
    }

    public class Items
    {
        public static Flag Treasures, ShuffleRoles, ShuffleShops, StartingEquip, ShopContents;
        public static ToggleFlagProperty KeyRoles, KeyInitRoles, KeyStages, KeyEidolith, KeyShops, KeyReins, KeyPlaceTreasure, KeyPlaceMissions, ReplaceAny, AnyShop, ShopContentOrder;
        public static ComboBoxFlagProperty KeyDepth;
        public static NumberFlagProperty ReplaceRank;
        public const int WrathCount = 13;
        public static Flag CustomizeNarthex;
        public static NumberFlagProperty WrathRequired;
        public static int NarthexRequirement => CustomizeNarthex?.FlagEnabled == true ? Math.Clamp(WrathRequired.Value, 0, WrathCount) : WrathCount;

        internal static void Init()
        {
            CustomizeNarthex = new Flag(false)
            {
                Text = "Narthex Requirement",
                FlagID = "CustomizeNarthex",
                DescriptionFormat = "Choose how many Wrath of Ragnarok items are needed to enter the Narthex. Ranges from 0 to 13. Selecting 0 will remove the requirements and the final bosses can be fought at any time once you get to Chapter 13."
            }.Register(FlagType.Items);

            WrathRequired = new NumberFlagProperty(WrathCount)
            {
                Text = "Wrath of Ragnarok",
                ID = "WrathRequired",
                Description = "Set to 0 to open the portal immediately. Entering the Narthex does not consume the items.",
                ValueText = "Copies required",
                MinValue = 0,
                MaxValue = WrathCount
            }.Register(CustomizeNarthex);

            Treasures = new Flag(false)
            {
                Text = "Randomize Item Locations",
                FlagID = "Treasures",
                DescriptionFormat = "Randomize treasures, mission rewards, and non-important story rewards and drops.\n" +
                "Any key items in the pool will by default be shuffled between themselves.\n" +
                "Does not include roles, crystarium expansions, shops, or Gysahl Reins."
            }.Register(FlagType.Items);

            KeyInitRoles = new ToggleFlagProperty(false)
            {
                Text = "Include Starting Roles",
                ID = "KeyInitRoles",
                Description = "Starting roles given at the start of the game will be included in the pool of key items."
            }.Register(Treasures);

            KeyRoles = new ToggleFlagProperty(false)
            {
                Text = "Include Other Roles",
                ID = "KeyRoles",
                Description = "Other roles given throughout the game will be included in the pool of key items."
            }.Register(Treasures);

            KeyStages = new ToggleFlagProperty(false)
            {
                Text = "Include Crystarium Expansions",
                ID = "KeyStages",
                Description = "The 9 crystarium expansions will be included in the pool of key items."
            }.Register(Treasures);

            KeyEidolith = new ToggleFlagProperty(false)
            {
                Text = "Include Eidoliths",
                ID = "KeyEidolith",
                Description = "The eidoliths will be included in the pool of key items."
            }.Register(Treasures);

            KeyShops = new ToggleFlagProperty(false)
            {
                Text = "Include Shops",
                ID = "KeyShops",
                Description = "The shops, shop upgrades and the Omni-kit will be included in the pool of key items."
            }.Register(Treasures);

            KeyReins = new ToggleFlagProperty(false)
            {
                Text = "Include Gysahl Reins",
                ID = "KeyReins",
                Description = "The Gysahl Reins will be included in the pool of key items."
            }.Register(Treasures);

            KeyPlaceTreasure = new ToggleFlagProperty(false)
            {
                Text = "Key Item Placement - Treasures",
                ID = "KeyPlaceTreas",
                Description = "Key items are also allowed in treasures and story rewards/drops."
            }.Register(Treasures);

            KeyPlaceMissions = new ToggleFlagProperty(false)
            {
                Text = "Key Item Placement - Missions",
                ID = "KeyPlaceMissions",
                Description = "Key items are also allowed in first time mission rewards."
            }.Register(Treasures);

            KeyDepth = new ComboBoxFlagProperty("Normal")
            {
                Text = "Key Item Placement Depth",
                ID = "KeyDepth",
                Description = "Higher settings limit how many groups of newly accessible locations the placer considers at a time.",
                Values = new string[] { "Normal", "Hard", "Hard+", "Hard++", "Hard+++" }.ToList()
            }.Register(Treasures);

            ReplaceRank = new NumberFlagProperty(0)
            {
                Text = "Junk Item Rank Range",
                ID = "JunkRange",
                Description = "'Junk' items (consumables, weapons, accessories, and components) will be replaced by items within the specified value of its \"Rank\".",
                ValueText = "Item Rank +/-",
                MinValue = 0,
                MaxValue = 15
            }.Register(Treasures);

            ReplaceAny = new ToggleFlagProperty(false)
            {
                Text = "Replace Junk Items From Any Category",
                ID = "ReplaceJunkAny",
                Description = "Allow 'Junk' items (consumables, weapons, accessories, and components) to be replaced by items of other types.\n" +
                "Ex: Potions can be replaced with Turbojets."
            }.Register(Treasures);

            ShuffleRoles = new Flag(false)
            {
                Text = "Shuffle Roles",
                FlagID = "ShuffleRoles",
                DescriptionFormat = "Shuffle roles for each character. Each character will start with COM or RAV. Sazh always starts with RAV."
            }.Register(FlagType.Items);

            ShuffleShops = new Flag(false)
            {
                Text = "Shuffle Shops",
                FlagID = "ShuffleShops",
                DescriptionFormat = "Shuffle shops and shop upgrades between themselves."
            }.Register(FlagType.Items);

            StartingEquip = new Flag(false)
            {
                Text = "Randomize Starting Equipment",
                FlagID = "StartingEquip",
                DescriptionFormat = "Randomizes starting equipment with other weapons found in treasures or rewards."
            }.Register(FlagType.Items);

            ShopContents = new Flag(false)
            {
                Text = "Randomize Shop Contents",
                FlagID = "ShopContents",
                DescriptionFormat = "Randomizes shop contents within their expected shops. Items required for the Treasure Hunter achievement will be added to shops as well."
            }.Register(FlagType.Items);

            AnyShop = new ToggleFlagProperty(false)
            {
                Text = "Items Appear in Any Shop",
                ID = "AnyShop",
                Description = "Items can appear in other shops aside from their vanilla shops."
            }.Register(ShopContents);

            ShopContentOrder = new ToggleFlagProperty(false)
            {
                Text = "Late Shop Expansions Contain Better Items",
                ID = "ShopOrder",
                Description = "Items that are higher 'Rank' will appear in later shop expansions."
            }.Register(ShopContents);
        }
    }
    public class Enemies
    {
        public static Flag EnemiesFlag;
        public static NumberFlagProperty EnemyRank;
        public static ComboBoxFlagProperty EnemyVariety;

        internal static void Init()
        {
            EnemiesFlag = new Flag(false)
            {
                Text = "Randomize Enemies",
                FlagID = "Enemies",
                DescriptionFormat = "Randomizes enemies in battle. Field enemies keep their original appearance."
            }.Register(FlagType.Enemies);

            EnemyVariety = new ComboBoxFlagProperty("1-to-1 Only")
            {
                Text = "Enemy Variety",
                ID = "EnemyVariety",
                Description = "1-to-1 Only - Each enemy type has one unique replacement across the entire game.\n\n" +
                "Randomize Each Enemy with New Enemies - Choose each enemy independently from the full pool.",
                Values = new string[] { "1-to-1 Only", "Randomize Each Enemy with New Enemies [EXPERIMENTAL]" }.ToList()
            }.Register(EnemiesFlag);

            EnemyRank = new NumberFlagProperty(0)
            {
                Text = "Enemy Rank Range",
                ID = "EnemyRank",
                Description = "Sets the maximum rank difference between an enemy and its replacement.",
                ValueText = "Enemy Rank +/-",
                MinValue = 0,
                MaxValue = 15
            }.Register(EnemiesFlag);
        }
    }
    public class Other
    {
        public static Flag Music;

        internal static void Init()
        {
            Music = new Flag(false)
            {
                Text = "Shuffle Music",
                FlagID = "Music",
                DescriptionFormat = "Shuffle music around.",
                Aesthetic = true
            }.Register(FlagType.Other);
        }
    }
    public class Debug
    {
        public static Flag HighStats, LowEnemyHP;

        internal static void Init()
        {
            HighStats = new Flag(false)
            {
                Text = "[DEBUG] High Initial Stats",
                FlagID = "DbgStats",
                DescriptionFormat = "[DEBUG]\nSets initial stats to HP:99999, STR/MAG:9999",
                Debug = true
            }.Register(FlagType.Debug);

            LowEnemyHP = new Flag(false)
            {
                Text = "[DEBUG] Low Enemy HP",
                FlagID = "DbgEnemyHP",
                DescriptionFormat = "[DEBUG]\nSets enemy HP to 10",
                Debug = true
            }.Register(FlagType.Debug);
        }
    }

    public static void Init()
    {
        RandoFlags.FlagsList.Clear();
        Stats.Init();
        Equip.Init();
        Items.Init();
        Enemies.Init();
        Other.Init();
        Debug.Init();
        RandoFlags.CategoryMap = ((FlagType[])Enum.GetValues(typeof(FlagType))).ToDictionary(f => (int)f, f => string.Join("/", Regex.Split(f.ToString(), @"(?<!^)(?=[A-Z])")));
        RandoFlags.SelectedCategory = "All";
    }
}

