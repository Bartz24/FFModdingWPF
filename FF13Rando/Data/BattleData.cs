using Bartz24.RandoWPF;
using System.Collections.Generic;

namespace FF13Rando;
public class BattleData : CSVDataRow
{
    [RowIndex(0)]
    public string ID { get; set; }
    [RowIndex(1)]
    public string Name { get; set; }
    [RowIndex(2)]
    public string Location { get; set; }
    [RowIndex(3)]
    public List<string> Charasets { get; set; }
    [RowIndex(4)]
    public string MissionID { get; set; }
    [RowIndex(5)]
    public List<string> Traits { get; set; }

    public string ZoneId => Charasets[0].Substring(7, 3);

    public BattleData(string[] row) : base(row)
    {
    }
}
