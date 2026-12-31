using Bartz24.FF13;
using Bartz24.RandoWPF;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class EnemyDropData : TreasureData
{
    public int Index { get; }
    public List<string> LinkedIDs { get; }

    public EnemyDropData(SeedGenerator generator, string[] row) : base(generator, [row[0], row[2], row[3], row[4], row[5]])
    {
        Index = int.Parse(row[1]);
        LinkedIDs = row[6].Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    public void MoveToTreasure(TreasureRando treasureRando, DataStoreWDB<DataStoreBtCharaSpec> enemies)
    {
        DataStoreBtCharaSpec enemy = enemies[ID];
        treasureRando.AddTreasure(ID, Index == 0 ? enemy.sDropItem0 : enemy.sDropItem1, enemy.u8NumDrop);
        foreach (string enemyId in LinkedIDs.Prepend(ID))
        {
            DataStoreBtCharaSpec variant = enemies[enemyId];
            if (Index == 0)
            {
                variant.sDropItem0 = "";
                variant.u16DropChance0 = 0;
            }
            else
            {
                variant.sDropItem1 = "";
                variant.u16DropChance1 = 0;
            }

            if (string.IsNullOrEmpty(variant.sDropItem0) && string.IsNullOrEmpty(variant.sDropItem1))
            {
                variant.u8NumDrop = 0;
            }
        }
    }
}
