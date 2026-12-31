using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class EncounterRandomizer
{
    private const int OneToOne = 0;
    private readonly Dictionary<string, EnemyData> enemies;
    private readonly DataStoreWDB<DataStoreBtCharaSpec> battleSpecs;
    private readonly int rankRange;
    private readonly int variety;

    public EncounterRandomizer(Dictionary<string, EnemyData> enemies, DataStoreWDB<DataStoreBtCharaSpec> battleSpecs, int rankRange, int variety)
    {
        this.enemies = enemies;
        this.battleSpecs = battleSpecs;
        this.rankRange = rankRange;
        this.variety = variety;
    }

    public void RandomizeEncounters(IEnumerable<DataStoreWDB<DataStoreBtSc>> encounters, Dictionary<string, BattleData> battles, DataStoreWDB<DataStoreScript> scripts)
    {
        var encounterGroups = encounters.GroupBy(encounter => variety == OneToOne ? string.Empty : battles[encounter.ID].ZoneId);
        foreach (var encounterGroup in encounterGroups)
        {
            List<(DataStoreBtSc Entry, BattleData Battle)> slots = encounterGroup.SelectMany(encounter => encounter.Values
                .Where(IsRandomizableEnemy)
                .Select(entry => (entry, battles[encounter.ID]))).ToList();

            Dictionary<string, List<string>> candidates = slots.GroupBy(slot => slot.Entry.sEntryBtChSpec)
                .ToDictionary(group => group.Key, group => FindReplacements(enemies[group.Key], group.All(slot => slot.Battle.Traits.Contains("Event"))));
            Dictionary<string, string> mapping = variety == OneToOne ? CreateGlobalMapping(candidates) : null;

            foreach (var battle in slots.GroupBy(slot => slot.Battle))
            {
                List<string> replacements = new();
                List<string> fieldEnemies = new();
                foreach ((DataStoreBtSc entry, _) in battle)
                {
                    string original = entry.sEntryBtChSpec;
                    string replacement = mapping?[original] ?? RandomNum.SelectRandom(candidates[original]);
                    if (replacement == original)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(entry.sEntryName))
                    {
                        fieldEnemies.Add(entry.sEntryName);
                    }
                    entry.sEntryBtChSpec = replacement;
                    entry.sEntryName = "";
                    replacements.Add(replacement);
                }

                int scene = int.Parse(battle.Key.ID[4..]);
                AddEncounterScripts(scripts, $"re_{scene}_", "loadEnemySpecs", GetEncounterModels(replacements, scene));
                AddEncounterScripts(scripts, $"rf_{scene}_", "hideFieldFoes", fieldEnemies);
            }
        }
    }

    private IEnumerable<string> GetEncounterModels(List<string> replacements, int scene)
    {
        HashSet<string> visited = new();
        Queue<string> pending = new(replacements);
        while (pending.TryDequeue(out string enemyId))
        {
            // Summons use the original battle IDs, including summoners that can call each other.
            if (!visited.Add(enemyId))
            {
                continue;
            }

            yield return battleSpecs[enemyId].sCharaSpec;
            foreach (string dependency in GetBattleDependencies(enemyId, scene))
            {
                pending.Enqueue(dependency);
            }
        }
    }

    private static string[] GetBattleDependencies(string enemyId, int scene)
    {
        // The battle scripts in btl/damsrc and btl/charaspec spawn these additional combatants.
        return enemyId switch
        {
            "m042" => ["m206"], // Imp
            "m045" => ["m174"], // Leyak
            "m081_zo" => ["m162_zo"],
            "m126" => ["m125"], // Mud Frog
            "m128" => ["m127"], // Ceratoraptor
            "m162" => ["w633_2"],
            "m162_zo" => ["m081_zo", "w633_2"],
            "m165" => ["w633_5"],
            "m174" => scene switch // Rangda
            {
                11001 or 11008 or 11012 => ["m176"],
                11017 or 11030 => ["m008l"],
                11214 or 11229 or 11230 or 11231 or 11232 or 11233 or 11234 or
                    11288 or 11289 or 11290 or 11291 or 11292 or 11296 or 11315 => ["m003", "m176", "m175"],
                _ => ["m176", "m175"]
            },
            "m177" => ["w661"],
            "m178" => ["w662"],
            "m179" => ["w663"],
            "m180" => ["m182"], // Boxed Phalanx
            "m189" => ["m190"], // Ochu
            "m222" => ["m241"], // Syphax
            "m253" => ["m257"], // Cactuar
            "m401" => ["m409"], // Adroa
            "m405" => ["m423"], // Neochu
            "m409" => scene switch // Verdelet
            {
                11023 => ["m417"],
                11807 => ["m216"],
                11814 => ["m413"],
                11837 => ["m409", "m254"],
                14452 => ["m003", "m091m"],
                _ => []
            },
            "m416" when scene == 11456 => ["m182"],
            "m416" when scene == 11613 => ["m424"],

            // Some transformations also switch to a separately loaded character spec.
            "m054" => ["m057"],
            "m055" => ["m058"],
            "m094" => ["m056"],
            "m091" => ["m091m"],
            "m091m" => ["m091l"],
            "m172" => ["m172m"],
            "m172m" => ["m172l"],
            "m047" or "m063" or "m075" or "m077" or "m176" or "m186" or "m186a" or
                "m243" or "m407" or "m415" or "m422" => [enemyId + "_x1"],
            "m064" => ["m064_x2"],
            "m065" or "m402" => [enemyId + "_x3"],
            "m207" => ["m207_x4"],
            _ => []
        };
    }

    private bool IsRandomizableEnemy(DataStoreBtSc entry)
    {
        return entry.iKind is 1 or 5 && enemies.TryGetValue(entry.sEntryBtChSpec, out EnemyData enemy) && !enemy.Traits.Contains("Ignore");
    }

    private List<string> FindReplacements(EnemyData original, bool eventOnly)
    {
        bool turtle = original.Traits.Contains("Turtle");
        return enemies.Values.Where(candidate =>
            !candidate.Traits.Contains("Ignore") &&
            Math.Abs(original.Rank - candidate.Rank) <= rankRange &&
            (eventOnly || candidate.Traits.Contains("Turtle") == turtle))
            .Select(candidate => candidate.ID).Shuffle();
    }

    private static Dictionary<string, string> CreateGlobalMapping(Dictionary<string, List<string>> candidates)
    {
        Dictionary<string, string> sourceByReplacement = new();
        foreach (string original in candidates.Keys)
        {
            // A previous choice can be reassigned if it blocks a more constrained enemy.
            if (!AssignReplacement(original, new HashSet<string>()))
            {
                throw new InvalidOperationException($"No unique replacement available for {original}.");
            }
        }
        return sourceByReplacement.ToDictionary(pair => pair.Value, pair => pair.Key);

        bool AssignReplacement(string original, HashSet<string> visited)
        {
            foreach (string replacement in candidates[original])
            {
                if (!visited.Add(replacement))
                {
                    continue;
                }
                if (!sourceByReplacement.TryGetValue(replacement, out string previous) || AssignReplacement(previous, visited))
                {
                    sourceByReplacement[replacement] = original;
                    return true;
                }
            }
            return false;
        }
    }

    private static void AddEncounterScripts(DataStoreWDB<DataStoreScript> scripts, string prefix, string methodName, IEnumerable<string> arguments)
    {
        int page = 0;
        // Resident scripts accept up to three string arguments per call.
        foreach (string[] batch in arguments.Distinct().Chunk(3))
        {
            DataStoreScript script = new();
            script.LoadData(new byte[script.GetDefaultLength()]);
            script.ID = prefix + page;
            script.sClassName = "cmn/common";
            script.sMethodName = methodName;
            script.iAdditionalStringArgCount = 3;
            script.sAdditionalStringArg0 = batch[0];
            script.sAdditionalStringArg1 = batch.ElementAtOrDefault(1) ?? "";
            script.sAdditionalStringArg2 = batch.ElementAtOrDefault(2) ?? "";
            scripts.Add(script);
            page++;
        }
    }
}
