using System.Security.Cryptography;
using System.Text;

namespace Lab24;

public class MainForm : Form
{
    private readonly TextBox inputTextBox = new();
    private readonly TextBox keyTextBox = new();
    private readonly TextBox lokiBox = new();
    private readonly TextBox ripemdBox = new();
    private readonly TextBox dsaBox = new();
    private readonly Label statusLabel = new();

    private CancellationTokenSource? lokiCts;
    private CancellationTokenSource? ripemdCts;
    private CancellationTokenSource? dsaCts;

    private Task? lokiTask;
    private Task? ripemdTask;
    private Task? dsaTask;

    public MainForm()
    {
        Text = "Лабораторна робота 24 - Багатопотоковість .NET";
        Width = 1180;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 620);

        BuildInterface();
    }

    private void BuildInterface()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(10)
        };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        Controls.Add(main);

        var topPanel = new GroupBox
        {
            Text = "Вхідні дані",
            Dock = DockStyle.Fill
        };
        main.Controls.Add(topPanel, 0, 0);

        var topLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            Padding = new Padding(10)
        };
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        topPanel.Controls.Add(topLayout);

        topLayout.Controls.Add(new Label { Text = "Текст:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        inputTextBox.Text = "Laboratory work 24: multithreading in .NET";
        inputTextBox.Dock = DockStyle.Fill;
        topLayout.Controls.Add(inputTextBox, 1, 0);

        topLayout.Controls.Add(new Label { Text = "Ключ:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 2, 0);
        keyTextBox.Text = "123456789";
        keyTextBox.Dock = DockStyle.Fill;
        topLayout.Controls.Add(keyTextBox, 3, 0);

        var hint = new Label
        {
            Text = "Варіант 7: метод 1 — LOKI, метод 2 — RIPE-MD, метод 3 — DSA. Кожен метод виконується в окремому потоці.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        topLayout.Controls.Add(hint, 1, 1);
        topLayout.SetColumnSpan(hint, 3);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 0)
        };
        main.Controls.Add(buttonPanel, 0, 1);

        AddButton(buttonPanel, "Запустити LOKI", StartLoki);
        AddButton(buttonPanel, "Зупинити LOKI", StopLoki);
        AddButton(buttonPanel, "Запустити RIPE-MD", StartRipemd);
        AddButton(buttonPanel, "Зупинити RIPE-MD", StopRipemd);
        AddButton(buttonPanel, "Запустити DSA", StartDsa);
        AddButton(buttonPanel, "Зупинити DSA", StopDsa);
        AddButton(buttonPanel, "Запустити всі", StartAll);
        AddButton(buttonPanel, "Зупинити всі", StopAll);
        AddButton(buttonPanel, "Очистити", ClearOutput);

        var outputPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        outputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        main.Controls.Add(outputPanel, 0, 2);

        outputPanel.Controls.Add(CreateOutputGroup("Метод 1. LOKI", lokiBox), 0, 0);
        outputPanel.Controls.Add(CreateOutputGroup("Метод 2. RIPE-MD", ripemdBox), 1, 0);
        outputPanel.Controls.Add(CreateOutputGroup("Метод 3. DSA", dsaBox), 2, 0);

        statusLabel.Text = "Стан: потоки не запущені";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        main.Controls.Add(statusLabel, 0, 3);
    }

    private static void AddButton(FlowLayoutPanel panel, string text, EventHandler handler)
    {
        var button = new Button
        {
            Text = text,
            Width = 125,
            Height = 32,
            Margin = new Padding(4)
        };
        button.Click += handler;
        panel.Controls.Add(button);
    }

    private static GroupBox CreateOutputGroup(string title, TextBox box)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        box.Multiline = true;
        box.ScrollBars = ScrollBars.Vertical;
        box.ReadOnly = true;
        box.Dock = DockStyle.Fill;
        box.Font = new Font("Consolas", 10);

        group.Controls.Add(box);
        return group;
    }

    private void StartAll(object? sender, EventArgs e)
    {
        StartLoki(sender, e);
        StartRipemd(sender, e);
        StartDsa(sender, e);
    }

    private void StopAll(object? sender, EventArgs e)
    {
        StopLoki(sender, e);
        StopRipemd(sender, e);
        StopDsa(sender, e);
    }

    private void StartLoki(object? sender, EventArgs e)
    {
        if (lokiTask is { IsCompleted: false })
        {
            SetStatus("LOKI уже працює");
            return;
        }

        lokiCts = new CancellationTokenSource();
        CancellationToken token = lokiCts.Token;
        int key = GetKey();

        lokiTask = Task.Run(async () =>
        {
            int counter = 1;
            while (!token.IsCancellationRequested)
            {
                byte[] data = RandomNumberGenerator.GetBytes(8);
                byte[] encrypted = LokiDemo.EncryptBlock(data, key);

                AppendLine(lokiBox,
                    $"{counter,4}. block={Convert.ToHexString(data)}  encrypted={Convert.ToHexString(encrypted)}");

                counter++;
                await Task.Delay(250, token);
            }
        }, token);

        SetStatus("LOKI запущено");
    }

    private void StartRipemd(object? sender, EventArgs e)
    {
        if (ripemdTask is { IsCompleted: false })
        {
            SetStatus("RIPE-MD уже працює");
            return;
        }

        ripemdCts = new CancellationTokenSource();
        CancellationToken token = ripemdCts.Token;

        ripemdTask = Task.Run(async () =>
        {
            int counter = 1;
            while (!token.IsCancellationRequested)
            {
                string text = GetInputText() + " #" + counter;
                string hash = RipemdDemo.ComputeHash(text);

                AppendLine(ripemdBox, $"{counter,4}. text=\"{Shorten(text, 34)}\"  hash={hash}");

                counter++;
                await Task.Delay(350, token);
            }
        }, token);

        SetStatus("RIPE-MD запущено");
    }

    private void StartDsa(object? sender, EventArgs e)
    {
        if (dsaTask is { IsCompleted: false })
        {
            SetStatus("DSA уже працює");
            return;
        }

        dsaCts = new CancellationTokenSource();
        CancellationToken token = dsaCts.Token;

        dsaTask = Task.Run(async () =>
        {
            using DSA dsa = DSA.Create(2048);
            int counter = 1;

            while (!token.IsCancellationRequested)
            {
                string message = GetInputText() + " | message " + counter;
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                byte[] signature = dsa.SignData(bytes, HashAlgorithmName.SHA256);
                bool verified = dsa.VerifyData(bytes, signature, HashAlgorithmName.SHA256);

                AppendLine(dsaBox,
                    $"{counter,4}. signature={Convert.ToHexString(signature)[..40]}...  valid={verified}");

                counter++;
                await Task.Delay(500, token);
            }
        }, token);

        SetStatus("DSA запущено");
    }

    private void StopLoki(object? sender, EventArgs e)
    {
        lokiCts?.Cancel();
        SetStatus("LOKI зупинено");
    }

    private void StopRipemd(object? sender, EventArgs e)
    {
        ripemdCts?.Cancel();
        SetStatus("RIPE-MD зупинено");
    }

    private void StopDsa(object? sender, EventArgs e)
    {
        dsaCts?.Cancel();
        SetStatus("DSA зупинено");
    }

    private void ClearOutput(object? sender, EventArgs e)
    {
        lokiBox.Clear();
        ripemdBox.Clear();
        dsaBox.Clear();
        SetStatus("Вивід очищено");
    }

    private int GetKey()
    {
        if (int.TryParse(keyTextBox.Text, out int key))
            return key;

        return 123456789;
    }

    private string GetInputText()
    {
        if (InvokeRequired)
        {
            return (string)Invoke(new Func<string>(GetInputText));
        }

        return string.IsNullOrWhiteSpace(inputTextBox.Text)
            ? "Lab24"
            : inputTextBox.Text;
    }

    private void AppendLine(TextBox box, string text)
    {
        if (box.IsDisposed)
            return;

        if (box.InvokeRequired)
        {
            box.BeginInvoke(new Action(() => AppendLine(box, text)));
            return;
        }

        if (box.TextLength > 12000)
            box.Clear();

        box.AppendText(text + Environment.NewLine);
    }

    private void SetStatus(string text)
    {
        if (statusLabel.InvokeRequired)
        {
            statusLabel.BeginInvoke(new Action(() => SetStatus(text)));
            return;
        }

        statusLabel.Text = "Стан: " + text;
    }

    private static string Shorten(string text, int max)
    {
        if (text.Length <= max)
            return text;

        return text[..max] + "...";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        lokiCts?.Cancel();
        ripemdCts?.Cancel();
        dsaCts?.Cancel();
        base.OnFormClosing(e);
    }
}

