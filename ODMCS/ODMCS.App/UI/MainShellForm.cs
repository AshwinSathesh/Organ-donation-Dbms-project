using ODMCS.App.Services;
using ODMCS.App.UI.Modules;
using ODMCS.App.UI.Modules.Module2;
using ODMCS.App.UI.Modules.Module3;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI;

/// <summary>
/// Main clinical WinForms shell hosting sidebar navigation and pluggable module UserControls.
/// </summary>
public sealed class MainShellForm : Form
{
    private readonly AppServices _services = new();
    private readonly Dictionary<string, Control> _moduleViews = [];
    private readonly Dictionary<string, Button> _navButtons = [];

    private Panel _sidebarNavPanel = null!;
    private Panel _contentHost = null!;
    private Label _headerTitle = null!;
    private Label _headerSubtitle = null!;
    private Label _dbBadge = null!;
    private Button _refreshBtn = null!;
    private string _activeRoute = "Overview";

    public MainShellForm()
    {
        Text = "ODMCS — Organ Donation Management & Coordination System (Modules 2 & 3)";
        Size = new Size(1340, 820);
        MinimumSize = new Size(1120, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = OdmcsTheme.CanvasBg;
        Font = OdmcsTheme.BodyFont;

        BuildShellLayout();
        RegisterModules();

        Shown += async (_, _) =>
        {
            await RefreshDbBadgeAsync();
            await NavigateToAsync("Overview");
        };
    }

    private void BuildShellLayout()
    {
        // Left Sidebar
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 250,
            BackColor = OdmcsTheme.SidebarBg
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 84,
            Padding = new Padding(16, 16, 16, 10),
            BackColor = ColorTranslator.FromHtml("#0A1E32")
        };
        var brandTitle = new Label
        {
            Text = "ODMCS",
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 32
        };
        var brandSub = new Label
        {
            Text = "Organ Donation & Coordination",
            Font = OdmcsTheme.SmallFont,
            ForeColor = ColorTranslator.FromHtml("#94A3B8"),
            Dock = DockStyle.Top,
            Height = 20
        };
        brandPanel.Controls.Add(brandSub);
        brandPanel.Controls.Add(brandTitle);

        _sidebarNavPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(10, 12, 10, 12)
        };

