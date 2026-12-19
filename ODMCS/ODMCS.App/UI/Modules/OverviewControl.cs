using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules;

/// <summary>
/// Landing overview for Modules 2 & 3 with live database KPIs and workflow shortcuts.
/// </summary>
public sealed class OverviewControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;
    private readonly Action<string> _navigate;

    private readonly Dictionary<string, Label> _kpiValueLabels = [];
    private Label _dbStatusLabel = null!;

    public string ModuleTitle => "ODMCS — Modules 2 & 3 Clinical Workspace";
    public string ModuleSubtitle => "Patient, Donor & Recipient Management • Blood Group, HLA & Compatibility Assessment";

    public OverviewControl(AppServices services, Action<string> navigate)
    {
        _services = services;
        _navigate = navigate;
        BackColor = OdmcsTheme.CanvasBg;
        Font = OdmcsTheme.BodyFont;
        BuildLayout();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Top KPI grid (3x2 cards)
        var kpiGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            AutoSize = true
        };
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        kpiGrid.Controls.Add(CreateKpiCard("patients", "Registered Patients", "—", OdmcsTheme.SidebarBg), 0, 0);
        kpiGrid.Controls.Add(CreateKpiCard("donors", "Registered Donors", "—", OdmcsTheme.Secondary), 1, 0);
        kpiGrid.Controls.Add(CreateKpiCard("waiting", "Waiting Recipients", "—", OdmcsTheme.Warning), 2, 0);
        kpiGrid.Controls.Add(CreateKpiCard("blood", "Blood Group Tests", "—", OdmcsTheme.Primary), 0, 1);
        kpiGrid.Controls.Add(CreateKpiCard("pendingHla", "Pending HLA Reports", "—", OdmcsTheme.Danger), 1, 1);
        kpiGrid.Controls.Add(CreateKpiCard("doneHla", "Completed HLA Reports", "—", OdmcsTheme.Success), 2, 1);
        root.Controls.Add(kpiGrid, 0, 0);

        // Quick Workflow Card
        var workflowCard = OdmcsTheme.CreateCardPanel(new Padding(16));
        workflowCard.Dock = DockStyle.Fill;
        workflowCard.AutoSize = true;

        var wfStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        wfStack.Controls.Add(new Label
        {
            Text = "Parallel Clinical Workflow Shortcuts (Modules 2 & 3)",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true
        });
        wfStack.Controls.Add(new Label
        {
            Text = "Recipient registration & testing proceed independently from Donor registration until they converge at Compatibility Assessment.",
            Font = OdmcsTheme.BodyFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 12)
        });

        var btnFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
        btnFlow.Controls.Add(MakeNavShortcut("1. Patient Registry", "Patients", OdmcsTheme.SidebarBg));
        btnFlow.Controls.Add(MakeNavShortcut("2. Donor Registration", "Donors", OdmcsTheme.Secondary));
        btnFlow.Controls.Add(MakeNavShortcut("3. Recipient Waiting List", "Recipients", OdmcsTheme.PrimaryDark));
        btnFlow.Controls.Add(MakeNavShortcut("4. Blood Group Testing", "BloodGroup", OdmcsTheme.Primary));
        btnFlow.Controls.Add(MakeNavShortcut("5. HLA Typing & Antibodies", "HlaTesting", OdmcsTheme.Primary));
        btnFlow.Controls.Add(MakeNavShortcut("6. Compatibility Screener", "Compatibility", OdmcsTheme.Success));
        wfStack.Controls.Add(btnFlow);

        workflowCard.Controls.Add(wfStack);
        root.Controls.Add(workflowCard, 0, 1);

        // Team Architecture & DB Status Card
        var infoCard = OdmcsTheme.CreateCardPanel(new Padding(16));
        infoCard.Dock = DockStyle.Fill;

        var infoStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        infoStack.Controls.Add(new Label
        {
            Text = "Database & Group Integration Readiness",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true
        });
        _dbStatusLabel = new Label
        {
            Text = "Checking MySQL organ_donation_v2 connection...",
            Font = OdmcsTheme.BodyBoldFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 10)
        };
        var teamNotes = new Label
        {
            Text =
                "• All queries use parameterized ADO.NET (MySqlConnector) against organ_donation_v2.\n" +
                "• Mutual exclusion enforced: a Patient cannot be both a Donor and a Recipient.\n" +
                "• Modular UI architecture: each screen implements IOdmcsModule so teammates' Modules 1, 4, 5, 6, 7 & 8 can be plugged directly into MainShellForm.",
            Font = OdmcsTheme.BodyFont,
            ForeColor = OdmcsTheme.TextPrimary,
            AutoSize = true
        };
        infoStack.Controls.Add(_dbStatusLabel);
        infoStack.Controls.Add(teamNotes);
        infoCard.Controls.Add(infoStack);
        root.Controls.Add(infoCard, 0, 2);

        Controls.Add(root);
    }

    public async Task LoadDataAsync()
    {
        var (ok, msg) = await _services.Db.TestConnectionAsync();
        _dbStatusLabel.Text = ok ? $"Live Database: {msg}" : $"Database Error: {msg}";
        _dbStatusLabel.ForeColor = ok ? OdmcsTheme.Success : OdmcsTheme.Danger;

        if (!ok) return;

        try
        {
            Module23Metrics m = await _services.Lookups.GetOverviewMetricsAsync();
            _kpiValueLabels["patients"].Text = m.TotalPatients.ToString();
            _kpiValueLabels["donors"].Text = m.TotalDonors.ToString();
            _kpiValueLabels["waiting"].Text = m.WaitingRecipients.ToString();
            _kpiValueLabels["blood"].Text = m.BloodTestsRecorded.ToString();
            _kpiValueLabels["pendingHla"].Text = m.PendingHlaTests.ToString();
            _kpiValueLabels["doneHla"].Text = m.CompletedHlaTests.ToString();
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private Panel CreateKpiCard(string key, string title, string initialVal, Color accent)
    {
        var card = OdmcsTheme.CreateCardPanel(new Padding(14));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 10);
        card.Height = 96;

        var stripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };

        var valLabel = new Label
        {
            Text = initialVal,
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            ForeColor = accent,
            Dock = DockStyle.Top,
            Height = 40
        };
        var titleLabel = new Label
        {
            Text = title,
            Font = OdmcsTheme.BodyBoldFont,
            ForeColor = OdmcsTheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 24
        };

        _kpiValueLabels[key] = valLabel;
        content.Controls.Add(titleLabel);
        content.Controls.Add(valLabel);
        card.Controls.Add(content);
        card.Controls.Add(stripe);
        return card;
    }

    private Button MakeNavShortcut(string text, string routeKey, Color color)
    {
        var btn = OdmcsTheme.CreateButton(text, color, 180, 36);
        btn.Margin = new Padding(0, 0, 10, 8);
        btn.Click += (_, _) => _navigate(routeKey);
        return btn;
    }
}
