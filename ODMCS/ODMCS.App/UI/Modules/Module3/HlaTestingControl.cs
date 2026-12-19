using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module3;

/// <summary>
/// Module 3B: Master-Detail HLA Examination Manager (hla_test, hla_typing_result, hla_antibody_result).
/// </summary>
public sealed class HlaTestingControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;

    // Filter controls
    private TextBox _searchBox = null!;
    private ComboBox _statusFilterCombo = null!;
    private ComboBox _roleFilterCombo = null!;

    // Master HLA Test grid & form
    private DataGridView _testGrid = null!;
    private Label _testFormTitle = null!;
    private ComboBox _patientCombo = null!;
    private DateTimePicker _collectedPicker = null!;
    private DateTimePicker _reportedPicker = null!;
    private ComboBox _methodCombo = null!;
    private TextBox _labRefBox = null!;
    private Button _saveTestBtn = null!;
    private Button _deleteTestBtn = null!;

    // Detail Tabs: Typing Results & Antibody Results
    private Label _selectedTestBanner = null!;
    private TabControl _detailTabs = null!;

    // Typing tab controls
    private DataGridView _typingGrid = null!;
    private ComboBox _locusCombo = null!;
    private ComboBox _allelePosCombo = null!;
    private TextBox _alleleValueBox = null!;
    private Button _saveTypingBtn = null!;
    private Button _deleteTypingBtn = null!;

    // Antibody tab controls
    private DataGridView _antibodyGrid = null!;
    private TextBox _antigenBox = null!;
    private ComboBox _measurementCombo = null!;
    private NumericUpDown _measuredValueInput = null!;
    private Button _saveAntibodyBtn = null!;
    private Button _deleteAntibodyBtn = null!;

    private List<PatientOption> _patients = [];
    private List<HlaTestRecord> _testRows = [];
    private List<HlaTypingResultRecord> _typingRows = [];
    private List<HlaAntibodyResultRecord> _antibodyRows = [];

    private ulong? _selectedHlaTestId;
    private ulong? _selectedTypingId;
    private ulong? _selectedAntibodyId;
    private uint? _pendingPatientFocusId;

    public string ModuleTitle => "HLA Testing, Typing & Antibody Screening";
    public string ModuleSubtitle => "Module 3 • Manage HLA examinations, allele typing (Positions 1 & 2), and antibody MFI results";

    public HlaTestingControl(AppServices services)
    {
        _services = services;
        BackColor = OdmcsTheme.CanvasBg;
        Font = OdmcsTheme.BodyFont;
        BuildLayout();
    }

    public void FocusPatient(uint patientId)
    {
        _pendingPatientFocusId = patientId;
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Filter bar
        var filterCard = OdmcsTheme.CreateCardPanel(new Padding(12, 8, 12, 8));
        filterCard.Dock = DockStyle.Fill;
        filterCard.AutoSize = true;
        var filterFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        _searchBox = new TextBox { Width = 210, PlaceholderText = "Patient, lab ref, method, ID..." };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDataAsync();
            }
        };
        _statusFilterCombo = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
        _statusFilterCombo.Items.AddRange(["All", "Pending", "Reported"]);
        _statusFilterCombo.SelectedIndex = 0;

        _roleFilterCombo = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
        _roleFilterCombo.Items.AddRange(["All", "Donor", "Recipient"]);
        _roleFilterCombo.SelectedIndex = 0;

        var searchBtn = OdmcsTheme.CreateButton("Filter", OdmcsTheme.Primary, 86, 30);
        searchBtn.Click += async (_, _) => await LoadDataAsync();
        var resetBtn = OdmcsTheme.CreateButton("Reset", OdmcsTheme.NeutralBtn, 76, 30);
        resetBtn.Click += async (_, _) =>
        {
            _searchBox.Clear();
            _statusFilterCombo.SelectedIndex = 0;
            _roleFilterCombo.SelectedIndex = 0;
            await LoadDataAsync();
        };

        filterFlow.Controls.Add(WrapFilter("Search:", _searchBox));
        filterFlow.Controls.Add(WrapFilter("Report Status:", _statusFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Role:", _roleFilterCombo));
        filterFlow.Controls.Add(searchBtn);
        filterFlow.Controls.Add(resetBtn);
        filterCard.Controls.Add(filterFlow);
        root.Controls.Add(filterCard, 0, 0);

        // Main Split: Left (HLA Test Master Grid + Form), Right (Typing & Antibody Details)
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var leftHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 6, 0) };
        var rightHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0) };

        BuildMasterPane(leftHost);
        BuildDetailPane(rightHost);

        split.Controls.Add(leftHost, 0, 0);
        split.Controls.Add(rightHost, 1, 0);

        root.Controls.Add(split, 0, 1);
        Controls.Add(root);
    }

    private void BuildMasterPane(Panel panel)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        var gridCard = OdmcsTheme.CreateCardPanel(new Padding(10));
        gridCard.Dock = DockStyle.Fill;
        _testGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_testGrid);
        _testGrid.SelectionChanged += async (_, _) => await OnTestSelectionChangedAsync();
        _testGrid.CellFormatting += OnMasterCellFormatting;
        gridCard.Controls.Add(_testGrid);

        var formCard = OdmcsTheme.CreateCardPanel(new Padding(12));
        formCard.Dock = DockStyle.Fill;
        var formStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        _testFormTitle = new Label
        {
            Text = "Create New HLA Examination",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true
        };

        _patientCombo = new ComboBox { Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };
        _collectedPicker = new DateTimePicker
        {
            Width = 340,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = DateTime.Now
        };
        _reportedPicker = new DateTimePicker
        {
            Width = 340,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowCheckBox = true,
            Checked = false
        };
        _methodCombo = new ComboBox { Width = 340, DropDownStyle = ComboBoxStyle.DropDown };
        _methodCombo.Items.AddRange(["Molecular typing", "Single-antigen bead assay", "PCR-SSP", "Next-generation sequencing"]);
        _methodCombo.SelectedIndex = 0;

        _labRefBox = new TextBox { Width = 340, PlaceholderText = "e.g. LAB-HLA-2026-301" };

        var btnRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        _saveTestBtn = OdmcsTheme.CreateButton("Create HLA Test", OdmcsTheme.Primary, 130);
        _saveTestBtn.Click += async (_, _) => await SaveHlaTestAsync();
        var clearBtn = OdmcsTheme.CreateButton("New / Clear", OdmcsTheme.NeutralBtn, 100);
        clearBtn.Click += (_, _) => ClearMasterForm();
        _deleteTestBtn = OdmcsTheme.CreateButton("Delete Test", OdmcsTheme.Danger, 100);
        _deleteTestBtn.Enabled = false;
        _deleteTestBtn.Click += async (_, _) => await DeleteHlaTestAsync();
        btnRow.Controls.Add(_saveTestBtn);
        btnRow.Controls.Add(clearBtn);
        btnRow.Controls.Add(_deleteTestBtn);

        formStack.Controls.Add(_testFormTitle);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Patient *"));
        formStack.Controls.Add(_patientCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Sample Collected At *"));
        formStack.Controls.Add(_collectedPicker);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Reported At (uncheck for Pending)"));
        formStack.Controls.Add(_reportedPicker);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Test Method"));
        formStack.Controls.Add(_methodCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Lab Reference"));
        formStack.Controls.Add(_labRefBox);
        formStack.Controls.Add(btnRow);

        formCard.Controls.Add(formStack);
        layout.Controls.Add(gridCard, 0, 0);
        layout.Controls.Add(formCard, 0, 1);
        panel.Controls.Add(layout);
    }

    private void BuildDetailPane(Panel panel)
    {
        var card = OdmcsTheme.CreateCardPanel(new Padding(12));
        card.Dock = DockStyle.Fill;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _selectedTestBanner = new Label
        {
            Text = "Select an HLA Test on the left to manage Typing Alleles & Antibody Results.",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 8)
        };

        _detailTabs = new TabControl { Dock = DockStyle.Fill, Enabled = false };
        var typingTab = new TabPage("HLA Typing Results (Alleles)") { BackColor = Color.White, Padding = new Padding(8) };
        var antibodyTab = new TabPage("HLA Antibody Results (MFI)") { BackColor = Color.White, Padding = new Padding(8) };

        BuildTypingTab(typingTab);
        BuildAntibodyTab(antibodyTab);

        _detailTabs.TabPages.Add(typingTab);
        _detailTabs.TabPages.Add(antibodyTab);

        layout.Controls.Add(_selectedTestBanner, 0, 0);
        layout.Controls.Add(_detailTabs, 0, 1);
        card.Controls.Add(layout);
        panel.Controls.Add(card);
    }

    private void BuildTypingTab(TabPage tab)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        _typingGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_typingGrid);
        _typingGrid.SelectionChanged += (_, _) => OnTypingSelectionChanged();

        var form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        var row1 = new FlowLayoutPanel { AutoSize = true };
        _locusCombo = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
        _locusCombo.Items.AddRange(["HLA-A", "HLA-B", "HLA-C", "HLA-DRB1", "HLA-DQB1"]);
        _locusCombo.SelectedIndex = 0;

        _allelePosCombo = new ComboBox { Width = 75, DropDownStyle = ComboBoxStyle.DropDownList };
        _allelePosCombo.Items.AddRange(["1", "2"]);
        _allelePosCombo.SelectedIndex = 0;

        _alleleValueBox = new TextBox { Width = 145, PlaceholderText = "e.g. A*02:01" };

        row1.Controls.Add(WrapLabeled("Locus *", _locusCombo));
        row1.Controls.Add(WrapLabeled("Position (1/2) *", _allelePosCombo));
        row1.Controls.Add(WrapLabeled("Reported Allele *", _alleleValueBox));

        var btnRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        _saveTypingBtn = OdmcsTheme.CreateButton("Add Allele", OdmcsTheme.Primary, 115);
        _saveTypingBtn.Click += async (_, _) => await SaveTypingAsync();
        var clearBtn = OdmcsTheme.CreateButton("Clear", OdmcsTheme.NeutralBtn, 85);
        clearBtn.Click += (_, _) => ClearTypingForm();
        _deleteTypingBtn = OdmcsTheme.CreateButton("Delete", OdmcsTheme.Danger, 85);
        _deleteTypingBtn.Enabled = false;
        _deleteTypingBtn.Click += async (_, _) => await DeleteTypingAsync();
        btnRow.Controls.Add(_saveTypingBtn);
        btnRow.Controls.Add(clearBtn);
        btnRow.Controls.Add(_deleteTypingBtn);

        form.Controls.Add(row1);
        form.Controls.Add(btnRow);

        layout.Controls.Add(_typingGrid, 0, 0);
        layout.Controls.Add(form, 0, 1);
        tab.Controls.Add(layout);
    }

    private void BuildAntibodyTab(TabPage tab)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        _antibodyGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_antibodyGrid);
        _antibodyGrid.SelectionChanged += (_, _) => OnAntibodySelectionChanged();
        _antibodyGrid.CellFormatting += OnAntibodyCellFormatting;

        var form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        var row1 = new FlowLayoutPanel { AutoSize = true };
        _antigenBox = new TextBox { Width = 135, PlaceholderText = "e.g. HLA-A2" };
        _measurementCombo = new ComboBox { Width = 95, DropDownStyle = ComboBoxStyle.DropDown };
        _measurementCombo.Items.AddRange(["MFI", "PRA %", "Titer"]);
        _measurementCombo.SelectedIndex = 0;

        _measuredValueInput = new NumericUpDown
        {
            Width = 120,
            Minimum = 0,
            Maximum = 50000,
            DecimalPlaces = 3,
            Increment = 50
        };

        row1.Controls.Add(WrapLabeled("Target Antigen *", _antigenBox));
        row1.Controls.Add(WrapLabeled("Metric *", _measurementCombo));
        row1.Controls.Add(WrapLabeled("Value (>= 0) *", _measuredValueInput));

        var btnRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        _saveAntibodyBtn = OdmcsTheme.CreateButton("Add Antibody", OdmcsTheme.Primary, 125);
        _saveAntibodyBtn.Click += async (_, _) => await SaveAntibodyAsync();
        var clearBtn = OdmcsTheme.CreateButton("Clear", OdmcsTheme.NeutralBtn, 85);
        clearBtn.Click += (_, _) => ClearAntibodyForm();
        _deleteAntibodyBtn = OdmcsTheme.CreateButton("Delete", OdmcsTheme.Danger, 85);
        _deleteAntibodyBtn.Enabled = false;
        _deleteAntibodyBtn.Click += async (_, _) => await DeleteAntibodyAsync();
        btnRow.Controls.Add(_saveAntibodyBtn);
        btnRow.Controls.Add(clearBtn);
        btnRow.Controls.Add(_deleteAntibodyBtn);

        form.Controls.Add(row1);
        form.Controls.Add(btnRow);

        layout.Controls.Add(_antibodyGrid, 0, 0);
        layout.Controls.Add(form, 0, 1);
        tab.Controls.Add(layout);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            _patients = await _services.Lookups.GetPatientOptionsAsync(onlyUnassigned: false);
            _patientCombo.DataSource = _patients;
            _patientCombo.DisplayMember = nameof(PatientOption.DisplayLabel);

            _testRows = await _services.HlaTests.SearchHlaTestsAsync(
                _searchBox.Text,
                _statusFilterCombo.SelectedItem?.ToString() ?? "All",
                _roleFilterCombo.SelectedItem?.ToString() ?? "All");

            _testGrid.DataSource = _testRows.Select(t => new
            {
                t.HlaTestId,
                t.PatientName,
                Role = t.PatientRole,
                Collected = t.SampleCollectedAt.ToString("yyyy-MM-dd HH:mm"),
                Reported = t.ReportedAt?.ToString("yyyy-MM-dd HH:mm") ?? "Pending",
                t.Status,
                Method = t.TestMethod ?? "—",
                Alleles = t.TypingAlleleCount,
                Antibodies = t.AntibodyCount
            }).ToList();

            if (_pendingPatientFocusId.HasValue)
            {
                ClearMasterForm();
                var target = _patients.FirstOrDefault(p => p.PatientId == _pendingPatientFocusId.Value);
                if (target is not null)
                {
                    _patientCombo.SelectedItem = target;
                }
                _pendingPatientFocusId = null;
            }
            else if (_testRows.Count == 0)
            {
                ClearMasterForm();
            }
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task OnTestSelectionChangedAsync()
    {
        if (_testGrid.CurrentRow is null || _testGrid.CurrentRow.Index < 0 || _testGrid.CurrentRow.Index >= _testRows.Count)
        {
            return;
        }

        var t = _testRows[_testGrid.CurrentRow.Index];
        _selectedHlaTestId = t.HlaTestId;
        _testFormTitle.Text = $"Editing HLA Test #{t.HlaTestId}";
        _patientCombo.SelectedItem = _patients.FirstOrDefault(p => p.PatientId == t.PatientId);
        _collectedPicker.Value = t.SampleCollectedAt;
        if (t.ReportedAt.HasValue)
        {
            _reportedPicker.Checked = true;
            _reportedPicker.Value = t.ReportedAt.Value;
        }
        else
        {
            _reportedPicker.Checked = false;
        }
        _methodCombo.Text = t.TestMethod ?? string.Empty;
        _labRefBox.Text = t.LabReference ?? string.Empty;
        _saveTestBtn.Text = "Update HLA Test";
        _deleteTestBtn.Enabled = true;

        _selectedTestBanner.Text = $"HLA Test #{t.HlaTestId} • {t.PatientName} ({t.PatientRole}) • {t.Status}";
        _detailTabs.Enabled = true;
        await LoadDetailResultsAsync(t.HlaTestId);
    }

    private async Task LoadDetailResultsAsync(ulong hlaTestId)
    {
        try
        {
            _typingRows = await _services.HlaTests.GetTypingResultsAsync(hlaTestId);
            _typingGrid.DataSource = _typingRows.Select(r => new
            {
                r.TypingResultId,
                r.HlaLocus,
                Position = r.AllelePosition,
                r.ReportedAllele
            }).ToList();
            ClearTypingForm();

            _antibodyRows = await _services.HlaTests.GetAntibodyResultsAsync(hlaTestId);
            _antibodyGrid.DataSource = _antibodyRows.Select(a => new
            {
                a.AntibodyResultId,
                a.TargetAntigen,
                a.MeasurementName,
                a.MeasuredValue
            }).ToList();
            ClearAntibodyForm();
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void ClearMasterForm()
    {
        _selectedHlaTestId = null;
        _testFormTitle.Text = "Create New HLA Examination";
        if (_patients.Count > 0) _patientCombo.SelectedIndex = 0;
        _collectedPicker.Value = DateTime.Now;
        _reportedPicker.Checked = false;
        _labRefBox.Clear();
        _saveTestBtn.Text = "Create HLA Test";
        _deleteTestBtn.Enabled = false;
        _detailTabs.Enabled = false;
        _selectedTestBanner.Text = "Select an HLA Test on the left to manage Typing Alleles & Antibody Results.";
        _typingGrid.DataSource = null;
        _antibodyGrid.DataSource = null;
        _testGrid.ClearSelection();
    }

    private async Task SaveHlaTestAsync()
    {
        if (_patientCombo.SelectedItem is not PatientOption patient)
        {
            OdmcsTheme.ShowError(this, "Please select a patient.");
            return;
        }
        if (_reportedPicker.Checked && _reportedPicker.Value < _collectedPicker.Value)
        {
            OdmcsTheme.ShowError(this, "Reported Timestamp cannot be earlier than Sample Collected Timestamp.", "Validation Error");
            return;
        }

        var test = new HlaTestRecord
        {
            HlaTestId = _selectedHlaTestId ?? 0,
            PatientId = patient.PatientId,
            SampleCollectedAt = _collectedPicker.Value,
            ReportedAt = _reportedPicker.Checked ? _reportedPicker.Value : null,
            TestMethod = _methodCombo.Text.Trim(),
            LabReference = _labRefBox.Text.Trim()
        };

        try
        {
            if (_selectedHlaTestId.HasValue)
            {
                await _services.HlaTests.UpdateHlaTestAsync(test);
                OdmcsTheme.ShowInfo(this, $"Updated HLA Test #{test.HlaTestId}.");
            }
            else
            {
                var id = await _services.HlaTests.CreateHlaTestAsync(test);
                OdmcsTheme.ShowInfo(this, $"Created HLA Test #{id} for {patient.PatientName}.");
            }

            await LoadDataAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteHlaTestAsync()
    {
        if (!_selectedHlaTestId.HasValue) return;
        if (!OdmcsTheme.Confirm(this, $"Delete HLA Test #{_selectedHlaTestId.Value} and all its linked typing/antibody results?"))
        {
            return;
        }

        try
        {
            await _services.HlaTests.DeleteHlaTestWithChildrenAsync(_selectedHlaTestId.Value);
            OdmcsTheme.ShowInfo(this, "HLA test deleted.");
            await LoadDataAsync();
            ClearMasterForm();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void OnTypingSelectionChanged()
    {
        if (_typingGrid.CurrentRow is null || _typingGrid.CurrentRow.Index < 0 || _typingGrid.CurrentRow.Index >= _typingRows.Count)
        {
            return;
        }
        var row = _typingRows[_typingGrid.CurrentRow.Index];
        _selectedTypingId = row.TypingResultId;
        _locusCombo.SelectedItem = _locusCombo.Items.Contains(row.HlaLocus) ? row.HlaLocus : "HLA-A";
        _allelePosCombo.SelectedItem = row.AllelePosition.ToString();
        _alleleValueBox.Text = row.ReportedAllele;
        _saveTypingBtn.Text = "Update Allele";
        _deleteTypingBtn.Enabled = true;
    }

    private void ClearTypingForm()
    {
        _selectedTypingId = null;
        _locusCombo.SelectedIndex = 0;
        _allelePosCombo.SelectedIndex = 0;
        _alleleValueBox.Clear();
        _saveTypingBtn.Text = "Add Allele";
        _deleteTypingBtn.Enabled = false;
        _typingGrid.ClearSelection();
    }

    private async Task SaveTypingAsync()
    {
        if (!_selectedHlaTestId.HasValue) return;
        var allele = _alleleValueBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(allele))
        {
            OdmcsTheme.ShowError(this, "Reported Allele is required (e.g. A*02:01).");
            return;
        }

        var row = new HlaTypingResultRecord
        {
            TypingResultId = _selectedTypingId ?? 0,
            HlaTestId = _selectedHlaTestId.Value,
            HlaLocus = _locusCombo.SelectedItem?.ToString() ?? "HLA-A",
            AllelePosition = byte.Parse(_allelePosCombo.SelectedItem?.ToString() ?? "1"),
            ReportedAllele = allele
        };

        try
        {
            if (_selectedTypingId.HasValue)
            {
                await _services.HlaTests.UpdateTypingResultAsync(row);
            }
            else
            {
                await _services.HlaTests.AddTypingResultAsync(row);
            }
            await LoadDetailResultsAsync(_selectedHlaTestId.Value);
            await RefreshMasterCountsAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteTypingAsync()
    {
        if (!_selectedHlaTestId.HasValue || !_selectedTypingId.HasValue) return;
        try
        {
            await _services.HlaTests.DeleteTypingResultAsync(_selectedTypingId.Value);
            await LoadDetailResultsAsync(_selectedHlaTestId.Value);
            await RefreshMasterCountsAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void OnAntibodySelectionChanged()
    {
        if (_antibodyGrid.CurrentRow is null || _antibodyGrid.CurrentRow.Index < 0 || _antibodyGrid.CurrentRow.Index >= _antibodyRows.Count)
        {
            return;
        }
        var row = _antibodyRows[_antibodyGrid.CurrentRow.Index];
        _selectedAntibodyId = row.AntibodyResultId;
        _antigenBox.Text = row.TargetAntigen;
        _measurementCombo.Text = row.MeasurementName;
        _measuredValueInput.Value = Math.Min(_measuredValueInput.Maximum, Math.Max(0, row.MeasuredValue));
        _saveAntibodyBtn.Text = "Update Antibody";
        _deleteAntibodyBtn.Enabled = true;
    }

    private void ClearAntibodyForm()
    {
        _selectedAntibodyId = null;
        _antigenBox.Clear();
        _measurementCombo.SelectedIndex = 0;
        _measuredValueInput.Value = 0;
        _saveAntibodyBtn.Text = "Add Antibody";
        _deleteAntibodyBtn.Enabled = false;
        _antibodyGrid.ClearSelection();
    }

    private async Task SaveAntibodyAsync()
    {
        if (!_selectedHlaTestId.HasValue) return;
        var antigen = _antigenBox.Text.Trim();
        var metric = _measurementCombo.Text.Trim();
        if (string.IsNullOrWhiteSpace(antigen) || string.IsNullOrWhiteSpace(metric))
        {
            OdmcsTheme.ShowError(this, "Target Antigen and Measurement Metric are required.");
            return;
        }

        var row = new HlaAntibodyResultRecord
        {
            AntibodyResultId = _selectedAntibodyId ?? 0,
            HlaTestId = _selectedHlaTestId.Value,
            TargetAntigen = antigen,
            MeasurementName = metric,
            MeasuredValue = _measuredValueInput.Value
        };

        try
        {
            if (_selectedAntibodyId.HasValue)
            {
                await _services.HlaTests.UpdateAntibodyResultAsync(row);
            }
            else
            {
                await _services.HlaTests.AddAntibodyResultAsync(row);
            }
            await LoadDetailResultsAsync(_selectedHlaTestId.Value);
            await RefreshMasterCountsAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteAntibodyAsync()
    {
        if (!_selectedHlaTestId.HasValue || !_selectedAntibodyId.HasValue) return;
        try
        {
            await _services.HlaTests.DeleteAntibodyResultAsync(_selectedAntibodyId.Value);
            await LoadDetailResultsAsync(_selectedHlaTestId.Value);
            await RefreshMasterCountsAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task RefreshMasterCountsAsync()
    {
        var currentId = _selectedHlaTestId;
        _testRows = await _services.HlaTests.SearchHlaTestsAsync(
            _searchBox.Text,
            _statusFilterCombo.SelectedItem?.ToString() ?? "All",
            _roleFilterCombo.SelectedItem?.ToString() ?? "All");
        _testGrid.DataSource = _testRows.Select(t => new
        {
            t.HlaTestId,
            t.PatientName,
            Role = t.PatientRole,
            Collected = t.SampleCollectedAt.ToString("yyyy-MM-dd HH:mm"),
            Reported = t.ReportedAt?.ToString("yyyy-MM-dd HH:mm") ?? "Pending",
            t.Status,
            Method = t.TestMethod ?? "—",
            Alleles = t.TypingAlleleCount,
            Antibodies = t.AntibodyCount
        }).ToList();

        if (currentId.HasValue)
        {
            var idx = _testRows.FindIndex(x => x.HlaTestId == currentId.Value);
            if (idx >= 0 && idx < _testGrid.Rows.Count)
            {
                _testGrid.Rows[idx].Selected = true;
            }
        }
    }

    private static void OnMasterCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.Value is null) return;
        if (grid.Columns[e.ColumnIndex].Name == "Status")
        {
            var val = e.Value.ToString();
            e.CellStyle!.Font = OdmcsTheme.BodyBoldFont;
            e.CellStyle.ForeColor = val == "Pending" ? OdmcsTheme.Warning : OdmcsTheme.Success;
        }
    }

    private static void OnAntibodyCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.Value is null) return;
        if (grid.Columns[e.ColumnIndex].Name == "MeasuredValue" && decimal.TryParse(e.Value.ToString(), out var val))
        {
            e.CellStyle!.Font = OdmcsTheme.BodyBoldFont;
            e.CellStyle.ForeColor = val >= 1000m ? OdmcsTheme.Danger : val >= 500m ? OdmcsTheme.Warning : OdmcsTheme.Success;
        }
    }

    private static Control WrapFilter(string label, Control input)
    {
        var p = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
        p.Controls.Add(new Label { Text = label, Font = OdmcsTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        p.Controls.Add(input);
        return p;
    }

    private static Control WrapLabeled(string label, Control input)
    {
        var p = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 10, 0) };
        p.Controls.Add(OdmcsTheme.CreateFieldLabel(label));
        p.Controls.Add(input);
        return p;
    }
}