        var teamFooter = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Text = "Active: Modules 2 & 3\nDB: organ_donation_v2",
            Font = OdmcsTheme.SmallFont,
            ForeColor = ColorTranslator.FromHtml("#94A3B8"),
            Padding = new Padding(14, 6, 14, 6),
            BackColor = ColorTranslator.FromHtml("#0A1E32")
        };

        sidebar.Controls.Add(_sidebarNavPanel);
        sidebar.Controls.Add(brandPanel);
        sidebar.Controls.Add(teamFooter);

        // Right Main Area (Header + Content)
        var rightArea = new Panel { Dock = DockStyle.Fill };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = Color.White,
            Padding = new Padding(18, 12, 18, 10)
        };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(OdmcsTheme.CardBorder, 1);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var titleStack = new Panel { Dock = DockStyle.Fill };
        _headerTitle = new Label
        {
            Text = "ODMCS",
            Font = OdmcsTheme.TitleFont,
            ForeColor = OdmcsTheme.SidebarBg,
            Dock = DockStyle.Top,
            Height = 28
        };
        _headerSubtitle = new Label
        {
            Text = string.Empty,
            Font = OdmcsTheme.SmallFont,
            ForeColor = OdmcsTheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 20
        };
        titleStack.Controls.Add(_headerSubtitle);
        titleStack.Controls.Add(_headerTitle);

        var headerActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 340,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };

        _refreshBtn = OdmcsTheme.CreateButton("Refresh", OdmcsTheme.Primary, 95, 32);
        _refreshBtn.Click += async (_, _) => await RefreshActiveModuleAsync();

        _dbBadge = new Label
        {
            Text = "Checking MySQL...",
            Font = OdmcsTheme.SmallFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            Padding = new Padding(0, 8, 12, 0)
        };

        headerActions.Controls.Add(_refreshBtn);
        headerActions.Controls.Add(_dbBadge);

        header.Controls.Add(titleStack);
        header.Controls.Add(headerActions);

        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = OdmcsTheme.CanvasBg
        };

        rightArea.Controls.Add(_contentHost);
        rightArea.Controls.Add(header);

        Controls.Add(rightArea);
        Controls.Add(sidebar);
    }

    private void RegisterModules()
    {
        var overview = new OverviewControl(_services, route => _ = NavigateToAsync(route));
        var patients = new PatientManagementControl(_services, (route, patientId) => _ = NavigateToAsync(route, patientId));
        var donors = new DonorManagementControl(_services);
        var recipients = new RecipientManagementControl(_services);
        var bloodGroup = new BloodGroupTestingControl(_services);
        var hlaTesting = new HlaTestingControl(_services);
        var compatibility = new CompatibilityAssessmentControl(_services);

        AddNavSection("WORKSPACE");
        RegisterModule("Overview", "Clinical Overview", overview);

        AddNavSection("MODULE 2 • PATIENTS & REGISTRY");
        RegisterModule("Patients", "Patient Registry & Records", patients);
        RegisterModule("Donors", "Donor Management", donors);
        RegisterModule("Recipients", "Recipient Waiting List", recipients);

        AddNavSection("MODULE 3 • LAB & MATCHING");
        RegisterModule("BloodGroup", "Blood Group Testing", bloodGroup);
        RegisterModule("HlaTesting", "HLA Typing & Antibodies", hlaTesting);
        RegisterModule("Compatibility", "Compatibility Assessment", compatibility);

        // NOTE FOR TEAMMATES:
        // Add Module 1, 4, 5, 6, 7, and 8 UserControls (implementing IOdmcsModule) here using RegisterModule(...).
    }

    private void AddNavSection(string label)
    {
        var lbl = new Label
        {
            Text = label,
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#64748B"),
            Padding = new Padding(8, 10, 0, 2)
        };
        _sidebarNavPanel.Controls.Add(lbl);
        lbl.BringToFront();
    }

    private void RegisterModule(string routeKey, string navLabel, Control moduleControl)
    {
        moduleControl.Dock = DockStyle.Fill;
        _moduleViews[routeKey] = moduleControl;

        var btn = new Button
        {
            Text = $"  {navLabel}",
            Dock = DockStyle.Top,
            Height = 40,
            FlatStyle = FlatStyle.Flat,
            BackColor = OdmcsTheme.SidebarBg,
            ForeColor = Color.White,
            Font = OdmcsTheme.BodyFont,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 0, 2)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = OdmcsTheme.SidebarHover;
        btn.Click += async (_, _) => await NavigateToAsync(routeKey);

        _navButtons[routeKey] = btn;
        _sidebarNavPanel.Controls.Add(btn);
        btn.BringToFront();
    }

    private async Task NavigateToAsync(string routeKey, uint? focusPatientId = null)
    {
        if (!_moduleViews.TryGetValue(routeKey, out var control))
        {
            return;
        }

        _activeRoute = routeKey;
        foreach (var kv in _navButtons)
        {
            bool active = kv.Key == routeKey;
            kv.Value.BackColor = active ? OdmcsTheme.SidebarActive : OdmcsTheme.SidebarBg;
            kv.Value.Font = active ? OdmcsTheme.BodyBoldFont : OdmcsTheme.BodyFont;
        }

        if (focusPatientId.HasValue)
        {
            if (control is BloodGroupTestingControl bgCtrl)
            {
                bgCtrl.FocusPatient(focusPatientId.Value);
            }
            else if (control is HlaTestingControl hlaCtrl)
            {
                hlaCtrl.FocusPatient(focusPatientId.Value);
            }
        }

        _contentHost.SuspendLayout();
        _contentHost.Controls.Clear();
        _contentHost.Controls.Add(control);
        _contentHost.ResumeLayout();

        if (control is IOdmcsModule mod)
        {
            _headerTitle.Text = mod.ModuleTitle;
            _headerSubtitle.Text = mod.ModuleSubtitle;
            await mod.LoadDataAsync();
        }
    }

    private async Task RefreshActiveModuleAsync()
    {
        _refreshBtn.Enabled = false;
        try
        {
            await RefreshDbBadgeAsync();
            if (_moduleViews.TryGetValue(_activeRoute, out var ctrl) && ctrl is IOdmcsModule mod)
            {
                await mod.LoadDataAsync();
            }
        }
        finally
        {
            _refreshBtn.Enabled = true;
        }
    }

    private async Task RefreshDbBadgeAsync()
    {
        var (ok, msg) = await _services.Db.TestConnectionAsync();
        _dbBadge.Text = ok ? "● MySQL: organ_donation_v2" : $"● DB Offline: {msg}";
        _dbBadge.ForeColor = ok ? OdmcsTheme.Success : OdmcsTheme.Danger;
    }
}
