using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module3;

/// <summary>
/// Module 3A: Blood Group Testing (ABO & Rh) CRUD, search, and lab reference management.
/// </summary>
public sealed class BloodGroupTestingControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;

    private TextBox _searchBox = null!;
    private ComboBox _aboFilterCombo = null!;
    private ComboBox _rhFilterCombo = null!;
    private ComboBox _roleFilterCombo = null!;
    private DataGridView _grid = null!;

    private Label _formModeLabel = null!;
    private ComboBox _patientCombo = null!;
    private DateTimePicker _testedAtPicker = null!;
    private ComboBox _aboCombo = null!;
    private ComboBox _rhCombo = null!;
    private TextBox _labRefBox = null!;
    private Button _saveBtn = null!;
    private Button _deleteBtn = null!;

    private List<BloodGroupTestRecord> _currentRows = [];
    private List<PatientOption> _patients = [];
    private ulong? _selectedTestId;
    private uint? _pendingPatientFocusId;

    public string ModuleTitle => "Blood Group Testing (ABO & Rh)";
    public string ModuleSubtitle => "Module 3 • Record and verify patient ABO blood groups and Rh factors";

    public BloodGroupTestingControl(AppServices services)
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
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Filter bar
        var filterCard = OdmcsTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
        filterCard.Dock = DockStyle.Fill;
        filterCard.AutoSize = true;
        var filterFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        _searchBox = new TextBox { Width = 190, PlaceholderText = "Patient name, lab ref, ID..." };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDataAsync();
            }
        };

        _aboFilterCombo = new ComboBox { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
        _aboFilterCombo.Items.AddRange(["All", "A", "B", "AB", "O"]);
        _aboFilterCombo.SelectedIndex = 0;

        _rhFilterCombo = new ComboBox { Width = 75, DropDownStyle = ComboBoxStyle.DropDownList };
        _rhFilterCombo.Items.AddRange(["All", "+", "-"]);
        _rhFilterCombo.SelectedIndex = 0;

        _roleFilterCombo = new ComboBox { Width = 115, DropDownStyle = ComboBoxStyle.DropDownList };
        _roleFilterCombo.Items.AddRange(["All", "Donor", "Recipient"]);
        _roleFilterCombo.SelectedIndex = 0;

        var filterBtn = OdmcsTheme.CreateButton("Search", OdmcsTheme.Primary, 86, 30);
        filterBtn.Click += async (_, _) => await LoadDataAsync();
        var resetBtn = OdmcsTheme.CreateButton("Reset", OdmcsTheme.NeutralBtn, 75, 30);
        resetBtn.Click += async (_, _) =>
        {
            _searchBox.Clear();
            _aboFilterCombo.SelectedIndex = 0;
            _rhFilterCombo.SelectedIndex = 0;
            _roleFilterCombo.SelectedIndex = 0;
            await LoadDataAsync();
        };

        filterFlow.Controls.Add(WrapFilter("Search:", _searchBox));
        filterFlow.Controls.Add(WrapFilter("ABO:", _aboFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Rh:", _rhFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Role:", _roleFilterCombo));
        filterFlow.Controls.Add(filterBtn);
        filterFlow.Controls.Add(resetBtn);
        filterCard.Controls.Add(filterFlow);
        root.SetColumnSpan(filterCard, 2);
        root.Controls.Add(filterCard, 0, 0);

        // Grid card
        var gridCard = OdmcsTheme.CreateCardPanel(new Padding(10));
        gridCard.Dock = DockStyle.Fill;
        _grid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += (_, _) => OnGridSelectionChanged();
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);

        // Form card
        var formCard = OdmcsTheme.CreateCardPanel(new Padding(14));
        formCard.Dock = DockStyle.Fill;
        var formStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        _formModeLabel = new Label
        {
            Text = "Record Blood Group Test",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };

        _patientCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _testedAtPicker = new DateTimePicker
        {
            Width = 300,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = DateTime.Now
        };
        _aboCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _aboCombo.Items.AddRange(["O", "A", "B", "AB"]);
        _aboCombo.SelectedIndex = 0;

        _rhCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _rhCombo.Items.AddRange(["+", "-"]);
        _rhCombo.SelectedIndex = 0;

        _labRefBox = new TextBox { Width = 300, PlaceholderText = "e.g. LAB-BG-2026-105" };

        var btnPanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 14, 0, 4) };
        _saveBtn = OdmcsTheme.CreateButton("Save Test", OdmcsTheme.Primary, 120);
        _saveBtn.Click += async (_, _) => await SaveTestAsync();
        var clearBtn = OdmcsTheme.CreateButton("New / Clear", OdmcsTheme.NeutralBtn, 100);
        clearBtn.Click += (_, _) => ClearForm();
        _deleteBtn = OdmcsTheme.CreateButton("Delete", OdmcsTheme.Danger, 80);
        _deleteBtn.Enabled = false;
        _deleteBtn.Click += async (_, _) => await DeleteTestAsync();
        btnPanel.Controls.Add(_saveBtn);
        btnPanel.Controls.Add(clearBtn);
        btnPanel.Controls.Add(_deleteBtn);

        formStack.Controls.Add(_formModeLabel);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Patient *"));
        formStack.Controls.Add(_patientCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Tested At *"));
        formStack.Controls.Add(_testedAtPicker);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("ABO Group *"));
        formStack.Controls.Add(_aboCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Rh Factor *"));
        formStack.Controls.Add(_rhCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Lab Reference"));
        formStack.Controls.Add(_labRefBox);
        formStack.Controls.Add(btnPanel);

        formCard.Controls.Add(formStack);
        root.Controls.Add(formCard, 1, 1);
        Controls.Add(root);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            _patients = await _services.Lookups.GetPatientOptionsAsync(onlyUnassigned: false);
            _patientCombo.DataSource = _patients;
            _patientCombo.DisplayMember = nameof(PatientOption.DisplayLabel);

            _currentRows = await _services.BloodGroupTests.SearchTestsAsync(
                _searchBox.Text,
                _aboFilterCombo.SelectedItem?.ToString() ?? "All",
                _rhFilterCombo.SelectedItem?.ToString() ?? "All",
                _roleFilterCombo.SelectedItem?.ToString() ?? "All");

            _grid.DataSource = _currentRows.Select(b => new
            {
                b.BloodTestId,
                b.PatientId,
                b.PatientName,
                Role = b.PatientRole,
                TestedAt = b.TestedAt.ToString("yyyy-MM-dd HH:mm"),
                b.AboGroup,
                b.RhFactor,
                b.BloodType,
                LabReference = b.LabReference ?? "—"
            }).ToList();

            if (_pendingPatientFocusId.HasValue)
            {
                ClearForm();
                var target = _patients.FirstOrDefault(p => p.PatientId == _pendingPatientFocusId.Value);
                if (target is not null)
                {
                    _patientCombo.SelectedItem = target;
                }
                _pendingPatientFocusId = null;
            }
            else if (_currentRows.Count == 0)
            {
                ClearForm();
            }
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index < 0 || _grid.CurrentRow.Index >= _currentRows.Count)
        {
            return;
        }

        var row = _currentRows[_grid.CurrentRow.Index];
        _selectedTestId = row.BloodTestId;
        _formModeLabel.Text = $"Editing Blood Test #{row.BloodTestId}";
        _patientCombo.SelectedItem = _patients.FirstOrDefault(p => p.PatientId == row.PatientId);
        _testedAtPicker.Value = row.TestedAt;
        _aboCombo.SelectedItem = row.AboGroup;
        _rhCombo.SelectedItem = row.RhFactor;
        _labRefBox.Text = row.LabReference ?? string.Empty;
        _saveBtn.Text = "Update Test";
        _deleteBtn.Enabled = true;
    }

    private void ClearForm()
    {
        _selectedTestId = null;
        _formModeLabel.Text = "Record Blood Group Test";
        if (_patients.Count > 0) _patientCombo.SelectedIndex = 0;
        _testedAtPicker.Value = DateTime.Now;
        _aboCombo.SelectedIndex = 0;
        _rhCombo.SelectedIndex = 0;
        _labRefBox.Clear();
        _saveBtn.Text = "Save Test";
        _deleteBtn.Enabled = false;
        _grid.ClearSelection();
    }

    private async Task SaveTestAsync()
    {
        if (_patientCombo.SelectedItem is not PatientOption patient)
        {
            OdmcsTheme.ShowError(this, "Please select a patient.");
            return;
        }

        var record = new BloodGroupTestRecord
        {
            BloodTestId = _selectedTestId ?? 0,
            PatientId = patient.PatientId,
            TestedAt = _testedAtPicker.Value,
            AboGroup = _aboCombo.SelectedItem?.ToString() ?? "O",
            RhFactor = _rhCombo.SelectedItem?.ToString() ?? "+",
            LabReference = _labRefBox.Text.Trim()
        };

        try
        {
            if (_selectedTestId.HasValue)
            {
                await _services.BloodGroupTests.UpdateTestAsync(record);
                OdmcsTheme.ShowInfo(this, $"Updated Blood Group Test #{record.BloodTestId}.");
            }
            else
            {
                var id = await _services.BloodGroupTests.CreateTestAsync(record);
                OdmcsTheme.ShowInfo(this, $"Recorded Blood Group Test #{id} ({record.BloodType}) for {patient.PatientName}.");
            }

            await LoadDataAsync();
            ClearForm();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteTestAsync()
    {
        if (!_selectedTestId.HasValue) return;
        if (!OdmcsTheme.Confirm(this, $"Delete Blood Group Test #{_selectedTestId.Value}?")) return;

        try
        {
            await _services.BloodGroupTests.DeleteTestAsync(_selectedTestId.Value);
            OdmcsTheme.ShowInfo(this, "Blood group test deleted.");
            await LoadDataAsync();
            ClearForm();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private static Control WrapFilter(string label, Control input)
    {
        var p = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
        p.Controls.Add(new Label { Text = label, Font = OdmcsTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        p.Controls.Add(input);
        return p;
    }
}
