using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module2;

/// <summary>
/// Module 2B: Deceased Donor Registration, Brain-Stem Death Certification, and Status Management.
/// Supports registering either a new patient+donor atomically or linking an unassigned existing patient.
/// </summary>
public sealed class DonorManagementControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;

    private TextBox _searchBox = null!;
    private ComboBox _statusFilterCombo = null!;
    private ComboBox _hospitalFilterCombo = null!;
    private DataGridView _grid = null!;

    private Label _formModeLabel = null!;
    private RadioButton _existingPatientRadio = null!;
    private RadioButton _newPatientRadio = null!;
    private Panel _existingPatientPanel = null!;
    private Panel _newPatientPanel = null!;

    private ComboBox _existingPatientCombo = null!;
    private TextBox _newPatientNameBox = null!;
    private DateTimePicker _newDobPicker = null!;
    private ComboBox _newGenderCombo = null!;
    private TextBox _newContactBox = null!;

    private ComboBox _hospitalCombo = null!;
    private ComboBox _donorStatusCombo = null!;
    private TextBox _certRefBox = null!;
    private DateTimePicker _certTimePicker = null!;

    private Button _saveBtn = null!;
    private Button _deleteBtn = null!;

    private List<DonorRecord> _currentRows = [];
    private List<HospitalOption> _hospitals = [];
    private uint? _selectedDonorId;
    private uint? _selectedPatientId;

    private static readonly string[] DonorStatuses =
    [
        "Registered",
        "Under monitoring",
        "Recovery in progress",
        "Recovery completed"
    ];

    public string ModuleTitle => "Donor Registration & Management";
    public string ModuleSubtitle => "Module 2 • Register deceased donors, assign source hospitals, and record brain-stem death certification";

    public DonorManagementControl(AppServices services)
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
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Filter bar
        var filterCard = OdmcsTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
        filterCard.Dock = DockStyle.Fill;
        filterCard.AutoSize = true;
        var filterFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        _searchBox = new TextBox { Width = 200, PlaceholderText = "Donor name, cert ref, or ID..." };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDataAsync();
            }
        };

        _statusFilterCombo = new ComboBox { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
        _statusFilterCombo.Items.Add("All");
        _statusFilterCombo.Items.AddRange(DonorStatuses);
        _statusFilterCombo.SelectedIndex = 0;

        _hospitalFilterCombo = new ComboBox { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };

        var searchBtn = OdmcsTheme.CreateButton("Filter", OdmcsTheme.Primary, 88, 30);
        searchBtn.Click += async (_, _) => await LoadDataAsync();
        var resetBtn = OdmcsTheme.CreateButton("Reset", OdmcsTheme.NeutralBtn, 78, 30);
        resetBtn.Click += async (_, _) =>
        {
            _searchBox.Clear();
            _statusFilterCombo.SelectedIndex = 0;
            if (_hospitalFilterCombo.Items.Count > 0) _hospitalFilterCombo.SelectedIndex = 0;
            await LoadDataAsync();
        };

        filterFlow.Controls.Add(WrapFilter("Search:", _searchBox));
        filterFlow.Controls.Add(WrapFilter("Status:", _statusFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Hospital:", _hospitalFilterCombo));
        filterFlow.Controls.Add(searchBtn);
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
            Text = "Register Potential Donor",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        var modePanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
        _existingPatientRadio = new RadioButton { Text = "Existing Unassigned Patient", AutoSize = true, Checked = true };
        _newPatientRadio = new RadioButton { Text = "New Patient + Donor", AutoSize = true };
        _existingPatientRadio.CheckedChanged += (_, _) => TogglePatientMode();
        modePanel.Controls.Add(_existingPatientRadio);
        modePanel.Controls.Add(_newPatientRadio);

        _existingPatientPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        _existingPatientCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _existingPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Select Unassigned Patient *"));
        _existingPatientPanel.Controls.Add(_existingPatientCombo);

        _newPatientPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Visible = false };
        _newPatientNameBox = new TextBox { Width = 300 };
        _newDobPicker = new DateTimePicker { Width = 300, Format = DateTimePickerFormat.Short, Value = new DateTime(1985, 1, 1) };
        _newGenderCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _newGenderCombo.Items.AddRange(["Male", "Female", "Other"]);
        _newGenderCombo.SelectedIndex = 0;
        _newContactBox = new TextBox { Width = 300, PlaceholderText = "Phone / Contact" };

        _newPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Patient Full Name *"));
        _newPatientPanel.Controls.Add(_newPatientNameBox);
        _newPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Date of Birth"));
        _newPatientPanel.Controls.Add(_newDobPicker);
        _newPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Gender"));
        _newPatientPanel.Controls.Add(_newGenderCombo);
        _newPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Contact"));
        _newPatientPanel.Controls.Add(_newContactBox);

        _hospitalCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _donorStatusCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _donorStatusCombo.Items.AddRange(DonorStatuses);
        _donorStatusCombo.SelectedIndex = 0;

        _certRefBox = new TextBox { Width = 300, PlaceholderText = "Optional e.g. OD26-CERT-07" };
        _certTimePicker = new DateTimePicker
        {
            Width = 300,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowCheckBox = true,
            Checked = false
        };

        var btnPanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 4) };
        _saveBtn = OdmcsTheme.CreateButton("Register Donor", OdmcsTheme.Primary, 130);
        _saveBtn.Click += async (_, _) => await SaveDonorAsync();
        var clearBtn = OdmcsTheme.CreateButton("New / Clear", OdmcsTheme.NeutralBtn, 105);
        clearBtn.Click += async (_, _) => await ResetFormAsync();
        _deleteBtn = OdmcsTheme.CreateButton("Delete", OdmcsTheme.Danger, 80);
        _deleteBtn.Enabled = false;
        _deleteBtn.Click += async (_, _) => await DeleteDonorAsync();
        btnPanel.Controls.Add(_saveBtn);
        btnPanel.Controls.Add(clearBtn);
        btnPanel.Controls.Add(_deleteBtn);

        formStack.Controls.Add(_formModeLabel);
        formStack.Controls.Add(modePanel);
        formStack.Controls.Add(_existingPatientPanel);
        formStack.Controls.Add(_newPatientPanel);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Source Hospital *"));
        formStack.Controls.Add(_hospitalCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Donor Status *"));
        formStack.Controls.Add(_donorStatusCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Brain-Stem Death Cert Ref (Unique)"));
        formStack.Controls.Add(_certRefBox);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Certified Timestamp (check if certified)"));
        formStack.Controls.Add(_certTimePicker);
        formStack.Controls.Add(btnPanel);

        formCard.Controls.Add(formStack);
        root.Controls.Add(formCard, 1, 1);
        Controls.Add(root);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            await LoadLookupsAsync();
            uint? hospId = (_hospitalFilterCombo.SelectedItem as HospitalOption)?.HospitalId;
            if (hospId == 0) hospId = null;

            _currentRows = await _services.Donors.SearchDonorsAsync(
                _searchBox.Text,
                _statusFilterCombo.SelectedItem?.ToString() ?? "All",
                hospId);

            _grid.DataSource = _currentRows.Select(d => new
            {
                d.DonorId,
                d.PatientId,
                d.PatientName,
                Hospital = d.HospitalName,
                d.DonorStatus,
                CertRef = d.BrainStemDeathCertRef ?? "Pending",
                CertifiedAt = d.BrainStemDeathCertifiedAt?.ToString("yyyy-MM-dd HH:mm") ?? "—",
                BloodGroup = d.LatestBloodGroup,
                Organs = d.OrganCount
            }).ToList();

            if (_currentRows.Count == 0)
            {
                await ResetFormAsync();
            }
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task LoadLookupsAsync()
    {
        var previousFilterId = (_hospitalFilterCombo.SelectedItem as HospitalOption)?.HospitalId ?? 0;
        _hospitals = await _services.Lookups.GetHospitalsAsync();

        var filterItems = new List<HospitalOption> { new() { HospitalId = 0, HospitalName = "All Hospitals", City = "All" } };
        filterItems.AddRange(_hospitals);
        _hospitalFilterCombo.DataSource = filterItems;
        _hospitalFilterCombo.DisplayMember = nameof(HospitalOption.DisplayLabel);
        _hospitalFilterCombo.SelectedItem = filterItems.FirstOrDefault(h => h.HospitalId == previousFilterId) ?? filterItems[0];

        _hospitalCombo.DataSource = _hospitals.ToList();
        _hospitalCombo.DisplayMember = nameof(HospitalOption.DisplayLabel);

        var unassigned = await _services.Lookups.GetPatientOptionsAsync(onlyUnassigned: true);
        _existingPatientCombo.DataSource = unassigned;
        _existingPatientCombo.DisplayMember = nameof(PatientOption.DisplayLabel);
    }

    private void TogglePatientMode()
    {
        bool existing = _existingPatientRadio.Checked;
        _existingPatientPanel.Visible = existing;
        _newPatientPanel.Visible = !existing;
    }

    private void OnGridSelectionChanged()
    {
        if (_grid.CurrentRow is null || _grid.CurrentRow.Index < 0 || _grid.CurrentRow.Index >= _currentRows.Count)
        {
            return;
        }

        var d = _currentRows[_grid.CurrentRow.Index];
        _selectedDonorId = d.DonorId;
        _selectedPatientId = d.PatientId;

        _formModeLabel.Text = $"Editing Donor #{d.DonorId} — {d.PatientName}";
        _existingPatientRadio.Enabled = false;
        _newPatientRadio.Enabled = false;
        _existingPatientPanel.Visible = false;
        _newPatientPanel.Visible = false;

        _hospitalCombo.SelectedItem = _hospitals.FirstOrDefault(h => h.HospitalId == d.HospitalId);
        _donorStatusCombo.SelectedItem = DonorStatuses.Contains(d.DonorStatus) ? d.DonorStatus : DonorStatuses[0];
        _certRefBox.Text = d.BrainStemDeathCertRef ?? string.Empty;
        if (d.BrainStemDeathCertifiedAt.HasValue)
        {
            _certTimePicker.Checked = true;
            _certTimePicker.Value = d.BrainStemDeathCertifiedAt.Value;
        }
        else
        {
            _certTimePicker.Checked = false;
        }

        _saveBtn.Text = "Update Donor";
        _deleteBtn.Enabled = true;
    }

    private async Task ResetFormAsync()
    {
        _selectedDonorId = null;
        _selectedPatientId = null;
        _formModeLabel.Text = "Register Potential Donor";
        _existingPatientRadio.Enabled = true;
        _newPatientRadio.Enabled = true;
        _existingPatientRadio.Checked = true;
        TogglePatientMode();

        var unassigned = await _services.Lookups.GetPatientOptionsAsync(onlyUnassigned: true);
        _existingPatientCombo.DataSource = unassigned;
        _existingPatientCombo.DisplayMember = nameof(PatientOption.DisplayLabel);

        _newPatientNameBox.Clear();
        _newContactBox.Clear();
        _certRefBox.Clear();
        _certTimePicker.Checked = false;
        _donorStatusCombo.SelectedIndex = 0;
        _saveBtn.Text = "Register Donor";
        _deleteBtn.Enabled = false;
        _grid.ClearSelection();
    }

    private async Task SaveDonorAsync()
    {
        if (_hospitalCombo.SelectedItem is not HospitalOption hospital)
        {
            OdmcsTheme.ShowError(this, "Please select a Source Hospital.");
            return;
        }

        var donor = new DonorRecord
        {
            DonorId = _selectedDonorId ?? 0,
            PatientId = _selectedPatientId ?? 0,
            HospitalId = hospital.HospitalId,
            DonorStatus = _donorStatusCombo.SelectedItem?.ToString() ?? "Registered",
            BrainStemDeathCertRef = _certRefBox.Text.Trim(),
            BrainStemDeathCertifiedAt = _certTimePicker.Checked ? _certTimePicker.Value : null
        };

        try
        {
            if (_selectedDonorId.HasValue)
            {
                await _services.Donors.UpdateDonorAsync(donor);
                OdmcsTheme.ShowInfo(this, $"Updated Donor #{donor.DonorId}.");
            }
            else if (_existingPatientRadio.Checked)
            {
                if (_existingPatientCombo.SelectedItem is not PatientOption patientOpt)
                {
                    OdmcsTheme.ShowError(this, "No unassigned patient selected. Switch to 'New Patient + Donor' to create one.");
                    return;
                }
                donor.PatientId = patientOpt.PatientId;
                var id = await _services.Donors.RegisterExistingPatientAsDonorAsync(donor);
                OdmcsTheme.ShowInfo(this, $"Registered Donor #{id} for {patientOpt.PatientName}.");
            }
            else
            {
                var pName = _newPatientNameBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(pName))
                {
                    OdmcsTheme.ShowError(this, "Patient Full Name is required.");
                    return;
                }
                var newPatient = new PatientRecord
                {
                    PatientName = pName,
                    DateOfBirth = _newDobPicker.Value.Date,
                    Gender = _newGenderCombo.SelectedItem?.ToString(),
                    Contact = _newContactBox.Text.Trim()
                };
                var id = await _services.Donors.RegisterNewPatientAndDonorAsync(newPatient, donor);
                OdmcsTheme.ShowInfo(this, $"Created Patient and Registered Donor #{id} ({pName}).");
            }

            await LoadDataAsync();
            await ResetFormAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteDonorAsync()
    {
        if (!_selectedDonorId.HasValue) return;
        if (!OdmcsTheme.Confirm(this, $"Delete Donor #{_selectedDonorId.Value}? Donors with recorded organs or dispatch missions cannot be deleted."))
        {
            return;
        }

        try
        {
            await _services.Donors.DeleteDonorAsync(_selectedDonorId.Value);
            OdmcsTheme.ShowInfo(this, "Donor record removed.");
            await LoadDataAsync();
            await ResetFormAsync();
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
