using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module3;

/// <summary>
/// Module 3C: Donor-Recipient Compatibility Assessment & Waiting-List Screening Engine.
/// Evaluates ABO/Rh compatibility, HLA allele matches, and Donor-Specific Antibody (DSA) risk.
/// </summary>
public sealed class CompatibilityAssessmentControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;

    private ComboBox _donorCombo = null!;
    private ComboBox _recipientCombo = null!;
    private ComboBox _organFilterCombo = null!;
    private Label _donorInfoLabel = null!;
    private Label _recipientInfoLabel = null!;

    private TabControl _resultTabs = null!;
    private Panel _verdictBanner = null!;
    private Label _verdictLabel = null!;
    private Label _scoreLabel = null!;
    private ProgressBar _scoreBar = null!;
    private Label _aboLabel = null!;
    private Label _rhLabel = null!;
    private Label _dsaLabel = null!;
    private DataGridView _donorAllelesGrid = null!;
    private DataGridView _recipAllelesGrid = null!;
    private DataGridView _recipAntibodyGrid = null!;
    private DataGridView _screeningGrid = null!;

    private List<DonorRecord> _donors = [];
    private List<RecipientRecord> _recipients = [];
    private List<RecipientScreeningRow> _screeningRows = [];
    private CompatibilityReport? _lastReport;

    public string ModuleTitle => "Compatibility Assessment & Crossmatch Screening";
    public string ModuleSubtitle => "Module 3 • Evaluate ABO/Rh compatibility, HLA allele matching, and DSA antibody risk (academic clinical support)";

    public CompatibilityAssessmentControl(AppServices services)
    {
        _services = services;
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
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Top Selector Card
        var selectorCard = OdmcsTheme.CreateCardPanel(new Padding(12));
        selectorCard.Dock = DockStyle.Fill;
        selectorCard.AutoSize = true;

        var selectorGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            AutoSize = true
        };
        selectorGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
        selectorGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
        selectorGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));

        _donorCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _donorCombo.SelectedIndexChanged += async (_, _) => await UpdateDonorSummaryAsync();

        _recipientCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _recipientCombo.SelectedIndexChanged += (_, _) => UpdateRecipientSummary();

        _organFilterCombo = new ComboBox { Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
        _organFilterCombo.Items.AddRange(["All", "Kidney", "Liver", "Heart", "Lung", "Pancreas", "Cornea"]);
        _organFilterCombo.SelectedIndex = 0;

        _donorInfoLabel = new Label { Text = "Select a donor.", Font = OdmcsTheme.SmallFont, ForeColor = OdmcsTheme.TextMuted, AutoSize = true, MaximumSize = new Size(360, 0) };
        _recipientInfoLabel = new Label { Text = "Select a recipient.", Font = OdmcsTheme.SmallFont, ForeColor = OdmcsTheme.TextMuted, AutoSize = true, MaximumSize = new Size(360, 0) };

        var donorBox = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        donorBox.Controls.Add(OdmcsTheme.CreateFieldLabel("Donor *"));
        donorBox.Controls.Add(_donorCombo);
        _donorCombo.Width = 340;
        donorBox.Controls.Add(_donorInfoLabel);

        var recipBox = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        recipBox.Controls.Add(OdmcsTheme.CreateFieldLabel("Recipient *"));
        recipBox.Controls.Add(_recipientCombo);
        _recipientCombo.Width = 340;
        recipBox.Controls.Add(_recipientInfoLabel);

        var actionBox = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        var assessBtn = OdmcsTheme.CreateButton("Assess Pair", OdmcsTheme.Primary, 210, 34);
        assessBtn.Click += async (_, _) => await AssessSelectedPairAsync();
        var screenBtn = OdmcsTheme.CreateButton("Screen All Recipients", OdmcsTheme.Secondary, 210, 34);
        screenBtn.Margin = new Padding(0, 6, 0, 6);
        screenBtn.Click += async (_, _) => await ScreenAllRecipientsAsync();
        var exportBtn = OdmcsTheme.CreateButton("Export Summary (.txt)", OdmcsTheme.NeutralBtn, 210, 30);
        exportBtn.Click += (_, _) => ExportCurrentReport();

        var filterLine = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        filterLine.Controls.Add(new Label { Text = "Organ Filter:", Font = OdmcsTheme.SmallFont, AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        filterLine.Controls.Add(_organFilterCombo);

        actionBox.Controls.Add(assessBtn);
        actionBox.Controls.Add(screenBtn);
        actionBox.Controls.Add(exportBtn);
        actionBox.Controls.Add(filterLine);

        selectorGrid.Controls.Add(donorBox, 0, 0);
        selectorGrid.Controls.Add(recipBox, 1, 0);
        selectorGrid.Controls.Add(actionBox, 2, 0);
        selectorCard.Controls.Add(selectorGrid);
        root.Controls.Add(selectorCard, 0, 0);

        // Tabs: Pairwise Report & Batch Screening
        _resultTabs = new TabControl { Dock = DockStyle.Fill };
        var pairTab = new TabPage("Pairwise Compatibility Report") { BackColor = OdmcsTheme.CanvasBg, Padding = new Padding(8) };
        var batchTab = new TabPage("Waiting-List Screening Matrix") { BackColor = OdmcsTheme.CanvasBg, Padding = new Padding(8) };

        BuildPairTab(pairTab);
        BuildBatchTab(batchTab);

        _resultTabs.TabPages.Add(pairTab);
        _resultTabs.TabPages.Add(batchTab);
        root.Controls.Add(_resultTabs, 0, 1);

        // Clinical disclaimer footer
        var disclaimer = new Label
        {
            Text = "Note: ODMCS is an academic information management prototype. Final clinical organ suitability and allocation decisions must be authorized by qualified transplant specialists under applicable regulations.",
            Font = OdmcsTheme.SmallFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            Padding = new Padding(2, 6, 2, 0)
        };
        root.Controls.Add(disclaimer, 0, 2);

        Controls.Add(root);
    }

    private void BuildPairTab(TabPage tab)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Summary Banner Card
        _verdictBanner = OdmcsTheme.CreateCardPanel(new Padding(14));
        _verdictBanner.Dock = DockStyle.Fill;
        _verdictBanner.AutoSize = true;

        var bannerLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, AutoSize = true };
        bannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75));
        bannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        _verdictLabel = new Label
        {
            Text = "Select a Donor and Recipient, then click 'Assess Pair'.",
            Font = OdmcsTheme.TitleFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true
        };
        _scoreLabel = new Label
        {
            Text = "Match Score: —",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Anchor = AnchorStyles.Right
        };
        _scoreBar = new ProgressBar { Width = 220, Height = 18, Minimum = 0, Maximum = 100, Anchor = AnchorStyles.Right };

        _aboLabel = new Label { Text = "ABO Compatibility: —", Font = OdmcsTheme.BodyBoldFont, AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
        _rhLabel = new Label { Text = "Rh Compatibility: —", Font = OdmcsTheme.BodyFont, AutoSize = true, Padding = new Padding(0, 2, 0, 0) };
        _dsaLabel = new Label { Text = "DSA Antibody Check: —", Font = OdmcsTheme.BodyBoldFont, AutoSize = true, MaximumSize = new Size(800, 0), Padding = new Padding(0, 4, 0, 0) };

        bannerLayout.Controls.Add(_verdictLabel, 0, 0);
        bannerLayout.Controls.Add(_scoreLabel, 1, 0);
        bannerLayout.Controls.Add(_aboLabel, 0, 1);
        bannerLayout.Controls.Add(_scoreBar, 1, 1);
        bannerLayout.Controls.Add(_rhLabel, 0, 2);
        bannerLayout.Controls.Add(_dsaLabel, 0, 3);
        bannerLayout.SetColumnSpan(_dsaLabel, 2);

        _verdictBanner.Controls.Add(bannerLayout);
        layout.Controls.Add(_verdictBanner, 0, 0);

        // 3 Detail Grids side by side
        var grids = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        _donorAllelesGrid = new DataGridView { Dock = DockStyle.Fill };
        _recipAllelesGrid = new DataGridView { Dock = DockStyle.Fill };
        _recipAntibodyGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_donorAllelesGrid);
        OdmcsTheme.StyleDataGridView(_recipAllelesGrid);
        OdmcsTheme.StyleDataGridView(_recipAntibodyGrid);

        grids.Controls.Add(WrapGroup("Donor HLA Typing Alleles", _donorAllelesGrid), 0, 0);
        grids.Controls.Add(WrapGroup("Recipient HLA Typing Alleles", _recipAllelesGrid), 1, 0);
        grids.Controls.Add(WrapGroup("Recipient HLA Antibodies (MFI)", _recipAntibodyGrid), 2, 0);

        layout.Controls.Add(grids, 0, 1);
        tab.Controls.Add(layout);
    }

    private void BuildBatchTab(TabPage tab)
    {
        var card = OdmcsTheme.CreateCardPanel(new Padding(10));
        card.Dock = DockStyle.Fill;

        _screeningGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_screeningGrid);
        _screeningGrid.CellDoubleClick += async (_, _) => await OpenScreenedRecipientPairAsync();
        _screeningGrid.CellFormatting += OnScreeningCellFormatting;
        card.Controls.Add(_screeningGrid);
        tab.Controls.Add(card);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            _donors = await _services.Donors.SearchDonorsAsync();
            _recipients = await _services.Recipients.SearchRecipientsAsync();

            _donorCombo.DataSource = _donors.Select(d => new DonorDropdownItem(d)).ToList();
            _recipientCombo.DataSource = _recipients.Select(r => new RecipientDropdownItem(r)).ToList();

            await UpdateDonorSummaryAsync();
            UpdateRecipientSummary();
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task UpdateDonorSummaryAsync()
    {
        if (_donorCombo.SelectedItem is not DonorDropdownItem item)
        {
            _donorInfoLabel.Text = "No donors available.";
            return;
        }
        var d = item.Donor;
        var organs = await _services.Compatibility.GetDonorOrgansAsync(d.DonorId);
        var organText = organs.Count > 0
            ? string.Join(", ", organs.Select(o => $"{o.OrganType} ({o.OrganStatus})"))
            : "No organs logged yet";
        _donorInfoLabel.Text = $"Blood: {d.LatestBloodGroup}  |  Hospital: {d.HospitalName}\nOrgans: {organText}";
    }

    private void UpdateRecipientSummary()
    {
        if (_recipientCombo.SelectedItem is not RecipientDropdownItem item)
        {
            _recipientInfoLabel.Text = "No recipients available.";
            return;
        }
        var r = item.Recipient;
        _recipientInfoLabel.Text = $"Blood: {r.LatestBloodGroup}  |  Needs: {r.RequiredOrgan} ({r.WaitingListStatus})\nHospital: {r.HospitalName}";
    }

    private async Task AssessSelectedPairAsync()
    {
        if (_donorCombo.SelectedItem is not DonorDropdownItem dItem ||
            _recipientCombo.SelectedItem is not RecipientDropdownItem rItem)
        {
            OdmcsTheme.ShowError(this, "Please select both a Donor and a Recipient.");
            return;
        }

        try
        {
            var report = await _services.Compatibility.EvaluateCompatibilityAsync(dItem.Donor, rItem.Recipient);
            RenderReport(report);
            _resultTabs.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void RenderReport(CompatibilityReport report)
    {
        _lastReport = report;
        _verdictLabel.Text = report.OverallVerdict;
        _verdictLabel.ForeColor = report.RiskLevel switch
        {
            "Low" => OdmcsTheme.Success,
            "Moderate" => OdmcsTheme.Warning,
            "High" or "Incompatible" => OdmcsTheme.Danger,
            _ => OdmcsTheme.TextMuted
        };

        _scoreLabel.Text = $"Match Score: {report.MatchScore} / 100";
        _scoreBar.Value = report.MatchScore;

        _aboLabel.Text = $"ABO: {report.AboEvaluation}  [Donor: {report.DonorBloodType} | Recipient: {report.RecipientBloodType}]";
        _aboLabel.ForeColor = report.IsAboCompatible ? OdmcsTheme.Success : OdmcsTheme.Danger;
        _rhLabel.Text = $"Rh: {report.RhEvaluation}   |   HLA Shared Alleles Matched: {report.MatchedAlleleCount} / {report.SharedTypedPositions}";

        _dsaLabel.Text = report.DsaWarnings.Count > 0
            ? $"DSA Warning: {string.Join("  •  ", report.DsaWarnings)}"
            : "DSA Antibody Check: Clear (no donor-specific HLA antibodies flagged).";
        _dsaLabel.ForeColor = report.DsaWarnings.Count > 0 ? OdmcsTheme.Danger : OdmcsTheme.Success;

        _donorAllelesGrid.DataSource = report.DonorAlleles.Select(a => new
        {
            a.HlaLocus,
            Pos = a.AllelePosition,
            a.ReportedAllele
        }).ToList();

        _recipAllelesGrid.DataSource = report.RecipientAlleles.Select(a => new
        {
            a.HlaLocus,
            Pos = a.AllelePosition,
            a.ReportedAllele
        }).ToList();

        _recipAntibodyGrid.DataSource = report.RecipientAntibodies.Select(a => new
        {
            a.TargetAntigen,
            a.MeasurementName,
            a.MeasuredValue
        }).ToList();
    }

    private async Task ScreenAllRecipientsAsync()
    {
        if (_donorCombo.SelectedItem is not DonorDropdownItem dItem)
        {
            OdmcsTheme.ShowError(this, "Please select a Donor first.");
            return;
        }

        try
        {
            var organFilter = _organFilterCombo.SelectedItem?.ToString();
            _screeningRows = await _services.Compatibility.ScreenAllRecipientsForDonorAsync(
                dItem.Donor,
                _recipients,
                organFilter);

            _screeningGrid.DataSource = _screeningRows.Select(s => new
            {
                s.RecipientId,
                s.RecipientName,
                s.HospitalName,
                s.RequiredOrgan,
                s.WaitingListStatus,
                s.BloodType,
                ABO = s.AboCompatible ? "Compatible" : "Mismatch",
                HLA = s.HlaMatchSummary,
                s.DsaRisk,
                Score = s.MatchScore,
                s.OverallVerdict
            }).ToList();

            _resultTabs.SelectedIndex = 1;
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task OpenScreenedRecipientPairAsync()
    {
        if (_screeningGrid.CurrentRow is null || _screeningGrid.CurrentRow.Index < 0 || _screeningGrid.CurrentRow.Index >= _screeningRows.Count)
        {
            return;
        }

        var selected = _screeningRows[_screeningGrid.CurrentRow.Index];
        var match = (_recipientCombo.DataSource as List<RecipientDropdownItem>)?.FirstOrDefault(x => x.Recipient.RecipientId == selected.RecipientId);
        if (match is not null)
        {
            _recipientCombo.SelectedItem = match;
            await AssessSelectedPairAsync();
        }
    }

    private void ExportCurrentReport()
    {
        if (_lastReport is null)
        {
            OdmcsTheme.ShowInfo(this, "Run 'Assess Pair' first to generate a compatibility report to export.");
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Title = "Export Compatibility Assessment Summary",
            Filter = "Text Report (*.txt)|*.txt",
            FileName = $"ODMCS_Compatibility_Donor{_lastReport.Donor.DonorId}_Recipient{_lastReport.Recipient.RecipientId}.txt"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var lines = new List<string>
        {
            "ODMCS — COMPATIBILITY ASSESSMENT REPORT",
            $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
            "------------------------------------------------------------",
            $"Donor: #{_lastReport.Donor.DonorId} {_lastReport.Donor.PatientName} ({_lastReport.Donor.HospitalName}) | Blood: {_lastReport.DonorBloodType}",
            $"Recipient: #{_lastReport.Recipient.RecipientId} {_lastReport.Recipient.PatientName} ({_lastReport.Recipient.HospitalName}) | Needs: {_lastReport.Recipient.RequiredOrgan} | Blood: {_lastReport.RecipientBloodType}",
            $"Verdict: {_lastReport.OverallVerdict}",
            $"Match Score: {_lastReport.MatchScore} / 100",
            $"ABO Evaluation: {_lastReport.AboEvaluation}",
            $"Rh Evaluation: {_lastReport.RhEvaluation}",
            $"HLA Match: {_lastReport.MatchedAlleleCount}/{_lastReport.SharedTypedPositions} shared alleles",
            $"DSA Warnings: {(_lastReport.DsaWarnings.Count > 0 ? string.Join("; ", _lastReport.DsaWarnings) : "None")}",
            "------------------------------------------------------------",
            "Donor Alleles: " + string.Join(", ", _lastReport.DonorAlleles.Select(a => $"{a.HlaLocus}:{a.ReportedAllele}")),
            "Recipient Alleles: " + string.Join(", ", _lastReport.RecipientAlleles.Select(a => $"{a.HlaLocus}:{a.ReportedAllele}")),
            "",
            "Disclaimer: Academic prototype report. Clinical allocation remains under authorized medical professionals."
        };
        File.WriteAllLines(sfd.FileName, lines);
        OdmcsTheme.ShowInfo(this, $"Report saved to:\n{sfd.FileName}");
    }

    private static void OnScreeningCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.Value is null) return;
        var col = grid.Columns[e.ColumnIndex].Name;
        var val = e.Value.ToString() ?? string.Empty;
        if (col == "ABO")
        {
            e.CellStyle!.Font = OdmcsTheme.BodyBoldFont;
            e.CellStyle.ForeColor = val == "Compatible" ? OdmcsTheme.Success : OdmcsTheme.Danger;
        }
        else if (col == "OverallVerdict")
        {
            e.CellStyle!.Font = OdmcsTheme.BodyBoldFont;
            e.CellStyle.ForeColor = val.StartsWith("COMPATIBLE") ? OdmcsTheme.Success
                : val.StartsWith("CAUTION") ? OdmcsTheme.Warning
                : val.StartsWith("INCOMPATIBLE") ? OdmcsTheme.Danger
                : OdmcsTheme.TextMuted;
        }
    }

    private static GroupBox WrapGroup(string title, DataGridView grid)
    {
        var box = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            Padding = new Padding(6)
        };
        box.Controls.Add(grid);
        return box;
    }

    private sealed class DonorDropdownItem(DonorRecord donor)
    {
        public DonorRecord Donor { get; } = donor;
        public override string ToString() => $"Donor #{Donor.DonorId} — {Donor.PatientName} ({Donor.LatestBloodGroup})";
    }

    private sealed class RecipientDropdownItem(RecipientRecord recipient)
    {
        public RecipientRecord Recipient { get; } = recipient;
        public override string ToString() => $"Recipient #{Recipient.RecipientId} — {Recipient.PatientName} [{Recipient.RequiredOrgan}, {Recipient.WaitingListStatus}]";
    }
}
