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
        if (!passed)
            throw new Exception("Player routing test failed.");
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
        var pads =
            Enumerable.Range(1, 4).Select(i => new Rally.Pad { Id = Guid.NewGuid(), Name = "Same pad" }).ToArray();
        string[] ids = pads.Select(p => p.Id.ToString()).Concat(new[] { "Keyboard" }).ToArray();
        var pair = new[] { "Auto", "Auto" };
        Require(Rally.Resolve(pair[0], pair[1], pads) == 0);
        Rally.Pick(pair, 0, ids[0], ids[0]);
        Require(pair[1] == "Keyboard");
        Rally.Pick(pair, 1, ids[1], ids[0]);
        Rally.Pick(pair, 0, ids[1], ids[0]);
        Require(pair[0] == ids[1] && pair[1] == ids[0]);
        Require(Rally.Resolve(pair[0], pair[1], pads.Reverse().ToArray()) == 14);
        foreach (string invalid in new[] { ids[0], Guid.NewGuid().ToString() })
        {
            bool rejected = false;
            try
            {
                Rally.Resolve(ids[0], invalid, pads);
            }
            catch (Exception)
            {
                rejected = true;
            }
            Require(rejected);
        }
        var names = new System.Collections.Generic.HashSet<string>();
        byte[] original = new byte[0x77000];
        Call("AssignInputs", original, 0);
        Require(original.All(x => x == 0) && MapOffset(original, 1) == 0x408);
        for (int a = 0; a < 5; a++)
            for (int b = 0; b < 5; b++)
            {
                if (a == b)
                    continue;
                int layout = Rally.Resolve(ids[a], ids[b], pads);
                foreach (bool full in new[] { false, true })
                    Require(names.Add((string)Call("GameFile", full, layout)));
                byte[] image = new byte[0x77000];
                Call("AssignInputs", image, layout);
                Require(MapOffset(image, 1) == 0);
                Require(image[0x766b8] == (a == 4 ? 0 : b == 4 ? 0x16 : 0x31));
                Require(image[0x766d0] == (a == 4 ? 0x19 : 0));
                Require(BitConverter.ToInt32(image, 0x76726) == (a == 4 ? -1 : a));
                Require(BitConverter.ToInt32(image, 0x7672f) == (b == 4 ? -1 : b));
                Require(0x76725 + image[0x76724] == 0x76779);
                Require(0x7672e + image[0x7672d] == 0x76734);
                Require(0x76753 + image[0x76752] == 0x7676b);
                Require(0x76779 + (sbyte)image[0x76778] == 0x76720);
            }
        Require(names.Count == 40);
        Console.WriteLine("Auto, duplicate names, swapping, disconnects, reorder and 20 pairs passed.");
    }
}
