using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class Rally
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct Pad
    {
        public Guid Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string Name;
    }

    [DllImport("Rally02R.dll", ExactSpelling = true)]
    static extern int ListPads([Out] Pad[] pads);
    [DllImport("Rally02R.dll", ExactSpelling = true)]
    static extern int StartIdentify(IntPtr owner, [In] Guid[] ids, int count);
    [DllImport("Rally02R.dll", ExactSpelling = true)]
    static extern int IdentifyPress();
    [DllImport("Rally02R.dll", ExactSpelling = true)]
    static extern void StopIdentify();

    const string Auto = "Auto", KeysId = "Keyboard", First = "First";
    readonly string[] selected = { Auto, Auto, Auto, Auto };
    readonly ComboBox[] boxes = new ComboBox[4];
    readonly Dictionary<string, string> labels = new Dictionary<string, string>();
    Pad[] pads = new Pad[0];
    bool refreshing, identifying;
    Timer changes;
    static string PlayerFile
    {
        get {
            return Path.Combine(docs, "RallyPlayers.txt");
        }
    }

    class Choice
    {
        public string Id, Text;
        public override string ToString()
        {
            return Text;
        }
    }

    static Pad[] Scan()
    {
        var devices = new Pad[4];
        int count = ListPads(devices);
        if (count < 0)
            throw new Exception("DirectInput could not list controllers. Reconnect them and retry.");
        return devices.Take(count).ToArray();
    }

    // Decimal digits in player order: 1-4 are DirectInput ordinals, 5 is the
    // keyboard and trailing zeroes are unused. A zero layout keeps native routing.
    internal static int Resolve(string[] players, Pad[] devices)
    {
        if (players.Length != 4 || devices.Length > 4)
            throw new ArgumentException("Expected four player slots and at most four controllers.");
        int last = Array.FindLastIndex(players, id => id != Auto);
        if (last < 0) return 0;
        var used = new HashSet<int>();
        int[] slots = new int[4];
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == Auto) continue;
            int slot = players[i] == KeysId ? 5 : 1 + Array.FindIndex(devices, d => d.Id.ToString() == players[i]);
            if (slot == 0)
                throw new Exception("P" + (i + 1) + " is offline. Reconnect the controller or select Auto.");
            if (!used.Add(slot))
                throw new Exception("Choose a separate device for each player.");
            slots[i] = slot;
        }
        var free = new Queue<int>(Enumerable.Range(1, devices.Length).Where(slot => !used.Contains(slot)));
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != 0) continue;
            if (free.Count > 0) slots[i] = free.Dequeue();
            else if (i <= Math.Max(1, last))
            {
                if (!used.Add(5))
                    throw new Exception("Connect another controller or set the later player slots to Auto.");
                slots[i] = 5;
            }
        }
        return slots.Aggregate(0, (layout, slot) => layout * 10 + slot);
    }

    internal static void Pick(string[] players, int player, string id)
    {
        int other = id == Auto ? -1 : Array.IndexOf(players, id);
        if (other >= 0) players[other] = players[player];
        players[player] = id;
    }

    void Choose(int player, string id)
    {
        Pick(selected, player, id);
        Populate(pads);
    }

    void Populate(Pad[] devices)
    {
        pads = devices;
        var options =
            new List<Choice> { new Choice { Id = Auto, Text = Auto }, new Choice { Id = KeysId, Text = KeysId } };
        for (int i = 0; i < pads.Length; i++)
        {
            string id = pads[i].Id.ToString();
            string name = string.IsNullOrWhiteSpace(pads[i].Name) ? "Gamepad" : pads[i].Name.Trim();
            if (name.StartsWith("Controller (", StringComparison.OrdinalIgnoreCase) && name.EndsWith(")") &&
                name.Length > 13)
                name = name.Substring(12, name.Length - 13);
            string label = (i + 1) + ". " + name;
            labels[id] = name;
            options.Add(new Choice { Id = id, Text = label });
        }
        for (int i = 0; i < selected.Length; i++)
        {
            if (selected[i] == First && pads.Length > 0)
                selected[i] = pads[0].Id.ToString();
            string id = selected[i];
            if (!options.Any(x => x.Id == id))
                options.Add(
                    new Choice { Id = id, Text = "Offline: " + (labels.ContainsKey(id) ? labels[id] : "Gamepad") });
        }
        refreshing = true;
        try
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                var box = boxes[i];
                box.BeginUpdate();
                try
                {
                    box.Items.Clear();
                    box.Items.AddRange(options.ToArray());
                    box.SelectedIndex = options.FindIndex(x => x.Id == selected[i]);
                    box.DropDownWidth = Math.Max(
                        box.Width,
                        Math.Min(500, options.Max(x => TextRenderer.MeasureText(x.Text, box.Font).Width + 32)));
                }
                finally
                {
                    box.EndUpdate();
                }
            }
        }
        finally
        {
            refreshing = false;
        }
    }

    void RefreshPads()
    {
        try
        {
            Populate(Scan());
        }
        catch (Exception ex)
        {
            Populate(new Pad[0]);
            if (status != null)
                status.Text = ex.Message;
        }
    }

    int LaunchLayout()
    {
        if (selected.All(id => id == Auto))
            return 0;
        Populate(Scan());
        return Resolve(selected, pads);
    }

    // Preserve the four legacy lines for launchers that only understand P1/P2.
    internal static string[] StoredPlayers(string[] players, Dictionary<string, string> names)
    {
        var lines = new string[8];
        for (int i = 0; i < players.Length; i++)
        {
            int index = (i / 2) * 4 + i % 2;
            lines[index] = players[i];
            string label;
            lines[index + 2] = names.TryGetValue(players[i], out label)
                ? label.Replace("\r", " ").Replace("\n", " ") : "";
        }
        return lines;
    }

    internal static void RestorePlayers(string[] saved, string[] players, Dictionary<string, string> names)
    {
        if (saved.Length == 1 && (saved[0] == "PadKeyboard" || saved[0] == "KeyboardPad"))
        {
            int pad = saved[0] == "PadKeyboard" ? 0 : 1;
            players[pad] = First;
            players[1 - pad] = KeysId;
            return;
        }
        for (int i = 0; i < players.Length; i++)
        {
            int index = (i / 2) * 4 + i % 2;
            if (index >= saved.Length) break;
            string id = saved[index];
            Guid guid;
            if (Guid.TryParseExact(id, "D", out guid)) id = guid.ToString();
            else if (id != KeysId && id != First) continue;
            if (players.Contains(id)) continue;
            players[i] = id;
            if (index + 2 < saved.Length && saved[index + 2].Length > 0)
                names[id] = saved[index + 2];
        }
    }

    void AddAssignment()
    {
        if (File.Exists(PlayerFile))
            RestorePlayers(File.ReadAllLines(PlayerFile), selected, labels);
        L("PLAYER ASSIGNMENT", 26, 284, 235).ForeColor = gold;
        Add<Button>("Auto All", 280, 280, 88, 27).Click += delegate
        {
            for (int i = 0; i < selected.Length; i++) selected[i] = Auto;
            RefreshPads();
        };
        for (int i = 0; i < boxes.Length; i++)
        {
            int player = i;
            var box = boxes[i] = Add<ComboBox>("", 58, 314 + i * 35, 226, 28);
            L("P" + (i + 1), 26, box.Top + 3, 31);
            box.AccessibleName = "Player " + (i + 1) + " input";
            box.SelectionChangeCommitted += delegate
            {
                if (!refreshing && box.SelectedItem != null)
                    Choose(player, ((Choice)box.SelectedItem).Id);
            };
            var identify = Add<Button>("Identify", 290, box.Top - 2, 78, 30);
            identify.AccessibleName = "Identify Player " + (i + 1);
            identify.Click += delegate
            {
                Guard(() => Identify(player));
            };
        }
        RefreshPads();
        changes = new Timer { Interval = 700 };
        changes.Tick += delegate
        {
            if (identifying || boxes.Any(box => box.DroppedDown))
                return;
            changes.Stop();
            if (!opened && game == null)
                RefreshPads();
        };
        FormClosed += delegate
        {
            changes.Dispose();
        };
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x0219 && changes != null && !IsDisposed && !Disposing)
        {
            changes.Stop();
            changes.Start();
        }
    }

    void Identify(int player)
    {
        RefreshPads();
        if (pads.Length == 0)
            throw new Exception("Connect a controller and try Identify again.");
        string picked = null;
        using (var dialog =
                   new Form { Text = "Identify Player " + (player + 1), StartPosition = FormStartPosition.CenterParent,
                              FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                              ClientSize = new Size(440, 156), BackColor = BackColor, ForeColor = ForeColor,
                              Font = Font }) using (var timer = new Timer { Interval = 25 })
        {
            var message =
                new Label { Left = 18, Top = 18, Width = 408, Height = 84,
                            Text = "Press and release a face button on the gamepad for Player " + (player + 1) + "." };
            var cancel = new Button { Text = "Cancel",
                                      Left = 310,
                                      Top = 109,
                                      Width = 110,
                                      Height = 32,
                                      BackColor = Color.FromArgb(35, 50, 74),
                                      DialogResult = DialogResult.Cancel };
            dialog.Controls.AddRange(new Control[] { message, cancel });
            dialog.CancelButton = cancel;
            dialog.Shown += delegate
            {
                var ids = pads.Select(d => d.Id).ToArray();
                int mask = StartIdentify(dialog.Handle, ids, ids.Length);
                if (mask == 0)
                    message.Text = "No gamepad could be opened. Close other games and try again.";
                else
                {
                    if (mask != (1 << ids.Length) - 1)
                        message.Text += "\nSome controllers are unavailable.";
                    timer.Start();
                }
            };
            timer.Tick += delegate
            {
                int index = IdentifyPress();
                if (index == -2)
                    message.Text = "Press a button on just one controller.";
                if (index < 0 || index >= pads.Length)
                    return;
                picked = pads[index].Id.ToString();
                timer.Stop();
                dialog.Close();
            };
            identifying = true;
            try
            {
                dialog.ShowDialog(this);
            }
            finally
            {
                timer.Stop();
                StopIdentify();
                identifying = false;
            }
        }
        if (picked != null)
        {
            Choose(player, picked);
            status.Text = "P" + (player + 1) + ": " + boxes[player].Text;
        }
    }
}
