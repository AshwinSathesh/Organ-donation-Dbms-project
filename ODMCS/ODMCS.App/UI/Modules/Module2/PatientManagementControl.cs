using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Controls;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module2;

/// <summary>
/// Module 2A: Patient Registration, Updating, and Medical Record Search.
/// </summary>
public sealed class PatientManagementControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;
    private readonly Action<string, uint?>? _navigateWithPatient;

    private TextBox _searchBox = null!;
    private ComboBox _classFilterCombo = null!;
    private ComboBox _genderFilterCombo = null!;
    private DataGridView _grid = null!;

    private Label _formModeLabel = null!;
    private TextBox _nameBox = null!;
    private DateTimePicker _dobPicker = null!;
    private ComboBox _genderCombo = null!;
    private TextBox _contactBox = null!;
    private Button _saveBtn = null!;
    private Button _deleteBtn = null!;
    private Button _viewRecordBtn = null!;
    private Button _goBloodBtn = null!;
    private Button _goHlaBtn = null!;
    private Label _recordSummaryLabel = null!;

    private List<PatientRecord> _currentRows = [];
    private uint? _selectedPatientId;

    public string ModuleTitle => "Patient Registry & Medical Records";
    public string ModuleSubtitle => "Module 2 • Register patients, update demographics, and inspect linked clinical records";

    public PatientManagementControl(AppServices services, Action<string, uint?>? navigateWithPatient = null)
    {
        _services = services;
        _navigateWithPatient = navigateWithPatient;
        BackColor = OdmcsTheme.CanvasBg;
        Font = OdmcsTheme.BodyFont;
        BuildLayout();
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Top Filter Toolbar
        var filterCard = OdmcsTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
        filterCard.Dock = DockStyle.Fill;
        filterCard.AutoSize = true;

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight
        };

        _searchBox = new TextBox { Width = 220, PlaceholderText = "Search name, contact, or ID..." };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDataAsync();
            }
        };

        _classFilterCombo = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
        _classFilterCombo.Items.AddRange(["All", "Donor", "Recipient", "Unassigned"]);
        _classFilterCombo.SelectedIndex = 0;

        _genderFilterCombo = new ComboBox { Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        _genderFilterCombo.Items.AddRange(["All", "Male", "Female", "Other"]);
        _genderFilterCombo.SelectedIndex = 0;

        var searchBtn = OdmcsTheme.CreateButton("Search", OdmcsTheme.Primary, 92, 30);
        searchBtn.Click += async (_, _) => await LoadDataAsync();

        var resetBtn = OdmcsTheme.CreateButton("Reset", OdmcsTheme.NeutralBtn, 80, 30);
        resetBtn.Click += async (_, _) =>
        {
            _searchBox.Clear();
            _classFilterCombo.SelectedIndex = 0;
            _genderFilterCombo.SelectedIndex = 0;
            await LoadDataAsync();
        };

        filterFlow.Controls.Add(MakeFilterGroup("Search:", _searchBox));
        filterFlow.Controls.Add(MakeFilterGroup("Classification:", _classFilterCombo));
        filterFlow.Controls.Add(MakeFilterGroup("Gender:", _genderFilterCombo));
        filterFlow.Controls.Add(WrapToolbarButton(searchBtn));
        filterFlow.Controls.Add(WrapToolbarButton(resetBtn));
        filterCard.Controls.Add(filterFlow);
        root.SetColumnSpan(filterCard, 2);
        root.Controls.Add(filterCard, 0, 0);

        // Left Grid Card
        var gridCard = OdmcsTheme.CreateCardPanel(new Padding(10));
        gridCard.Dock = DockStyle.Fill;
        _grid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _grid.CellDoubleClick += (_, _) => OpenMedicalProfile();
        _grid.CellFormatting += OnGridCellFormatting;
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);

        // Right Form & Quick Medical Summary Card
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
            Text = "Register New Patient",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };

        _nameBox = new TextBox { Width = 290 };
        _dobPicker = new DateTimePicker
        {
            Width = 290,
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = true,
            Value = new DateTime(1990, 1, 1)
        };
        _genderCombo = new ComboBox { Width = 290, DropDownStyle = ComboBoxStyle.DropDownList };
        _genderCombo.Items.AddRange(["Male", "Female", "Other"]);
        _genderCombo.SelectedIndex = 0;

        _contactBox = new TextBox { Width = 290, PlaceholderText = "e.g. 9845012345" };

        var btnRow1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 4) };
        _saveBtn = OdmcsTheme.CreateButton("Save Patient", OdmcsTheme.Primary, 130);
        _saveBtn.Click += async (_, _) => await SavePatientAsync();
        var clearBtn = OdmcsTheme.CreateButton("New / Clear", OdmcsTheme.NeutralBtn, 110);
        clearBtn.Click += (_, _) => ClearForm();
        btnRow1.Controls.Add(_saveBtn);
        btnRow1.Controls.Add(clearBtn);

        var btnRow2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 10) };
        _deleteBtn = OdmcsTheme.CreateButton("Delete Patient", OdmcsTheme.Danger, 130);
        _deleteBtn.Enabled = false;
        _deleteBtn.Click += async (_, _) => await DeletePatientAsync();
        _viewRecordBtn = OdmcsTheme.CreateButton("Medical Record", OdmcsTheme.Secondary, 130);
        _viewRecordBtn.Enabled = false;
        _viewRecordBtn.Click += (_, _) => OpenMedicalProfile();
        btnRow2.Controls.Add(_deleteBtn);
        btnRow2.Controls.Add(_viewRecordBtn);

        var divider = new Label
        {
            BorderStyle = BorderStyle.Fixed3D,
            Height = 2,
            Width = 290,
            Margin = new Padding(0, 8, 0, 8)
        };

        var summaryHeader = new Label
        {
            Text = "Selected Patient Clinical Snapshot",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true
        };

        _recordSummaryLabel = new Label
        {
            Text = "Select a patient row to view blood group, HLA status, and quick lab shortcuts.",
            Font = OdmcsTheme.SmallFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(290, 0),
            Margin = new Padding(0, 6, 0, 10)
        };

        var shortcutRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
        _goBloodBtn = OdmcsTheme.CreateButton("Blood Group →", OdmcsTheme.SidebarBg, 135, 32);
        _goBloodBtn.Enabled = false;
        _goBloodBtn.Click += (_, _) => _navigateWithPatient?.Invoke("BloodGroup", _selectedPatientId);

        _goHlaBtn = OdmcsTheme.CreateButton("HLA Tests →", OdmcsTheme.SidebarBg, 135, 32);
        _goHlaBtn.Enabled = false;
        _goHlaBtn.Click += (_, _) => _navigateWithPatient?.Invoke("HlaTesting", _selectedPatientId);
        shortcutRow.Controls.Add(_goBloodBtn);
        shortcutRow.Controls.Add(_goHlaBtn);

        formStack.Controls.Add(_formModeLabel);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Patient Full Name *"));
        formStack.Controls.Add(_nameBox);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Date of Birth (check to set)"));
        formStack.Controls.Add(_dobPicker);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Gender"));
        formStack.Controls.Add(_genderCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Contact Number"));
        formStack.Controls.Add(_contactBox);
        formStack.Controls.Add(btnRow1);
        formStack.Controls.Add(btnRow2);
        formStack.Controls.Add(divider);
        formStack.Controls.Add(summaryHeader);
        formStack.Controls.Add(_recordSummaryLabel);
        formStack.Controls.Add(shortcutRow);

        formCard.Controls.Add(formStack);
        root.Controls.Add(formCard, 1, 1);
        Controls.Add(root);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            _currentRows = await _services.Patients.SearchPatientsAsync(
                _searchBox.Text,
                _classFilterCombo.SelectedItem?.ToString() ?? "All",
                _genderFilterCombo.SelectedItem?.ToString() ?? "All");

            _grid.DataSource = _currentRows.Select(p => new
            {
                p.PatientId,
                p.PatientName,
                DOB = p.DateOfBirth?.ToString("yyyy-MM-dd") ?? "—",
                Age = p.AgeYears?.ToString() ?? "—",
                Gender = p.Gender ?? "—",
                Contact = p.Contact ?? "—",
                p.Classification,
                p.HospitalName,
                BloodGroup = p.LatestBloodGroup,
                HLA = p.PendingHlaCount > 0 ? $"{p.HlaTestCount} ({p.PendingHlaCount} Pending)" : p.HlaTestCount.ToString()
            }).ToList();

            if (_currentRows.Count == 0)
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
        _selectedPatientId = row.PatientId;
        _formModeLabel.Text = $"Editing Patient #{row.PatientId}";
        _nameBox.Text = row.PatientName;
        if (row.DateOfBirth.HasValue)
        {
            _dobPicker.Checked = true;
            _dobPicker.Value = row.DateOfBirth.Value;
        }
        else
        {
            _dobPicker.Checked = false;
        }

        _genderCombo.SelectedItem = row.Gender is not null && _genderCombo.Items.Contains(row.Gender)
            ? row.Gender
            : "Male";
        _contactBox.Text = row.Contact ?? string.Empty;

        _saveBtn.Text = "Update Patient";
        _deleteBtn.Enabled = true;
        _viewRecordBtn.Enabled = true;
        _goBloodBtn.Enabled = true;
        _goHlaBtn.Enabled = true;

        _recordSummaryLabel.Text =
            $"Role: {row.Classification}  |  Hospital: {row.HospitalName}\n" +
            $"Latest Blood Group: {row.LatestBloodGroup}\n" +
            $"HLA Tests: {row.HlaTestCount} (Pending: {row.PendingHlaCount})  |  Vital Logs: {row.VitalLogCount}";
    }

    private void ClearForm()
    {
        _selectedPatientId = null;
        _formModeLabel.Text = "Register New Patient";
        _nameBox.Clear();
        _dobPicker.Checked = true;
        _dobPicker.Value = new DateTime(1990, 1, 1);
        _genderCombo.SelectedIndex = 0;
        _contactBox.Clear();
        _saveBtn.Text = "Save Patient";
        _deleteBtn.Enabled = false;
        _viewRecordBtn.Enabled = false;
        _goBloodBtn.Enabled = false;
        _goHlaBtn.Enabled = false;
        _recordSummaryLabel.Text = "Select a patient row to view blood group, HLA status, and quick lab shortcuts.";
        _grid.ClearSelection();
    }

    private async Task SavePatientAsync()
    {
        var name = _nameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            OdmcsTheme.ShowError(this, "Patient Full Name is required.", "Validation Error");
            _nameBox.Focus();
            return;
        }
        if (_dobPicker.Checked && _dobPicker.Value.Date > DateTime.Today)
        {
            OdmcsTheme.ShowError(this, "Date of Birth cannot be in the future.", "Validation Error");
            return;
        }

        var record = new PatientRecord
        {
            PatientId = _selectedPatientId ?? 0,
            PatientName = name,
            DateOfBirth = _dobPicker.Checked ? _dobPicker.Value.Date : null,
            Gender = _genderCombo.SelectedItem?.ToString(),
            Contact = _contactBox.Text.Trim()
        };

        try
        {
            if (_selectedPatientId.HasValue)
            {
                await _services.Patients.UpdatePatientAsync(record);
                OdmcsTheme.ShowInfo(this, $"Updated Patient #{record.PatientId} ({record.PatientName}).");
            }
            else
            {
                var newId = await _services.Patients.CreatePatientAsync(record);
                OdmcsTheme.ShowInfo(this, $"Registered Patient #{newId} ({record.PatientName}).");
            }

            await LoadDataAsync();
            ClearForm();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeletePatientAsync()
    {
        if (!_selectedPatientId.HasValue) return;
        if (!OdmcsTheme.Confirm(this, $"Delete Patient #{_selectedPatientId.Value}? Linked Donor/Recipient/Lab records will block deletion to protect medical traceability."))
        {
            return;
        }

        try
        {
            await _services.Patients.DeletePatientAsync(_selectedPatientId.Value);
            OdmcsTheme.ShowInfo(this, "Patient deleted.");
            await LoadDataAsync();
            ClearForm();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private void OpenMedicalProfile()
    {
        if (!_selectedPatientId.HasValue) return;
        using var dlg = new PatientMedicalProfileDialog(_services, _selectedPatientId.Value);
        dlg.ShowDialog(this);
    }

    private static void OnGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.Value is null) return;
        var col = grid.Columns[e.ColumnIndex].Name;
        var val = e.Value.ToString() ?? string.Empty;
        if (col == "Classification")
        {
            e.CellStyle!.ForeColor = val switch
            {
                "Donor" => OdmcsTheme.Secondary,
                "Recipient" => OdmcsTheme.PrimaryDark,
                _ => OdmcsTheme.TextMuted
            };
            e.CellStyle.Font = OdmcsTheme.BodyBoldFont;
        }
        else if (col == "BloodGroup" && val == "Not Tested")
        {
            e.CellStyle!.ForeColor = OdmcsTheme.Warning;
        }
    }

    private static Control MakeFilterGroup(string label, Control input)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 12, 0) };
        panel.Controls.Add(new Label
        {
            Text = label,
            Font = OdmcsTheme.BodyBoldFont,
            AutoSize = true,
            Margin = new Padding(0, 6, 4, 0)
        });
        panel.Controls.Add(input);
        return panel;
    }

    private static Control WrapToolbarButton(Button btn)
    {
        btn.Margin = new Padding(4, 1, 4, 1);
        return btn;
    }
}
