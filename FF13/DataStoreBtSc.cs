using Bartz24.Data;
using System;

namespace Bartz24.FF13;

public class DataStoreBtSc : DataStoreWDBEntry
{
    public uint sEntryBtChSpec_pointer
    {
        get => Data.ReadUInt(0x0);
        set => Data.SetUInt(0x0, value);
    }
    public string sEntryBtChSpec { get; set; }

    public uint iKind
    {
        get => Data.ReadUInt(0x04);
        set => Data.SetUInt(0x04, value);
    }

    public uint iPartySlot
    {
        get => Data.ReadUInt(0x08);
        set => Data.SetUInt(0x08, value);
    }

    public uint iEntryFlag2
    {
        get => Data.ReadUInt(0x10);
        set => Data.SetUInt(0x10, value);
    }

    public uint sEntryName_pointer
    {
        get => Data.ReadUInt(0x14);
        set => Data.SetUInt(0x14, value);
    }
    public string sEntryName { get; set; }

    public float fPosX
    {
        get => BitConverter.UInt32BitsToSingle(Data.ReadUInt(0x24));
        set => Data.SetUInt(0x24, BitConverter.SingleToUInt32Bits(value));
    }

    public float fPosZ
    {
        get => BitConverter.UInt32BitsToSingle(Data.ReadUInt(0x2C));
        set => Data.SetUInt(0x2C, BitConverter.SingleToUInt32Bits(value));
    }

    public override int GetDefaultLength()
    {
        return 0x54;
    }
}