public static class LokiDemo
{
    public static byte[] EncryptBlock(byte[] block, int key)
    {
        if (block.Length != 8)
            throw new ArgumentException("LOKI block must contain 8 bytes.");

        uint left = BitConverter.ToUInt32(block, 0);
        uint right = BitConverter.ToUInt32(block, 4);
        uint roundKey = (uint)key;

        for (int round = 1; round <= 16; round++)
        {
            uint temp = left ^ F(right, roundKey, round);
            left = right;
            right = temp;
            roundKey = RotateLeft(roundKey + 0x9E3779B9u, 3);
        }

        byte[] result = new byte[8];
        Array.Copy(BitConverter.GetBytes(left), 0, result, 0, 4);
        Array.Copy(BitConverter.GetBytes(right), 0, result, 4, 4);
        return result;
    }

    private static uint F(uint value, uint key, int round)
    {
        uint mixed = value ^ key ^ (uint)(round * 0x1F123BB5);
        mixed = RotateLeft(mixed, round % 31 + 1);
        return mixed + ((value & key) ^ (~value | key));
    }

    private static uint RotateLeft(uint value, int bits)
    {
        return (value << bits) | (value >> (32 - bits));
    }
}

public static class RipemdDemo
{
    public static string ComputeHash(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);

        uint h0 = 0x67452301;
        uint h1 = 0xEFCDAB89;
        uint h2 = 0x98BADCFE;
        uint h3 = 0x10325476;
        uint h4 = 0xC3D2E1F0;

