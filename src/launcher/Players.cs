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

    [DllImport("Rally122.dll", ExactSpelling = true)]
    static extern int ListPads([Out] Pad[] pads);
    [DllImport("Rally122.dll", ExactSpelling = true)]
    static extern int StartIdentify(IntPtr owner, [In] Guid[] ids, int count);
    [DllImport("Rally122.dll", ExactSpelling = true)]
    static extern int IdentifyPress();
    [DllImport("Rally122.dll", ExactSpelling = true)]
    static extern void StopIdentify();

    const string Auto = "Auto", KeysId = "Keyboard", First = "First";
    readonly string[] selected = { Auto, Auto };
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

    internal static int Resolve(string one, string two, Pad[] devices)
    {
        if (one == Auto && two == Auto)
            return 0;
        if (one == two)
            throw new Exception("Choose a separate device for each player.");
        Func<string, int> slot = id => id == KeysId ? 4 : Array.FindIndex(devices, d => d.Id.ToString() == id);
        int a = slot(one), b = slot(two);
        if (a < 0 || b < 0)
            throw new Exception("A selected controller is offline. Reconnect it or select another device.");
        return 1 + 5 * a + b;
    }

    internal static void Pick(string[] pair, int player, string id, string firstPad)
    {
        int other = 1 - player;
        string previous = pair[player];
        if (id == Auto)
        {
            pair[0] = pair[1] = Auto;
            return;
        }
        pair[player] = id;
        if (pair[other] == id || pair[other] == Auto)
            pair[other] =
                previous != Auto && previous != id && previous != First ? previous : (id == KeysId ? firstPad : KeysId);
    }

    void Choose(int player, string id)
    {
        Pick(selected, player, id, pads.Length == 0 ? First : pads[0].Id.ToString());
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
        for (int i = 0; i < 2; i++)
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
            var boxes = new[] { player1, player2 };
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
        if (selected[0] == Auto)
            return 0;
        Populate(Scan());
        return Resolve(selected[0], selected[1], pads);
    }

    void StorePair()
    {
        File.WriteAllLines(PlayerFile,
                           selected.Concat(selected.Select(
                               id => labels.ContainsKey(id) ? labels[id].Replace("\r", " ").Replace("\n", " ") : "")));
    }

    void AddAssignment()
    {
        if (File.Exists(PlayerFile))
        {
            var saved = File.ReadAllLines(PlayerFile);
            if (saved.Length == 1 && (saved[0] == "PadKeyboard" || saved[0] == "KeyboardPad"))
            {
                int pad = saved[0] == "PadKeyboard" ? 0 : 1;
                selected[pad] = First;
                selected[1 - pad] = KeysId;
            }
            else if (saved.Length >= 2 && saved[0] != saved[1] &&
                     saved.Take(2).All(id =>
                                       {
                                           Guid guid;
                                           return id == KeysId || id == First || Guid.TryParseExact(id, "D", out guid);
                                       }))
            {
                Array.Copy(saved, selected, 2);
                if (saved.Length >= 4)
                    for (int i = 0; i < 2; i++)
                        if (saved[i + 2].Length > 0)
                            labels[selected[i]] = saved[i + 2];
            }
        }
        L("PLAYER ASSIGNMENT", 26, 358, 342).ForeColor = gold;
        player1 = Add<ComboBox>("", 58, 383, 226, 28);
        player2 = Add<ComboBox>("", 58, 419, 226, 28);
        for (int i = 0; i < 2; i++)
        {
            int player = i;
            var box = i == 0 ? player1 : player2;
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
            if (identifying || player1.DroppedDown || player2.DroppedDown)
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
            status.Text = "P" + (player + 1) + ": " + (player == 0 ? player1.Text : player2.Text);
        }
    }
}
