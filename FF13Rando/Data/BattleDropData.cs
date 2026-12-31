using Bartz24.FF13;
using Bartz24.RandoWPF;

namespace FF13Rando;

public class BattleDropData : TreasureData
{
    public BattleDropData(SeedGenerator generator, string[] row) : base(generator, row)
    {
    }

    public void MoveToTreasure(TreasureRando treasureRando, DataStoreBtScene battle)
    {
        treasureRando.AddTreasure(ID, battle.sDrop100Id, battle.u8NumDrop100);
        battle.sDrop100Id = "";
        battle.u8NumDrop100 = 0;
    }
}
