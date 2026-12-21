using System;
using System.Reflection;
using System.Linq;

class AssignmentTests
{
    static object Call(string method, params object[] args)
    {
        return typeof(Rally).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    }

    static void Require(bool passed)
    {
        if (!passed) throw new Exception("Player routing test failed.");
    }

    // Model the native two-term index calculation with synthetic map data.
    static int MapOffset(byte[] image, int slot)
    {
        int index = BitConverter.ToUInt16(image, 0x13c4e) == 0xc031 ? 0 : slot;
        index <<= 7;
        index = BitConverter.ToUInt16(image, 0x13c53) == 0xc031 ? 0 : index + slot;
        return index * 8;
    }

    static void Main()
    {
        var names = new System.Collections.Generic.HashSet<string>();
        for (int layout = 0; layout < 3; layout++)
        {
            int other = (int)Call("Partner", layout);
            Require((int)Call("Partner", other) == layout);
            Require(layout == 0 ? other == 0 : other != layout);
            foreach (bool full in new[] { false, true })
                Require(names.Add((string)Call("GameFile", full, layout)));

            byte[] image = new byte[0x77000];
            Call("AssignInputs", image, layout);
            if (layout == 0)
            {
                Require(image.All(x => x == 0));
                Require(MapOffset(image, 1) == 0x408);
                continue;
            }
            int pad = layout - 1;
            int skip = pad == 0 ? 0x766b7 : 0x766cf;
            Require(image[skip] == 0xeb);
            Require(skip + 2 + image[skip+1] == (pad == 0 ? 0x766cf : 0x766ea));
            Require(image[pad == 0 ? 0x766cf : 0x766b7] == 0);
            Require(MapOffset(image, 1 - pad) == 0);
            Require(BitConverter.ToUInt16(image, 0x13c53) == 0xc031);
            Require(image[0x76722] == pad && image[0x76723] == 0x75);
            Require(0x76725 + image[0x76724] == 0x7676b);
            Require(0x76779 + (sbyte)image[0x76778] == 0x76720);
            Require(image[0x7672b] == 0x6a && image[0x7672c] == 0);
        }
        Console.WriteLine("Auto, both mixed layouts and six session names passed.");
    }
}