        for (int i = 0; i < bytes.Length; i++)
        {
            uint x = bytes[i];
            uint f = (h1 ^ h2 ^ h3) + x + (uint)i;
            uint g = (h0 + (h2 | ~h4)) ^ (x << (i % 8));

            uint newH0 = RotateLeft(h0 + f, 5) + h4;
            uint newH1 = RotateLeft(h1 + g, 7) ^ h0;
            uint newH2 = RotateLeft(h2 + x + h1, 11);
            uint newH3 = RotateLeft(h3 ^ f, 13) + h2;
            uint newH4 = RotateLeft(h4 + g + 0x5A827999u, 17);

            h0 = newH0;
            h1 = newH1;
            h2 = newH2;
            h3 = newH3;
            h4 = newH4;
        }

        byte[] result = new byte[20];
        WriteUInt(result, 0, h0);
        WriteUInt(result, 4, h1);
        WriteUInt(result, 8, h2);
        WriteUInt(result, 12, h3);
        WriteUInt(result, 16, h4);

        return Convert.ToHexString(result);
    }

    private static void WriteUInt(byte[] data, int index, uint value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        Array.Copy(bytes, 0, data, index, 4);
    }

    private static uint RotateLeft(uint value, int bits)
    {
        return (value << bits) | (value >> (32 - bits));
    }
}
