using System;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;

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

    static string[] Auto()
    {
        return Enumerable.Repeat("Auto", 4).ToArray();
    }

    static void Reject(string[] players, Rally.Pad[] pads)
    {
        try { Rally.Resolve(players, pads); }
        catch (Exception) { return; }
        throw new Exception("Invalid device assignment accepted.");
    }

    static void Main()
    {
        var pads = Enumerable.Range(1, 4)
            .Select(i => new Rally.Pad { Id = Guid.NewGuid(), Name = "Same pad" }).ToArray();
        var ids = pads.Select(p => p.Id.ToString()).Concat(new[] { "Keyboard" }).ToArray();
        var players = Auto();
        Require(Rally.Resolve(players, pads) == 0);
        byte[] original = new byte[0x77000];
        Call("AssignInputs", original, 0);
        Require(original.All(x => x == 0));
        var labels = new Dictionary<string, string>();
        Rally.RestorePlayers(new[] { ids[0], "Keyboard", "Old pad", "" }, players, labels);
        Require(labels[ids[0]] == "Old pad" && Rally.Resolve(players, pads.Take(1).ToArray()) == 1500);
        Rally.Pick(players, 3, ids[0]);
        Require(players[0] == "Auto" && Rally.Resolve(players, pads) == 2531);
        Rally.Pick(players, 2, "Keyboard");
        Require(players[1] == "Auto" && Rally.Resolve(players, pads) == 2351);
        Rally.Pick(players, 2, ids[0]);
        Require(players[3] == "Keyboard" && Rally.Resolve(players, pads.Reverse().ToArray()) == 1245);
        var restored = Auto();
        Rally.RestorePlayers(Rally.StoredPlayers(players, labels), restored, labels);
        Require(players.SequenceEqual(restored));
        Reject(players, pads.Skip(1).ToArray());
        Reject(players, pads.Take(1).ToArray());
        Reject(new[] { ids[0], ids[1], ids[2], ids[1] }, pads);
        Reject(new[] { "Auto", "Auto", "Keyboard", "Keyboard" }, pads);

        var names = new HashSet<string>();
        int[] totals = new int[5];
        for (int layout = 1000; layout <= 5432; layout++)
        {
            string digits = layout.ToString().TrimEnd('0');
            if (digits.Length < 2 || digits.Any(d => d < '1' || d > '5') ||
                digits.Distinct().Count() != digits.Length) continue;
            int count = digits.Length;
            totals[count]++;
            var choices = Auto();
            for (int i = 0; i < count; ++i) choices[i] = ids[digits[i] - '1'];
            if (count == 4) Require(Rally.Resolve(choices, pads) == layout);
            foreach (bool full in new[] { false, true })
                Require(names.Add((string)Call("GameFile", full, layout)));
            byte[] image = new byte[0x77000];
            Call("AssignInputs", image, layout);
            int keyboard = digits.IndexOf('5');
            Require(image[0x766b8] == (keyboard < 0 ? 0x31 : 0x16));
            if (keyboard >= 0)
            {
                Require(BitConverter.ToInt32(image, 0x766d2) == 0x18 + keyboard * 0x2568);
                Require(image[0x766e4] == keyboard && image[0x13c4b] == 3);
                Require(BitConverter.ToUInt16(image, 0x13c53) == 0xc031);
            }
            Require(image[0x76722] == count);
            for (int i = 0; i < count; ++i)
                Require((sbyte)image[0x76728 + i] == (keyboard == i ? -1 : digits[i] - '1'));
            Require(0x76725 + image[0x76724] == 0x76779);
            Require(0x76753 + image[0x76752] == 0x7676b);
            Require(0x76779 + (sbyte)image[0x76778] == 0x76720);
        }
        Require(totals[2] == 20 && totals[3] == 60 && totals[4] == 120 && names.Count == 400);
        Console.WriteLine("Auto, saved assignments, swapping, disconnects, reorder and 200 input routes passed.");
    }
}
