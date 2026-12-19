using ODMCS.App.Data;
using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Modules.Module2;

/// <summary>
/// Module 2C: Organ Recipient Registration & Waiting List Management.
/// </summary>
public sealed class RecipientManagementControl : UserControl, IOdmcsModule
{
    private readonly AppServices _services;

    private TextBox _searchBox = null!;
    private ComboBox _statusFilterCombo = null!;
    private ComboBox _organFilterCombo = null!;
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
    private ComboBox _organCombo = null!;
    private ComboBox _waitingStatusCombo = null!;
    private DateTimePicker _regDatePicker = null!;

    private Button _saveBtn = null!;
    private Button _deleteBtn = null!;

    private List<RecipientRecord> _currentRows = [];
    private List<HospitalOption> _hospitals = [];
    private uint? _selectedRecipientId;
    private uint? _selectedPatientId;

    private static readonly string[] OrganTypes = ["Kidney", "Liver", "Heart", "Lung", "Pancreas", "Cornea"];
    private static readonly string[] WaitingStatuses = ["Waiting", "Allocated", "Transplanted", "Inactive"];

    public string ModuleTitle => "Recipient Registration & Waiting List";
    public string ModuleSubtitle => "Module 2 • Register organ recipients, track waiting list priority, and manage hospital assignments";

    public RecipientManagementControl(AppServices services)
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

