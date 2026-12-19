using ODMCS.App.Models;
using ODMCS.App.Services;
using ODMCS.App.UI.Theme;

namespace ODMCS.App.UI.Controls;

/// <summary>
/// Read-only clinical medical record summary dialog for a patient (demographics, role, blood group, HLA history).
/// </summary>
public sealed class PatientMedicalProfileDialog : Form
{
    private readonly AppServices _services;
    private readonly uint _patientId;
    private readonly Label _headerLabel;
    private readonly Label _summaryLabel;
    private readonly DataGridView _bgGrid;
    private readonly DataGridView _hlaGrid;

    public PatientMedicalProfileDialog(AppServices services, uint patientId)
    {
        _services = services;
        _patientId = patientId;

        Text = $"Patient Medical Record — #{patientId}";
        Size = new Size(860, 620);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = OdmcsTheme.CanvasBg;
        Font = OdmcsTheme.BodyFont;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            RowCount = 4,
            ColumnCount = 1
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var infoCard = OdmcsTheme.CreateCardPanel();
        infoCard.Dock = DockStyle.Fill;
        infoCard.AutoSize = true;

        _headerLabel = new Label
        {
            Text = "Loading patient medical profile...",
            Font = OdmcsTheme.TitleFont,
            ForeColor = OdmcsTheme.SidebarBg,
            AutoSize = true,
            Dock = DockStyle.Top
        };
        _summaryLabel = new Label
        {
            Text = string.Empty,
            Font = OdmcsTheme.BodyFont,
            ForeColor = OdmcsTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(800, 0),
            Padding = new Padding(0, 6, 0, 0),
            Dock = DockStyle.Top
        };
        infoCard.Controls.Add(_summaryLabel);
        infoCard.Controls.Add(_headerLabel);

        _bgGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_bgGrid);

        _hlaGrid = new DataGridView { Dock = DockStyle.Fill };
        OdmcsTheme.StyleDataGridView(_hlaGrid);

        var bgGroup = new GroupBox
        {
            Text = "Blood Group Test History",
            Dock = DockStyle.Fill,
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            Padding = new Padding(8)
        };
        bgGroup.Controls.Add(_bgGrid);

        var hlaGroup = new GroupBox
        {
            Text = "HLA Examination History",
            Dock = DockStyle.Fill,
            Font = OdmcsTheme.SectionFont,
            ForeColor = OdmcsTheme.SidebarBg,
            Padding = new Padding(8)
        };
        hlaGroup.Controls.Add(_hlaGrid);

        var closeBtn = OdmcsTheme.CreateButton("Close", OdmcsTheme.NeutralBtn, 100);
        closeBtn.Anchor = AnchorStyles.Right;
        closeBtn.Click += (_, _) => Close();
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0)
        };
        footer.Controls.Add(closeBtn);

        root.Controls.Add(infoCard, 0, 0);
        root.Controls.Add(bgGroup, 0, 1);
        root.Controls.Add(hlaGroup, 0, 2);
        root.Controls.Add(footer, 0, 3);
        Controls.Add(root);

        Shown += async (_, _) => await LoadProfileAsync();
    }

    private async Task LoadProfileAsync()
    {
        try
        {
            var patients = await _services.Patients.SearchPatientsAsync(_patientId.ToString());
            var patient = patients.FirstOrDefault(p => p.PatientId == _patientId);
            if (patient is null)
            {
                _headerLabel.Text = "Patient not found.";
                return;
            }

            var bgTests = await _services.BloodGroupTests.GetTestsByPatientAsync(_patientId);
            var hlaTests = await _services.HlaTests.GetHlaTestsByPatientAsync(_patientId);

            _headerLabel.Text = $"{patient.PatientName}  (Patient #{patient.PatientId} • {patient.Classification})";
            var dobText = patient.DateOfBirth?.ToString("dd MMM yyyy") ?? "N/A";
            var ageText = patient.AgeYears.HasValue ? $"{patient.AgeYears} yrs" : "N/A";
            _summaryLabel.Text =
                $"DOB: {dobText} ({ageText})   |   Gender: {patient.Gender ?? "N/A"}   |   Contact: {patient.Contact ?? "N/A"}\n" +
                $"Hospital: {patient.HospitalName}   |   Latest Blood Group: {patient.LatestBloodGroup}   |   Vital Logs: {patient.VitalLogCount}";

            _bgGrid.DataSource = bgTests.Select(b => new
            {
                b.BloodTestId,
                TestedAt = b.TestedAt.ToString("yyyy-MM-dd HH:mm"),
                b.BloodType,
                LabReference = b.LabReference ?? "—"
            }).ToList();

            _hlaGrid.DataSource = hlaTests.Select(h => new
            {
                h.HlaTestId,
                CollectedAt = h.SampleCollectedAt.ToString("yyyy-MM-dd HH:mm"),
                ReportedAt = h.ReportedAt?.ToString("yyyy-MM-dd HH:mm") ?? "Pending",
                h.Status,
                TestMethod = h.TestMethod ?? "—",
                LabReference = h.LabReference ?? "—",
                h.TypingAlleleCount,
                h.AntibodyCount
            }).ToList();
        }
        catch (Exception ex)
        {
            OdmcsTheme.ShowError(this, ex.Message);
        }
    }
}
