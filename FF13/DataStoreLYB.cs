using Bartz24.Data;
using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Bartz24.FF13;

public class DataStoreLYB : DataStore
{
    public override int GetDefaultLength()
    {
        return -1;
    }

    public void MoveInstanceGroup(string anchorName, Vector3 destination, params string[] relatedNames)
    {
        int anchorOffset = FindInstancePositionOffset(anchorName);
        int[] relatedOffsets = relatedNames.Select(FindInstancePositionOffset).ToArray();
        Vector3 origin = MemoryMarshal.Read<Vector3>(Data.AsSpan(anchorOffset));
        foreach (int relatedOffset in relatedOffsets)
        {
            Span<byte> position = Data.AsSpan(relatedOffset);
            Vector3 relativePosition = MemoryMarshal.Read<Vector3>(position) - origin;
            Vector3 newPosition = destination + relativePosition;
            MemoryMarshal.Write(position, in newPosition);
        }

        MemoryMarshal.Write(Data.AsSpan(anchorOffset), in destination);
    }

    private int FindInstancePositionOffset(string instanceName)
    {
        int payloadOffset = BitConverter.ToUInt16(Data, 0x0E);
        ReadOnlySpan<byte> payload = Data.AsSpan(payloadOffset);
        int objectCount = BitConverter.ToUInt16(payload[0x0A..]);
        int objectTable = BitConverter.ToInt32(payload[0x14..]);
        byte[] name = Encoding.ASCII.GetBytes(instanceName + "\0");

        // Entry zero is the layout root. Object and string offsets are payload-relative.
        for (int objectIndex = 1; objectIndex < objectCount; objectIndex++)
        {
            int objectOffset = BitConverter.ToInt32(payload[(objectTable + objectIndex * 4)..]);
            int nameOffset = BitConverter.ToInt32(payload[(objectOffset + 0x0C)..]);
            if (!payload[nameOffset..].StartsWith(name))
            {
                continue;
            }

            int typeOffset = BitConverter.ToInt32(payload[(objectOffset + 8)..]);
            int typeNameOffset = BitConverter.ToInt32(payload[(typeOffset + 0x0C)..]);
            if (payload[typeNameOffset..].StartsWith("RefObjects/InstanceObject\0"u8))
            {
                return payloadOffset + objectOffset + 0x20;
            }
        }

        throw new InvalidDataException($"Missing layout instance '{instanceName}'.");
    }

    public override void LoadData(byte[] data, int offset = 0)
    {
        Data = data.SubArray(offset, data.Length - offset);
    }
}
