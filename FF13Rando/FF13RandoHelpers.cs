using System.Collections.Generic;
using System.Linq;

namespace FF13Rando;

public class FF13RandoHelpers
{
    public static List<string> ParseReqCharas(string charaStr)
    {
        string[] chars = { "lig", "fan", "hop", "saz", "sno", "van" };
        if (string.IsNullOrEmpty(charaStr))
        {
            return chars.ToList();
        }

        List<string> list = new();
        if (charaStr.ToCharArray().Contains('l'))
        {
            list.Add(chars[0]);
        }

        if (charaStr.ToCharArray().Contains('f'))
        {
            list.Add(chars[1]);
        }

        if (charaStr.ToCharArray().Contains('h'))
        {
            list.Add(chars[2]);
        }

        if (charaStr.ToCharArray().Contains('z'))
        {
            list.Add(chars[3]);
        }

        if (charaStr.ToCharArray().Contains('s'))
        {
            list.Add(chars[4]);
        }

        if (charaStr.ToCharArray().Contains('v'))
        {
            list.Add(chars[5]);
        }

        return list;
    }
}
