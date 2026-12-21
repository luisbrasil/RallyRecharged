using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
[assembly:System.Reflection.AssemblyTitle("Rally Recharged")]
[assembly:System.Reflection.AssemblyProduct("Rally Recharged • Community Mod")]
[assembly:System.Reflection.AssemblyVersion("1.2.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.2.1.0")]
class Rally : Form
{
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr z, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, [Out] int[] rect);
    static string dir = AppDomain.CurrentDomain.BaseDirectory;
    static string docs =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Pac-Man World Rally");
    static string ini = Path.Combine(docs, "Settings.ini"), pref = Path.Combine(docs, "RallyMonitor.txt");
    static Encoding enc = Encoding.GetEncoding(28591);
    static string[] modes = ("640 x 480|800 x 600|1024 x 768|1280 x 720|1280 x 800|1280 x 1024|1600 x 900|1600 x " +
                             "1200|1920 x 1080|1920 x 1200|2560 x 1440|2560 x 1600|3840 x 2160").Split('|');
    string[] actions = ("Accelerate|Brake / Reverse|Steer Right|Steer Left|Hop / Powerslide|Throw Item|Drop Item|Use " +
                        "Item|Guardian|Power Pellet|Pause|Confirm|Back").Split('|');
    string[] fields = ("Accelerate|Reverse|Turn Right|Turn Left|Hop/Powerslide|Throw Weapon|Drop Weapon|Fire " +
                       "Weapon|Guardian|Power Pellet|Pause|Interface Accept|Interface Back").Split('|');
    string[] kb = "W S D A E Z C - Q R ESCAPE RETURN ESCAPE".Split(' '), joy = "1 0 - - 5 - - 4 2 3 9 1 0".Split(' ');
    ComboBox[] k = new ComboBox[13], j = new ComboBox[13];
    ComboBox mon, res, windowMode, player1, player2;
    static readonly string[] Layouts = { "Auto", "PadKeyboard", "KeyboardPad" };
    static string PlayerFile { get { return Path.Combine(docs, "RallyPlayers.txt"); } }

    static string GameFile(bool full, int layout)
    {
        return (full ? "Full121" : "Rally121") + new[] { "", "PK", "KP" }[layout] + ".exe";
    }

    static Process Running(bool full)
    {
        foreach (int id in Enumerable.Range(0, Layouts.Length))
        {
            string name = GameFile(full, id);
            foreach (var proc in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name)))
            {
                try
                {
                    if (string.Equals(proc.MainModule.FileName, Path.Combine(dir, name), StringComparison.OrdinalIgnoreCase))
                        return proc;
                }
                catch (InvalidOperationException) { }
                proc.Dispose();
            }
        }
        return null;
    }

    void AddAssignment()
    {
        L("PLAYER 1", 26, 358, 165).ForeColor = gold;
        L("PLAYER 2", 199, 358, 165).ForeColor = gold;
        player1 = Add<ComboBox>("", 26, 381, 165, 28);
        player2 = Add<ComboBox>("", 199, 381, 169, 28);
        player1.AccessibleName = "Player 1 input";
        player2.AccessibleName = "Player 2 input";
        foreach (var box in new[] { player1, player2 })
            box.Items.AddRange(new[] { "Auto", "Gamepad 1", "Keyboard" });
        var hint = Add<Label>("", 26, 412, 345, 39);
        hint.ForeColor = muted;
        player1.SelectedIndexChanged += delegate {
            int selected = player1.SelectedIndex;
            player2.SelectedIndex = Partner(selected);
            hint.Text = selected == 0 ? "Original input routing. Use for solo play or multiple gamepads."
                                      : "Two players only. Connect one gamepad before starting the game.";
        };
        player2.SelectedIndexChanged += delegate { player1.SelectedIndex = Partner(player2.SelectedIndex); };
        int saved = File.Exists(PlayerFile) ? Array.IndexOf(Layouts, File.ReadAllText(PlayerFile).Trim()) : 0;
        player1.SelectedIndex = Math.Max(0, saved);
    }

    static int Partner(int selection)
    {
        return selection == 0 ? 0 : 3 - selection;
    }
    CheckBox movies, shadows, low;
    Label status;
    Button play;

    [DllImport("user32.dll")]
    static extern int GetDisplayConfigBufferSizes(uint flags, out uint count, out uint modes);
    [DllImport("user32.dll")]
    static extern int QueryDisplayConfig(uint flags, ref uint count, [Out] byte[] paths, ref uint modes,
                                         [Out] byte[] data, IntPtr topology);
    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo([In, Out] byte[] packet);
    static string Info(byte[] paths, int offset, int kind)
    {
        int size = kind == 1 ? 84 : 420;
        byte[] buf = new byte[size];
        BitConverter.GetBytes(kind).CopyTo(buf, 0);
        BitConverter.GetBytes(size).CopyTo(buf, 4);
        Buffer.BlockCopy(paths, offset, buf, 8, 12);
        if (DisplayConfigGetDeviceInfo(buf) != 0)
            return "";
        string result = System.Text.Encoding.Unicode.GetString(buf, kind == 1 ? 20 : 36, kind == 1 ? 64 : 128)
                            .Split('\0') [0]
                            .Trim();
        if (kind == 2 && result == "")
        {
            var parts = System.Text.Encoding.Unicode.GetString(buf, 164, 256).Split('\0') [0].Split('#');
            if (parts.Length > 1 && parts[1].Length > 0)
                result = parts[1];
        }
        return result;
    }
    public static string[] MonitorNames(string[] sources)
    {
        var names = new string[sources.Length];
        for (int tries = 0; tries < 3; tries++)
        {
            uint count, modes;
            if (GetDisplayConfigBufferSizes(2, out count, out modes) != 0)
                break;
            byte[] paths = new byte[count * 72], data = new byte[modes * 64];
            int rc = QueryDisplayConfig(2, ref count, paths, ref modes, data, IntPtr.Zero);
            if (rc == 122)
                continue;
            if (rc != 0)
                break;
            for (int i = 0; i < count; i++)
            {
                string source = Info(paths, i * 72, 1), name = Info(paths, i * 72 + 20, 2);
                int k = Array.FindIndex(sources, x => String.Equals(source, x, StringComparison.OrdinalIgnoreCase));
                if (k >= 0 && name != "")
                    names[k] = String.IsNullOrEmpty(names[k]) ? name : names[k] + " + " + name;
            }
            break;
        }
        for (int i = 0; i < names.Length; i++)
            if (String.IsNullOrEmpty(names[i]))
                names[i] = "Monitor";
        var raw = (string[])names.Clone();
        for (int i = 0; i < names.Length; i++)
        {
            int seq = 0, total = 0;
            for (int j = 0; j < raw.Length; j++)
                if (String.Equals(raw[i], raw[j], StringComparison.OrdinalIgnoreCase))
                {
                    total++;
                    if (j <= i)
                        seq++;
                }
            if (total > 1)
                names[i] += " (" + seq + ")";
        }
        return names;
    }
    Screen[] screens = Screen.AllScreens.OrderBy(x => x.DeviceName).ToArray();
    Color gold = Color.FromArgb(255, 213, 54), muted = Color.FromArgb(174, 194, 219);
    string text;
    Process game;
    bool opened;
    T Add<T>(string s, int x, int y, int w, int h)
        where T : Control, new()
    {
        var c = new T();
        c.Text = s;
        c.SetBounds(x, y, w, h);
        Controls.Add(c);
        var bt = c as Button;
        if (bt != null)
        {
            bt.FlatStyle = FlatStyle.Flat;
            bt.FlatAppearance.BorderColor = Color.FromArgb(77, 97, 124);
            bt.BackColor = Color.FromArgb(35, 50, 74);
            bt.Cursor = Cursors.Hand;
        }
        var cb = c as ComboBox;
        if (cb != null)
        {
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.MaxDropDownItems = 14;
            cb.IntegralHeight = false;
            cb.DropDownHeight = 260;
        }
        return c;
    }
    Label L(string s, int x, int y, int w)
    {
        var l = Add<Label>(s, x, y, w, 25);
        l.ForeColor = muted;
        return l;
    }
    static string Block(string t, string name)
    {
        var m = Regex.Match(t, @"(?ms)^\[" + Regex.Escape(name) + @"\].*?(?=^\[|\z)");
        if (!m.Success)
            throw new Exception("Missing section: " + name);
        return m.Value;
    }
    static Regex Rx(string key)
    {
        return new Regex(@"(?im)(?<=^" + Regex.Escape(key) + @" = )[^\r\n]+");
    }
    static string Read(string t, string key)
    {
        var m = Rx(key).Match(t);
        if (!m.Success)
            throw new Exception("Missing field: " + key);
        return m.Value;
    }
    static string Put(string t, string key, string v)
    {
        Read(t, key);
        return Rx(key).Replace(t, v, 1);
    }
    static void SelectValue(ComboBox c, string v)
    {
        if (!c.Items.Contains(v))
            c.Items.Add(v);
        c.SelectedItem = v;
    }
    void Modes()
    {
        var r = screens[mon.SelectedIndex].Bounds;
        res.Items.Clear();
        var valid = new System.Collections.Generic.HashSet<string>();
        if (windowMode.SelectedIndex == 0)
            for (int i = 0;; i++)
            {
                var data = DisplayData(screens[mon.SelectedIndex].DeviceName, i);
                if (data == null)
                    break;
                if (Num(data, 168) == 32 && (Num(data, 180) & 2) == 0)
                    valid.Add(ModeName(data));
            }
        foreach (var m in modes)
        {
            var a = m.Split(' ');
            if ((windowMode.SelectedIndex != 0 || valid.Contains(m)) && int.Parse(a[0]) <= r.Width &&
                int.Parse(a[2]) <= r.Height)
                res.Items.Add(m + (m == "3840 x 2160"   ? "    4K UHD"
                                   : m == "2560 x 1440" ? "    2K QHD"
                                   : m == "1920 x 1080" ? "    Full HD"
                                                        : ""));
        }
        res.SelectedIndex = res.Items.Count - 1;
    }
    void Calibrate(bool run)
    {
        string f = Path.Combine(docs, "RallyPad.txt");
        if (run)
        {
            var stamp = File.Exists(f) ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue;
            Setup();
            if (!File.Exists(f) || stamp == File.GetLastWriteTimeUtc(f))
                return;
        }
        int[] map = File.Exists(f) ? File.ReadAllText(f).Trim().Split(',').Select(int.Parse).ToArray()
                                   : new int[] { 0, 1, 5, 4, 2, 3, 7, 6 };
        if (map.Length != 8 || map.Any(z => z < 0 || z > 31) || map.Distinct().Count() != 8)
            throw new Exception("Please recalibrate your controller.");
        int[] ids = { 0, 1, 4, 7, 8, 9, 10, 11, 12 };
        for (int i = 0; i < ids.Length; i++)
            j[ids[i]].SelectedIndex = map[i % 7];
        status.Text = "Controller profile loaded. Save to apply.";
    }
    Process Start(string name, string args)
    {
        var pi =
            new ProcessStartInfo(Path.Combine(dir, name), args) { UseShellExecute = false, WorkingDirectory = dir };
        if (name != "Play.exe")
        {
            pi.EnvironmentVariables["__COMPAT_LAYER"] = "HighDpiAware";
            pi.EnvironmentVariables["RALLY_STATUS"] = Path.Combine(docs, "RallyInputStatus.txt");
        }
        return Process.Start(pi);
    }
    void Guard(Action a)
    {
        try
        {
            a();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Pac-Man World Rally");
        }
    }
    void Save()
    {
        if (File.ReadAllText(ini, enc) != text)
            throw new Exception("Settings have changed. Reopen the launcher.");
        if (res.SelectedIndex < 0)
            throw new Exception("Select a resolution.");
        var a = Block(text, "ButtonMap Keyboard1");
        var b = Block(text, "ButtonMap Joystick1");
        var d = Block(text, "Display Settings");
        string aa = a, bb = b, dd = d;
        for (int i = 0; i < 13; i++)
        {
            if (k[i] != null)
                aa = Put(aa, fields[i], k[i].Text);
            if (j[i] != null)
                bb = Put(bb, fields[i], j[i].SelectedIndex.ToString());
        }
        int n = 5;
        if (Rx("Fire Weapon").Matches(aa).Count == 2)
            aa = Rx("Fire Weapon").Replace(aa, m => k[n++].Text);
        aa = Put(aa, "Interface Pause Accept", k[11].Text);
        aa = Put(aa, "Interface Pause Exit", k[12].Text);
        bb = Put(bb, "Interface Pause Accept", j[11].SelectedIndex.ToString());
        bb = Put(bb, "Interface Pause Exit", j[12].SelectedIndex.ToString());
        dd = Put(dd, "Resolution", res.Text.Split(new[] { "    " }, StringSplitOptions.None)[0]);
        dd = Put(dd, "BitDepth", low.Checked ? "16" : "32");
        dd = Put(dd, "Movies", movies.Checked ? "1" : "0");
        dd = Put(dd, "Shadows", shadows.Checked ? "1" : "0");
        string updated = text.Replace(a, aa).Replace(b, bb).Replace(d, dd);
        if (updated != text)
        {
            string tmp = ini + "." + Guid.NewGuid() + ".tmp";
            File.WriteAllText(tmp, updated, enc);
            File.Replace(tmp, ini, ini + ".launcher.bak");
            text = updated;
        }
        File.WriteAllLines(pref, new[] { screens[mon.SelectedIndex].DeviceName, windowMode.Text });
        File.WriteAllText(PlayerFile, Layouts[player1.SelectedIndex]);
        status.Text = "Settings saved.";
    }
    [DllImport("winmm.dll")]
    static extern uint joyGetPosEx(int id, [In, Out] int[] data);
    static int ReadButtons(ref int device)
    {
        int[] data = new int[13];
        data[0] = 52;
        data[1] = 128;
        if (device >= 0 && device < 16 && joyGetPosEx(device, data) == 0)
            return data[8];
        device = -1;
        for (int j = 0; j < 16; j++)
            if (joyGetPosEx(j, data) == 0)
            {
                device = j;
                return data[8];
            }
        return 0;
    }
    static string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                                "Pac-Man World Rally", "RallyPad.txt");
    static int[] map = { 0, 1, 5, 4, 2, 3, 7, 6 };
    static void Setup()
    {
        int id = -1, index = 0, last = -1;
        var values = new int[8];
        string[] keys = { "A / Cross",  "B / Circle",   "RB / R1",        "LB / L1",
                          "X / Square", "Y / Triangle", "Menu / Options", "View / Share" };
        using (var f = new Form { Text = "Controller Setup | Pac-Man World Rally", Width = 490, Height = 225,
                                  StartPosition = FormStartPosition.CenterScreen, MaximizeBox = false,
                                  FormBorderStyle = FormBorderStyle.FixedDialog }) using (var t = new Timer { Interval =
                                                                                                                  25 })
        {
            var l = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                                Font = new Font("Segoe UI", 13) };
            f.Controls.Add(l);
            t.Tick += delegate
            {
                int b = ReadButtons(ref id);
                if (id < 0)
                {
                    l.Text = "Connect your controller and wait.\nClose this window to cancel.";
                    return;
                }
                if (b != 0 && last == 0 && (b & (b - 1)) == 0)
                {
                    int k = 0;
                    while (k < 32 && (1 << k) != b)
                        k++;
                    if (k < 32 && Array.IndexOf(values, k, 0, index) < 0)
                        values[index++] = k;
                }
                last = b;
                if (index == 8)
                {
                    t.Stop();
                    System.IO.File.WriteAllText(path, string.Join(",", values));
                    MessageBox.Show(f, "Controller configured. Save your profile in the launcher.");
                    f.Close();
                    return;
                }
                l.Text = string.Format("{0} / 8    Press and release:  {1}\n\n{2}", index + 1, keys[index],
                                       index == 0 ? "Press one button at a time."
                                                  : keys[index - 1] + " = button " + (values[index - 1] + 1));
            };
            t.Start();
            f.ShowDialog();
        }
    }

    static string Hash(byte[] b)
    {
        using (var h = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b))
            .Replace("-", "");
    }
    static byte[] Resource(string name)
    {
        using (var s = typeof(Rally).Assembly.GetManifestResourceStream(name)) using (var m = new MemoryStream())
        {
            s.CopyTo(m);
            return m.ToArray();
        }
    }
    static void Supply(string name, byte[] bytes)
    {
        string file = Path.Combine(dir, name);
        if (File.Exists(file))
        {
            if (Hash(File.ReadAllBytes(file)) != Hash(bytes))
                throw new Exception(name + " differs from the 1.2.1 build. Move it to a backup folder and relaunch.");
            return;
        }
        string temp = file + "." + Guid.NewGuid() + ".tmp";
        File.WriteAllBytes(temp, bytes);
        File.Move(temp, file);
    }
    static void Prepare()
    {
        string original = Path.Combine(dir, "PMR.exe");
        if (!File.Exists(original) || !File.Exists(Path.Combine(dir, "Intrface.xpc")))
            throw new Exception("Put Rally Recharged.exe next to PMR.exe and Intrface.xpc.");
        ReadOriginal();
        Supply("Rally121.dll", Resource("Rally121.dll"));
        Directory.CreateDirectory(docs);
        if (!File.Exists(ini))
            File.WriteAllBytes(ini, Resource("default.ini"));
    }
    static byte[] ReadOriginal()
    {
        byte[] b = File.ReadAllBytes(Path.Combine(dir, "PMR.exe"));
        if (Hash(b) != "A017C5EC378B83474F57F496638F3A4D144ADD1F54F314E0D1E120FCAC923F4C")
            throw new Exception("This version of PMR.exe is not supported.");
        return b;
    }

    // Only change the verified local copy. Auto keeps the game's native device logic.
    static void AssignInputs(byte[] b, int layout)
    {
        if (layout == 0) return;
        if (layout != 1 && layout != 2) throw new ArgumentOutOfRangeException("layout");
        byte pad = (byte)(layout - 1);
        // Skip the keyboard registration for the pad slot. The other player
        // uses the customized Keyboard1 bindings, including interface actions.
        if (pad == 0)
            new byte[] { 0xeb, 0x16 }.CopyTo(b, 0x766b7);
        else
            new byte[] { 0xeb, 0x19 }.CopyTo(b, 0x766cf);
        // The native map index is (slot << 7) + slot, scaled by eight.
        // Clear the final sum, keeping the destination player in EBX intact.
        // Clearing only the first term points P2 eight bytes into the map.
        new byte[] { 0x31, 0xc0 }.CopyTo(b, 0x13c53);

        // In the two-player preset, only visit the selected pad owner for
        // device lookup. Always request the game's first DirectInput pad.
        // Keep the original device priority list, callback and player stride.
        new byte[] {
            0x33, 0xff, 0x8d, 0x5e, 0x18, 0x83, 0xff, pad, 0x75, 0x46,
            0xff, 0xb6, 0xb0, 0x9f, 0, 0, 0x6a, 0, 0x8b, 0xcd
        }.CopyTo(b, 0x7671b);
        b[0x76778] = 0xa7; // Repeat the slot check for each subsequent player.
    }

    static readonly string[] Expected = {
        "C98F45EB1D690379C65D878A003A5C8DDF81797D0B0812694335C063D6F198F9",
        "BC38296D029413003EA8948B9D410A455C6F6A52549F216EE46D8C7E9CA1AFAE",
        "DA4DBA0167EC874BA8B4CBDC34EB80F8FEC98A6C16ED7B8F7CF5A9D5A2459A7E",
        "D246FA1E9D0D1DCE287279FF85AB185FD2B25369E74FB614116784C96A1E523C",
        "E8C492366CA73ACCCC984FF0AC1B3A4F37BBC2097D3C24FAEADE04BA1CD000EC",
        "5AD9AB83E8E2C5A19F66D8716A0C99BE12667C4A89A3D6D36D5FF6C3135134BD"
    };

    static string PrepareSession(bool full, int layout)
    {
        byte[] b = ReadOriginal();
        Encoding.ASCII.GetBytes("Rally121.dll").CopyTo(b, 0x10887a);
        BitConverter.GetBytes(0x10887a).CopyTo(b, 0x108078);
        AssignInputs(b, layout);
        if (!full)
            foreach (int offset in new[] { 783338, 783383, 783400, 783733 })
                new byte[] { 131, 196, 8, 49, 192, 144 }.CopyTo(b, offset);
        if (Hash(b) != Expected[layout * 2 + (full ? 0 : 1)])
            throw new Exception("Game build verification failed.");
        string name = GameFile(full, layout);
        Supply(name, b);
        return name;
    }

    Rally()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var badge = Add<PictureBox>("", 24, 10, 46, 46);
        badge.Image = Image.FromStream(new MemoryStream(Resource("icon.png")));
        badge.SizeMode = PictureBoxSizeMode.Zoom;

        text = File.ReadAllText(ini, enc);
        var a = Block(text, "ButtonMap Keyboard1");
        var b = Block(text, "ButtonMap Joystick1");
        var d = Block(text, "Display Settings");
        game = Running(false);
        opened = game != null;
        Text = "Pac-Man World Rally  |  Rally Recharged 1.2.1";
        BackColor = Color.FromArgb(17, 26, 43);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(858, 628);
        var title = Add<Label>("RALLY RECHARGED", 81, 16, 525, 39);
        title.Font = new Font("Segoe UI", 19, FontStyle.Bold);
        title.ForeColor = gold;
        L("VIDEO", 26, 70, 200).ForeColor = gold;
        L("Monitor", 26, 101, 330);
        mon = Add<ComboBox>("", 26, 125, 342, 28);
        L("Resolution", 26, 166, 300);
        res = Add<ComboBox>("", 26, 190, 342, 28);
        int start = 0;
        var settings = File.Exists(pref) ? File.ReadAllLines(pref) : new string[0];
        string saved = settings.FirstOrDefault() ?? "";
        L("Window Mode", 26, 232, 119);
        windowMode = Add<ComboBox>("", 150, 228, 218, 28);
        windowMode.Items.AddRange(new[] { "Fullscreen", "Windowed", "Borderless Window" });
        int id = settings.Length > 1 ? windowMode.Items.IndexOf(settings[1]) : -1;
        windowMode.SelectedIndex = id < 0 ? 2 : id;
        windowMode.SelectedIndexChanged += delegate
        {
            var size = res.Text.Split(new[] { "    " }, StringSplitOptions.None)[0];
            Modes();
            int index = res.FindStringExact(size);
            if (index < 0 && size != "")
                index = res.FindString(size);
            if (index >= 0)
                res.SelectedIndex = index;
        };
        var monitorNames = MonitorNames(screens.Select(x => x.DeviceName).ToArray());
        foreach (var sc in screens)
        {
            var r = sc.Bounds;
            if ((saved == "" && r.Width == 3840) || sc.DeviceName == saved)
                start = mon.Items.Count;
            string label = monitorNames[mon.Items.Count] + "   /   " + r.Width + " x " + r.Height;
            mon.Items.Add(label);
            mon.DropDownWidth = Math.Max(mon.DropDownWidth, TextRenderer.MeasureText(label, mon.Font).Width + 36);
        }
        mon.SelectedIndexChanged += delegate
        {
            Modes();
        };
        mon.SelectedIndex = start;
        int found = res.FindString(Read(d, "Resolution"));
        if (found >= 0)
            res.SelectedIndex = found;
        FormClosed += delegate
        {
            RestoreMode();
        };
        movies = Add<CheckBox>("Play movies", 26, 264, 340, 27);
        movies.Checked = Read(d, "Movies") == "1";
        shadows = Add<CheckBox>("Show shadows", 26, 297, 340, 27);
        shadows.Checked = Read(d, "Shadows") == "1";
        low = Add<CheckBox>("Use 16-bit color", 26, 330, 340, 27);
        low.Checked = Read(d, "BitDepth") == "16";
        AddAssignment();
        Add<Button>("Calibrate Controller", 26, 458, 165, 38).Click += delegate
        {
            Guard(() => Calibrate(true));
        };
        Add<Button>("Apply Profile", 199, 458, 169, 38).Click += delegate
        {
            Guard(() => Calibrate(false));
        };
        Add<Button>("Open Original Launcher", 26, 513, 342, 36).Click += delegate
        {
            Guard(() =>
                  {
                      Start("Play.exe", "");
                      Close();
                  });
        };
        L("ACTION", 399, 70, 160).ForeColor = gold;
        L("KEYBOARD", 562, 70, 120).ForeColor = gold;
        L("CONTROLLER", 703, 70, 130).ForeColor = gold;
        string keys = "UP DOWN LEFT RIGHT SPACE RETURN ESCAPE TAB BACK LSHIFT RSHIFT LCONTROL RCONTROL LMENU RMENU " +
                      "HOME END DELETE INSERT PRIOR NEXT NUMPADENTER MINUS EQUALS COMMA PERIOD SLASH BACKSLASH " +
                      "SEMICOLON APOSTROPHE LBRACKET RBRACKET GRAVE ADD SUBTRACT MULTIPLY DIVIDE DECIMAL";
        var names = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Select(x => x.ToString())
                        .Concat(keys.Split(' '))
                        .Concat(Enumerable.Range(1, 12).Select(z => "F" + z))
                        .Concat(Enumerable.Range(0, 10).Select(z => "NUMPAD" + z))
                        .ToArray();
        for (int i = 0; i < 13; i++)
        {
            int y = 100 + 31 * i;
            Add<Label>(actions[i], 399, y + 3, 158, 25);
            if (kb[i] != "-")
            {
                k[i] = Add<ComboBox>("", 562, y, 130, 26);
                k[i].Items.AddRange(names);
                SelectValue(k[i], Read(a, fields[i]));
            }
            else
                L("See above", 562, y + 3, 130);
            if (joy[i] != "-")
            {
                j[i] = Add<ComboBox>("", 703, y, 130, 26);
                for (int v = 1; v <= 32; v++)
                    j[i].Items.Add("Button " + v);
                int z = int.Parse(Read(b, fields[i]));
                if (z < 0 || z >= 32)
                    throw new Exception("Invalid button for " + fields[i]);
                j[i].SelectedIndex = z;
            }
            else
                L(i < 4 ? "Left stick" : "Use Item", 703, y + 3, 130);
        }
        Add<Button>("Restore Default Controls", 399, 513, 434, 36).Click += delegate
        {
            for (int i = 0; i < 13; i++)
            {
                if (k[i] != null)
                    SelectValue(k[i], kb[i]);
                if (j[i] != null)
                    j[i].SelectedIndex = int.Parse(joy[i]);
            }
            status.Text = "Defaults loaded. Save to apply.";
        };
        status = L(opened ? "Game running. Choose a monitor." : "", 26, 581, 380);
        var exit = Add<Button>("Close", 412, 568, 112, 42);
        exit.Click += delegate
        {
            Close();
        };
        CancelButton = exit;
        var save = Add<Button>("Save", 535, 568, 116, 42);
        save.Click += delegate
        {
            Guard(Save);
        };
        play = Add<Button>(opened ? "Move Game" : "Play", 662, 568, 171, 42);
        play.BackColor = gold;
        play.ForeColor = Color.Black;
        play.Font = new Font(Font, FontStyle.Bold);
        play.Click += delegate
        {
            Guard(RunGame);
        };
        if (opened)
            foreach (Control c in Controls)
                if (c != mon && c != exit && c != play && !(c is Label))
                    c.Enabled = false;
        using (var g = CreateGraphics())
        {
            float scale = g.DpiX / 96f;
            if (scale != 1)
                Scale(new SizeF(scale, scale));
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string device, int mode, [In, Out] byte[] data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsEx(string device, byte[] data, IntPtr hwnd, uint flags, IntPtr param);
    [DllImport("user32.dll")]
    static extern bool AdjustWindowRectExForDpi([In, Out] int[] r, int style, bool menu, int ex, uint dpi);
    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr hwnd);
    static byte[] DisplayData(string device, int mode)
    {
        byte[] b = new byte[220];
        b[68] = 220;
        return EnumDisplaySettings(device, mode, b) ? b : null;
    }
    static int Num(byte[] data, int at)
    {
        return BitConverter.ToInt32(data, at);
    }
    static string ModeName(byte[] b)
    {
        return Num(b, 172) + " x " + Num(b, 176);
    }
    static byte[] FindMode(string device, string size)
    {
        byte[] best = null;
        for (int i = 0;; i++)
        {
            var b = DisplayData(device, i);
            if (b == null)
                break;
            if (ModeName(b) == size && Num(b, 168) == 32 && (Num(b, 180) & 2) == 0 &&
                (best == null || Num(b, 184) > Num(best, 184)))
                best = b;
        }
        if (best != null)
            BitConverter.GetBytes(0x5c0000).CopyTo(best, 72);
        return best;
    }
    byte[] previous;
    string device;
    void RestoreMode()
    {
        if (previous == null)
            return;
        var old = previous;
        previous = null;
        BitConverter.GetBytes(0x5c0000).CopyTo(old, 72);
        if (ChangeDisplaySettingsEx(device, old, IntPtr.Zero, 0, IntPtr.Zero) != 0 &&
            ChangeDisplaySettingsEx(device, null, IntPtr.Zero, 0, IntPtr.Zero) != 0)
            MessageBox.Show("Windows could not restore your previous display mode. Check Windows Display Settings.");
    }
    static Rectangle WindowBounds(Rectangle work, int w, int h, int style, int ex, uint dpi)
    {
        int[] rc = { 0, 0, w, h };
        AdjustWindowRectExForDpi(rc, style, false, ex, dpi);
        int dx = rc[2] - rc[0] - w, dy = rc[3] - rc[1] - h;
        double scale = Math.Min(1.0, Math.Min((work.Width - dx - 16.0) / w, (work.Height - dy - 16.0) / h));
        int width = (int)(w * scale) + dx, height = (int)(h * scale) + dy;
        return new Rectangle(work.X + (work.Width - width) / 2, work.Y + (work.Height - height) / 2, width, height);
    }
    static int WindowStyle(int style, bool windowed)
    {
        return windowed ? (style & 0x7fffffff) | 0xcf0000 : (style & ~0xcf0000) | int.MinValue;
    }
    void RunGame()
    {
        var screen = screens[mon.SelectedIndex];
        var target = screen.Bounds;
        var work = screen.WorkingArea;
        bool full = windowMode.SelectedIndex == 0, windowed = windowMode.SelectedIndex == 1;
        if (Running(true) != null || (!opened && Running(false) != null) ||
            Process.GetProcessesByName("PMR").Any(proc => String.Equals(proc.MainModule.FileName,
                                                                        Path.Combine(dir, "PMR.exe"),
                                                                        StringComparison.OrdinalIgnoreCase)))
            throw new Exception("Close the original game before starting a new session.");
        if (opened && full)
            throw new Exception("Close the fullscreen game before changing monitors.");
        if (res.SelectedIndex < 0)
            throw new Exception("Choose a supported resolution.");
        string[] dims = res.Text.Split(' ');
        int w = int.Parse(dims[0]), height = int.Parse(dims[2]);
        device = screen.DeviceName;
        if (!opened)
        {
            string session = PrepareSession(full && screen.Primary, player1.SelectedIndex);
            if (full && screen.Primary)
            {
                Save();
                Start(session, "");
                Close();
                return;
            }
            try
            {
                if (full && (w != target.Width || height != target.Height))
                {
                    var old = DisplayData(device, -1);
                    var mode = FindMode(device, w + " x " + height);
                    if (old == null || mode == null ||
                        ChangeDisplaySettingsEx(device, mode, IntPtr.Zero, 2, IntPtr.Zero) != 0)
                        throw new Exception("Fullscreen is unavailable at this resolution. Choose another resolution " +
                                            "or Borderless Window.");

                    if (ChangeDisplaySettingsEx(device, mode, IntPtr.Zero, 4, IntPtr.Zero) != 0)
                        throw new Exception("Windows could not switch to fullscreen.");
                    previous = old;
                    var current = DisplayData(device, -1);
                    if (current == null || ModeName(current) != ModeName(mode))
                        throw new Exception("Windows did not apply the selected resolution.");
                    target = new Rectangle(Num(current, 76), Num(current, 80), w, height);
                }
                Save();
                game = Start(session, "");
            }
            catch
            {
                RestoreMode();
                throw;
            }
        }
        Hide();
        int stable = 0, ticks = 0;
        var timer = new Timer { Interval = 200 };
        timer.Tick += delegate
        {
            game.Refresh();
            if (game.HasExited)
            {
                timer.Stop();
                RestoreMode();
                Close();
                return;
            }
            if (stable >= 15)
            {
                return;
            }
            if (++ticks > 180)
            {
                stable = 15;
                if (previous == null)
                {
                    timer.Stop();
                    Close();
                }
                MessageBox.Show("Could not verify the game window position.");
                return;
            }
            var h = game.MainWindowHandle;
            if (h == IntPtr.Zero)
                return;
            if (IsIconic(h))
                ShowWindow(h, 9);
            int style = GetWindowLong(h, -16), clean = WindowStyle(style, windowed);
            if (windowed)
                target = WindowBounds(work, w, height, clean, GetWindowLong(h, -20), GetDpiForWindow(h));
            int[] r = new int[4];
            GetWindowRect(h, r);
            if (style != clean || Rectangle.FromLTRB(r[0], r[1], r[2], r[3]) != target)
            {
                stable = 0;
                if (style != clean)
                    SetWindowLong(h, -16, clean);
                SetWindowPos(h, IntPtr.Zero, target.X, target.Y, target.Width, target.Height, 52);
            }
            else if (++stable >= 15)
            {
                if (previous != null)
                    timer.Interval = 900;
                else
                {
                    timer.Stop();
                    Close();
                }
            }
        };
        timer.Start();
    }
    [STAThread]
    static void Main(string[] args)
    {
        SetThreadDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            Prepare();
            using (var f = new Rally()) Application.Run(f);
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Rally Recharged");
        }
    }
}
