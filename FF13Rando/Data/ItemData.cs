using Bartz24.RandoWPF;
using System.Collections.Generic;

namespace FF13Rando;

public class ItemData : CSVDataRow, IItem
{
    [RowIndex(0)]
    public string ID { get; set; }
    [RowIndex(1)]
    public ItemClassification Classification { get; set; }
    [RowIndex(2)]
    public string Name { get; set; }
    [RowIndex(3)]
    public string Category { get; set; }
    [RowIndex(4)]
    public int Rank { get; set; }
    [RowIndex(5)]
    public string DefaultShop { get; set; }
    [RowIndex(6)]
    public List<string> Traits { get; set; }
    public bool IsCustomKey => Traits.Contains("Party") || Traits.Contains("Chapter") || Traits.Contains("Paling") || Traits.Contains("MissionRank") || Traits.Contains("Wrath");
    public int SortIndex { get; set; }
    [RowIndex(7)]
    public int OverrideBuy { get; set; }
    public ItemData(string[] row) : base(row)
    {
    }
}
