using Bartz24.Data;

namespace Bartz24.FF13;

public class DataStoreEventFlag : DataStoreWDBEntry
{
    public uint iFlagIndex
    {
        get => Data.ReadUInt(0);
        set => Data.SetUInt(0, value);
    }

    public DataStoreEventFlag()
    {
        Data = new byte[sizeof(uint)];
    }

    public override int GetDefaultLength()
    {
        return sizeof(uint);
    }
}