        // Filter Card
        var filterCard = OdmcsTheme.CreateCardPanel(new Padding(12, 10, 12, 10));
        filterCard.Dock = DockStyle.Fill;
        filterCard.AutoSize = true;
        var filterFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };

        _searchBox = new TextBox { Width = 180, PlaceholderText = "Recipient name or ID..." };
        _searchBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDataAsync();
            }
        };

        _statusFilterCombo = new ComboBox { Width = 125, DropDownStyle = ComboBoxStyle.DropDownList };
        _statusFilterCombo.Items.Add("All");
        _statusFilterCombo.Items.AddRange(WaitingStatuses);
        _statusFilterCombo.SelectedIndex = 0;

        _organFilterCombo = new ComboBox { Width = 115, DropDownStyle = ComboBoxStyle.DropDownList };
        _organFilterCombo.Items.Add("All");
        _organFilterCombo.Items.AddRange(OrganTypes);
        _organFilterCombo.SelectedIndex = 0;

        _hospitalFilterCombo = new ComboBox { Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };

        var filterBtn = OdmcsTheme.CreateButton("Filter", OdmcsTheme.Primary, 82, 30);
        filterBtn.Click += async (_, _) => await LoadDataAsync();
        var resetBtn = OdmcsTheme.CreateButton("Reset", OdmcsTheme.NeutralBtn, 74, 30);
        resetBtn.Click += async (_, _) =>
        {
            _searchBox.Clear();
            _statusFilterCombo.SelectedIndex = 0;
            _organFilterCombo.SelectedIndex = 0;
            if (_hospitalFilterCombo.Items.Count > 0) _hospitalFilterCombo.SelectedIndex = 0;
            await LoadDataAsync();
        };

        filterFlow.Controls.Add(WrapFilter("Search:", _searchBox));
        filterFlow.Controls.Add(WrapFilter("Status:", _statusFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Organ:", _organFilterCombo));
        filterFlow.Controls.Add(WrapFilter("Hospital:", _hospitalFilterCombo));
        filterFlow.Controls.Add(filterBtn);
        filterFlow.Controls.Add(resetBtn);
        filterCard.Controls.Add(filterFlow);
        root.SetColumnSpan(filterCard, 2);
        root.Controls.Add(filterCard, 0, 0);

        // Grid Card
        var gridCard = OdmcsTheme.CreateCardPanel(new Padding(10));
        gridCard.Dock = DockStyle.Fill;
        _grid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _grid.CellFormatting += OnCellFormatting;
        gridCard.Controls.Add(_grid);
        root.Controls.Add(gridCard, 0, 1);

        // Form Card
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
            Text = "Register Organ Recipient",
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        var modePanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
        _existingPatientRadio = new RadioButton { Text = "Existing Unassigned Patient", AutoSize = true, Checked = true };
        _newPatientRadio = new RadioButton { Text = "New Patient + Recipient", AutoSize = true };
        _existingPatientRadio.CheckedChanged += (_, _) => TogglePatientMode();
        modePanel.Controls.Add(_existingPatientRadio);
        modePanel.Controls.Add(_newPatientRadio);

        _existingPatientPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        _existingPatientCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _existingPatientPanel.Controls.Add(OdmcsTheme.CreateFieldLabel("Select Unassigned Patient *"));
        _existingPatientPanel.Controls.Add(_existingPatientCombo);

        _newPatientPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Visible = false };
        _newPatientNameBox = new TextBox { Width = 300 };
        _newDobPicker = new DateTimePicker { Width = 300, Format = DateTimePickerFormat.Short, Value = new DateTime(1988, 1, 1) };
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
        _organCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _organCombo.Items.AddRange(OrganTypes);
        _organCombo.SelectedIndex = 0;

        _waitingStatusCombo = new ComboBox { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        _waitingStatusCombo.Items.AddRange(WaitingStatuses);
        _waitingStatusCombo.SelectedIndex = 0;

        _regDatePicker = new DateTimePicker { Width = 300, Format = DateTimePickerFormat.Short, Value = DateTime.Today };

        var btnPanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 4) };
        _saveBtn = OdmcsTheme.CreateButton("Register Recipient", OdmcsTheme.Primary, 140);
        _saveBtn.Click += async (_, _) => await SaveRecipientAsync();
        var clearBtn = OdmcsTheme.CreateButton("New / Clear", OdmcsTheme.NeutralBtn, 100);
        clearBtn.Click += async (_, _) => await ResetFormAsync();
        _deleteBtn = OdmcsTheme.CreateButton("Delete", OdmcsTheme.Danger, 75);
        _deleteBtn.Enabled = false;
        _deleteBtn.Click += async (_, _) => await DeleteRecipientAsync();
        btnPanel.Controls.Add(_saveBtn);
        btnPanel.Controls.Add(clearBtn);
        btnPanel.Controls.Add(_deleteBtn);

        formStack.Controls.Add(_formModeLabel);
        formStack.Controls.Add(modePanel);
        formStack.Controls.Add(_existingPatientPanel);
        formStack.Controls.Add(_newPatientPanel);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Transplant Hospital *"));
        formStack.Controls.Add(_hospitalCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Required Organ *"));
        formStack.Controls.Add(_organCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Waiting List Status *"));
        formStack.Controls.Add(_waitingStatusCombo);
        formStack.Controls.Add(OdmcsTheme.CreateFieldLabel("Registration Date *"));
        formStack.Controls.Add(_regDatePicker);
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

            _currentRows = await _services.Recipients.SearchRecipientsAsync(
                _searchBox.Text,
                _statusFilterCombo.SelectedItem?.ToString() ?? "All",
                _organFilterCombo.SelectedItem?.ToString() ?? "All",
                hospId);

            _grid.DataSource = _currentRows.Select(r => new
            {
                r.RecipientId,
                r.PatientId,
                r.PatientName,
                Hospital = r.HospitalName,
                r.RequiredOrgan,
                r.WaitingListStatus,
                RegDate = r.RegistrationDate.ToString("yyyy-MM-dd"),
                BloodGroup = r.LatestBloodGroup,
                PendingHLA = r.PendingHlaCount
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

        var r = _currentRows[_grid.CurrentRow.Index];
        _selectedRecipientId = r.RecipientId;
        _selectedPatientId = r.PatientId;

        _formModeLabel.Text = $"Editing Recipient #{r.RecipientId} — {r.PatientName}";
        _existingPatientRadio.Enabled = false;
        _newPatientRadio.Enabled = false;
        _existingPatientPanel.Visible = false;
        _newPatientPanel.Visible = false;

        _hospitalCombo.SelectedItem = _hospitals.FirstOrDefault(h => h.HospitalId == r.HospitalId);
        _organCombo.SelectedItem = OrganTypes.Contains(r.RequiredOrgan) ? r.RequiredOrgan : OrganTypes[0];
        _waitingStatusCombo.SelectedItem = WaitingStatuses.Contains(r.WaitingListStatus) ? r.WaitingListStatus : WaitingStatuses[0];
        _regDatePicker.Value = r.RegistrationDate;

        _saveBtn.Text = "Update Recipient";
        _deleteBtn.Enabled = true;
    }

    private async Task ResetFormAsync()
    {
        _selectedRecipientId = null;
        _selectedPatientId = null;
        _formModeLabel.Text = "Register Organ Recipient";
        _existingPatientRadio.Enabled = true;
        _newPatientRadio.Enabled = true;
        _existingPatientRadio.Checked = true;
        TogglePatientMode();

        var unassigned = await _services.Lookups.GetPatientOptionsAsync(onlyUnassigned: true);
        _existingPatientCombo.DataSource = unassigned;
        _existingPatientCombo.DisplayMember = nameof(PatientOption.DisplayLabel);

        _newPatientNameBox.Clear();
        _newContactBox.Clear();
        _organCombo.SelectedIndex = 0;
        _waitingStatusCombo.SelectedIndex = 0;
        _regDatePicker.Value = DateTime.Today;
        _saveBtn.Text = "Register Recipient";
        _deleteBtn.Enabled = false;
        _grid.ClearSelection();
    }

    private async Task SaveRecipientAsync()
    {
        if (_hospitalCombo.SelectedItem is not HospitalOption hospital)
        {
            OdmcsTheme.ShowError(this, "Please select a Transplant Hospital.");
            return;
        }

        var recipient = new RecipientRecord
        {
            RecipientId = _selectedRecipientId ?? 0,
            PatientId = _selectedPatientId ?? 0,
            HospitalId = hospital.HospitalId,
            RequiredOrgan = _organCombo.SelectedItem?.ToString() ?? "Kidney",
            WaitingListStatus = _waitingStatusCombo.SelectedItem?.ToString() ?? "Waiting",
            RegistrationDate = _regDatePicker.Value.Date
        };

        try
        {
            if (_selectedRecipientId.HasValue)
            {
                await _services.Recipients.UpdateRecipientAsync(recipient);
                OdmcsTheme.ShowInfo(this, $"Updated Recipient #{recipient.RecipientId}.");
            }
            else if (_existingPatientRadio.Checked)
            {
                if (_existingPatientCombo.SelectedItem is not PatientOption patientOpt)
                {
                    OdmcsTheme.ShowError(this, "No unassigned patient selected. Switch to 'New Patient + Recipient' to create one.");
                    return;
                }
                recipient.PatientId = patientOpt.PatientId;
                var id = await _services.Recipients.RegisterExistingPatientAsRecipientAsync(recipient);
                OdmcsTheme.ShowInfo(this, $"Registered Recipient #{id} for {patientOpt.PatientName}.");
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
                var id = await _services.Recipients.RegisterNewPatientAndRecipientAsync(newPatient, recipient);
                OdmcsTheme.ShowInfo(this, $"Created Patient and Registered Recipient #{id} ({pName}).");
            }

            await LoadDataAsync();
            await ResetFormAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private async Task DeleteRecipientAsync()
    {
        if (!_selectedRecipientId.HasValue) return;
        if (!OdmcsTheme.Confirm(this, $"Delete Recipient #{_selectedRecipientId.Value}? Recipients with linked transplant records cannot be deleted."))
        {
            return;
        }

        try
        {
            await _services.Recipients.DeleteRecipientAsync(_selectedRecipientId.Value);
            OdmcsTheme.ShowInfo(this, "Recipient deleted.");
            await LoadDataAsync();
            await ResetFormAsync();
        }
        catch (DatabaseOperationException ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }

    private static void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.Value is null) return;
        if (grid.Columns[e.ColumnIndex].Name == "WaitingListStatus")
        {
            var val = e.Value.ToString() ?? string.Empty;
            e.CellStyle!.Font = OdmcsTheme.BodyBoldFont;
            e.CellStyle.ForeColor = val switch
            {
                "Waiting" => OdmcsTheme.Warning,
                "Allocated" => OdmcsTheme.Secondary,
                "Transplanted" => OdmcsTheme.Success,
                _ => OdmcsTheme.TextMuted
            };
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
