using System.Reflection;

namespace ODMCS.App.UI.Theme;

/// <summary>
/// Centralized hospital-oriented visual palette, typography, and WinForms control styling helpers.
/// </summary>
public static class OdmcsTheme
{
    public static readonly Color SidebarBg = ColorTranslator.FromHtml("#0F2942");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#183B5E");
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#0D9488");
    public static readonly Color CanvasBg = ColorTranslator.FromHtml("#F4F7FA");
    public static readonly Color CardBg = Color.White;
    public static readonly Color CardBorder = ColorTranslator.FromHtml("#DCE4EC");

    public static readonly Color Primary = ColorTranslator.FromHtml("#0D9488");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color Secondary = ColorTranslator.FromHtml("#1E40AF");
    public static readonly Color NeutralBtn = ColorTranslator.FromHtml("#475569");
    public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
    public static readonly Color Success = ColorTranslator.FromHtml("#15803D");

    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#475569");
    public static readonly Color GridHeaderBg = ColorTranslator.FromHtml("#1E3A5F");
    public static readonly Color GridAltRow = ColorTranslator.FromHtml("#F8FAFC");
    public static readonly Color GridSelection = ColorTranslator.FromHtml("#CCFBF1");

    public static readonly Font TitleFont = new("Segoe UI", 14.5F, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 10.5F, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font BodyBoldFont = new("Segoe UI", 9.5F, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 8.5F, FontStyle.Regular);

    public static Panel CreateCardPanel(Padding? padding = null)
    {
        var panel = new Panel
        {
            BackColor = CardBg,
            Padding = padding ?? new Padding(14),
            Margin = new Padding(0, 0, 0, 10)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    public static Button CreateButton(string text, Color backColor, int width = 120, int height = 34)
    {
        var btn = new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = BodyBoldFont,
            Width = width,
            Height = height,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        Font = BodyBoldFont,
        ForeColor = TextPrimary,
        AutoSize = true,
        Margin = new Padding(0, 6, 0, 2)
    };

    public static void StyleDataGridView(DataGridView grid)
    {
        // Enable DoubleBuffered via reflection to eliminate scrolling flicker on WinForms DataGridView.
        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(grid, true);

        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = ColorTranslator.FromHtml("#E2E8F0");
        grid.EnableHeadersVisualStyles = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 32;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridHeaderBg,
            ForeColor = Color.White,
            Font = BodyBoldFont,
            Padding = new Padding(6, 4, 6, 4),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.ColumnHeadersHeight = 36;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White,
            ForeColor = TextPrimary,
            Font = BodyFont,
            SelectionBackColor = GridSelection,
            SelectionForeColor = TextPrimary,
            Padding = new Padding(6, 2, 6, 2)
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridAltRow,
            ForeColor = TextPrimary,
            Font = BodyFont,
            SelectionBackColor = GridSelection,
            SelectionForeColor = TextPrimary,
            Padding = new Padding(6, 2, 6, 2)
        };
    }

    public static void ShowError(IWin32Window owner, string message, string title = "ODMCS Validation / Database Error")
        => MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void ShowInfo(IWin32Window owner, string message, string title = "ODMCS")
        => MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(IWin32Window owner, string message, string title = "Confirm Action")
        => MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
}
