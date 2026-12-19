using WinUIExpand;

// The entry-point type and its namespace share the name "WinUIExpand", so an
// alias keeps the call unambiguous. The canonical chain it stands for is:
//   WinUIExpand.For(hwnd).UseFluentTheme(ThemeMode.System)
//              .AddXamlIslands().WithMicaBackdrop().Expand()
using Expand = WinUIExpand.WinUIExpand;

namespace WinFormsSample;

/// <summary>
/// Minimal before/after WinForms sample. Controls are built in code (no
/// Designer/resx) so the whole sample is two readable files.
/// Implicit usings supply System, System.Drawing and System.Windows.Forms.
/// </summary>
public sealed class MainForm : Form
{
    private readonly Label _statusLabel;

    // Keep the result for the form's lifetime: disposing it releases
    // whatever the expansion holds for the host window.
    private ExpandResult? _expansion;

    public MainForm()
    {
        Text = "WinUI Expand — WinForms Sample";
        Width = 960;
        Height = 600;
        MinimumSize = new Size(720, 460);
        StartPosition = FormStartPosition.CenterScreen;

        var header = new Label
        {
            Text = "WinUI Expand — WinForms\r\n" +
                   "Same form, before and after one Expand() call in OnLoad.",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12),
        };

        // ----- Before: plain, classic WinForms controls. -----
        var beforeStatus = new Label { Text = "Not clicked yet.", AutoSize = true };
        var classicButton = new Button { Text = "Classic button", AutoSize = true };
        classicButton.Click += (_, _) => beforeStatus.Text = "Classic button clicked.";

        var beforePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12),
        };
        beforePanel.Controls.Add(new Label
        {
            Text = "Stock controls, stock chrome, no backdrop.",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12),
        });
        beforePanel.Controls.Add(classicButton);
        beforePanel.Controls.Add(new TextBox
        {
            Text = "Classic text box",
            Width = 260,
            Margin = new Padding(0, 12, 0, 0),
        });
        beforePanel.Controls.Add(new CheckBox
        {
            Text = "Classic check box",
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0),
        });
        beforePanel.Controls.Add(beforeStatus);

        var beforeGroup = new GroupBox
        {
            Text = "Before — classic WinForms",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
        };
        beforeGroup.Controls.Add(beforePanel);

        // ----- After: Fluent-styled surface + XAML Island host placeholder. -----
        var afterStatus = new Label { Text = "Not clicked yet.", AutoSize = true };
        var fluentButton = new Button
        {
            Text = "Fluent accent button",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 103, 192),
            ForeColor = Color.White,
            Padding = new Padding(12, 4, 12, 4),
        };
        fluentButton.FlatAppearance.BorderSize = 0;
        fluentButton.Click += (_, _) => afterStatus.Text = "Fluent button clicked.";

        // Island host placeholder: a real WinUI control tree mounts inside
        // this Panel once AddXamlIslands() has run. It stays a plain
        // placeholder here so the sample needs no Windows App SDK XAML types.
        var islandHost = new Panel
        {
            Name = "IslandHost",
            Width = 340,
            Height = 150,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(239, 246, 252),
            Margin = new Padding(0, 16, 0, 0),
        };
        islandHost.Controls.Add(new Label
        {
            Text = "XAML Island host placeholder\r\nWinUI controls mount here",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(51, 82, 107),
        });

        var afterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12),
        };
        afterPanel.Controls.Add(new Label
        {
            Text = "Fluent theme (system), Mica backdrop, XAML Islands enabled.",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12),
        });
        afterPanel.Controls.Add(fluentButton);
        afterPanel.Controls.Add(islandHost);
        afterPanel.Controls.Add(afterStatus);

        var afterGroup = new GroupBox
        {
            Text = "After — WinUI Expand",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 0, 0, 0),
        };
        afterGroup.Controls.Add(afterPanel);

        _statusLabel = new Label
        {
            Text = "ExpandResult: (pending)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(245, 245, 245),
            Padding = new Padding(12, 0, 12, 0),
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(20),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

        layout.Controls.Add(header, 0, 0);
        layout.SetColumnSpan(header, 2);
        layout.Controls.Add(beforeGroup, 0, 1);
        layout.Controls.Add(afterGroup, 1, 1);
        layout.Controls.Add(_statusLabel, 0, 2);
        layout.SetColumnSpan(_statusLabel, 2);

        Controls.Add(layout);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // Expand as soon as the form has a handle, before the user interacts.
        // Passing the HWND is the Win32/WinForms entry point; WPF passes the
        // Application instead. Existing controls are themed in place — they
        // are not auto-converted to WinUI controls.
        try
        {
            _expansion = Expand.For(Handle)
                .UseFluentTheme(ThemeMode.System) // Light / Dark / System
                .AddXamlIslands()
                .WithMicaBackdrop()               // BackdropKind.Mica; Acrylic/MicaAlt/None are the alternatives
                .Expand();

            // Degradation is reported, never hidden: on Windows 10 the
            // status is Degraded and IsMicaActive is false, because Mica
            // needs Windows 11.
            _statusLabel.Text =
                $"ExpandResult: {_expansion.Status} — Mica active: {_expansion.IsMicaActive}, " +
                $"XAML Islands active: {_expansion.IsXamlIslandsActive} ({_expansion})";
        }
        catch (Exception ex)
        {
            // Degrade gracefully: classic WinForms styling still works on
            // machines where expansion is unavailable (e.g. pre-1809).
            _statusLabel.Text =
                $"Expansion unavailable, continuing classic: {ex.Message}";
        }
    }
}
