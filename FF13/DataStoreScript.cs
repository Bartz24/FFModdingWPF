using Bartz24.Data;

namespace Bartz24.FF13;

public class DataStoreScript : DataStoreWDBEntry
{
    public uint sClassName_pointer
    {
        get => Data.ReadUInt(0x00);
        set => Data.SetUInt(0x00, value);
    }
    public string sClassName { get; set; }

    public uint sMethodName_pointer
    {
        get => Data.ReadUInt(0x04);
        set => Data.SetUInt(0x04, value);
    }
    public string sMethodName { get; set; }

    public uint iAdditionalArgCount
    {
        get => Data.ReadUInt(0x08);
        set => Data.SetUInt(0x08, value);
    }

    public uint iAdditionalStringArgCount
    {
        get => Data.ReadUInt(0x1C);
        set => Data.SetUInt(0x1C, value);
    }

    public uint sAdditionalStringArg0_pointer
    {
        get => Data.ReadUInt(0x20);
        set => Data.SetUInt(0x20, value);
    }
    public string sAdditionalStringArg0 { get; set; }

    public uint sAdditionalStringArg1_pointer
    {
        get => Data.ReadUInt(0x24);
        set => Data.SetUInt(0x24, value);
    }
    public string sAdditionalStringArg1 { get; set; }

    public uint sAdditionalStringArg2_pointer
    {
        get => Data.ReadUInt(0x28);
        set => Data.SetUInt(0x28, value);
    }
    public string sAdditionalStringArg2 { get; set; }

    public override int GetDefaultLength()
    {
        return 0x2C;
    }
}
