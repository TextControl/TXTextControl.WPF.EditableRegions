using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using TXTextControl;
using WpfInfrastructure;

namespace WpfStructuredReportEditor;
public sealed record StoredSection(int Id, string Name, string Text, string Rtf)
{
    public int Characters => Text.Length;
    public string Preview => Text.Replace('\r', ' ').Replace('\n', ' ')[..Math.Min(Text.Length, 110)];
}

public sealed class ReportViewModel : ViewModel
{
    public ObservableCollection<StoredSection> Sections { get; } = [];

    private string draftStatus = "No draft saved in this session";
    public string DraftStatus { get => draftStatus; set => Set(ref draftStatus, value); }
}

public partial class MainWindow : CampaignWindow
{
    private const int ReportId = 201, OpinionId = 202;
    private const string Author = "Report author";
    private readonly ReportViewModel vm = new()
    {
        Title = "Structured report · TX Text Control WPF"
    };
    private readonly DispatcherTimer autosave = new()
    {
        Interval = TimeSpan.FromMilliseconds(1200)
    };
    private string Draft => Path.Combine(OutputFolder, "wpf-report-draft.tx");
    private string Records => Path.Combine(OutputFolder, "wpf-report-sections.json");

    public MainWindow()
    {
        InitializeComponent();
        Configure(vm, "StructuredReport");
        Register("GoReport", () => GoRegion(ReportId));
        Register("GoOpinion", () => GoRegion(OpinionId));
        Register("Example", InsertExample);
        Register("SaveSections", () =>
        {
            SaveSections();
            ShowWorkflow();
        });
        Register("RestoreSections", RestoreSections, () => File.Exists(Records));
        Register("SaveDraft", SaveDraft);
        Register("Recover", Recover, () => File.Exists(Draft));
        Register("ShowSaved", ShowWorkflow);
        autosave.Tick += (_, _) =>
        {
            autosave.Stop();
            try
            {
                SaveDraft();
            }
            catch (Exception error)
            {
                State.Status = "Draft could not be saved: " + error.Message;
            }
        };
        StartWorkflow();
    }

    protected override Task InitializeDocument()
    {
        ResetReport();
        if (File.Exists(Draft))
            vm.DraftStatus = "Saved draft available · choose Recover draft";
        return Task.CompletedTask;
    }

    private void ResetReport()
    {
        Editor.EditMode = EditMode.Edit;
        LoadDocument(DocumentFactory.Build("Synthetic ultrasound report", [DocumentFactory.P("Ultrasound report", "Title"), DocumentFactory.P("SYNTHETIC RECORD · WPF-DEMO-2086"), DocumentFactory.Table(["Examination", "Details"], ["Patient", "Jordan Example · WPF-DEMO-2086"], ["Examination", "Abdominal ultrasound · January 2027"], ["Referring physician", "Dr. Casey Sample"]), DocumentFactory.P("Report", "Heading1"), DocumentFactory.P("Enter the fictional report findings here."), DocumentFactory.P("Opinion", "Heading1"), DocumentFactory.P("Enter the fictional opinion here."), DocumentFactory.P("Fictional data for a structured document editing example.")]));
        AddRegion(ReportId, "Enter the fictional report findings here.");
        AddRegion(OpinionId, "Enter the fictional opinion here.");
        Protect();
        Editor.ScrollLocation = new System.Windows.Point(0, 0);
        State.Status = "Protected template · Report and Opinion remain editable";
    }

    private void AddRegion(int id, string text)
    {
        Editor.Select(Editor.Find(text, 0, FindOptions.MatchCase | FindOptions.NoMessageBox), text.Length);
        Editor.EditableRegions.Add(new EditableRegion(Author, id) { HighlightColor = System.Drawing.Color.FromArgb(60, 42, 145, 180), HighlightMode = HighlightMode.Always });
    }

    private void Protect()
    {
        Editor.UserNames = [Author];
        Editor.DocumentPermissions.ReadOnly = true;
        Editor.DocumentPermissions.AllowFormatting = true;
        Editor.EditMode = EditMode.ReadAndSelect;
        foreach (EditableRegion region in Editor.EditableRegions)
        {
            region.HighlightColor = System.Drawing.Color.FromArgb(60, 42, 145, 180);
            region.HighlightMode = HighlightMode.Always;
        }
    }

    private EditableRegion Region(int id) => Editor.EditableRegions.GetItem(id) ?? throw new InvalidDataException("Missing section ID " + id);
    private void GoRegion(int id)
    {
        var region = Region(id);
        Editor.Select(region.Start - 1, region.Length);
        Editor.InputPosition.ScrollTo(InputPosition.ScrollPosition.Top);
        Editor.Focus();
    }

    private void InsertExample()
    {
        const string rtf = @"{\rtf1\ansi\deff0{\fonttbl{\f0 Arial;}}\f0\fs22\b Findings\b0\par This fictional examination demonstrates an editable report section.\par\par\b Observations\b0\par - Synthetic organ measurements are recorded.\par - Prior fictional images were reviewed.\par\page Continued findings on the next page.\par The Report section retains its identity across this page break.}";
        ReplaceRegion(ReportId, rtf);
        GoRegion(ReportId);
        State.Status = "Formatted Report inserted · Opinion and protected labels retained";
    }

    private void ReplaceRegion(int id, string rtf)
    {
        var region = Region(id);
        int start = region.Start - 1, length = region.Length;
        Editor.EditMode = EditMode.Edit;
        try
        {
            Editor.EditableRegions.Remove(region, false);
            Editor.Select(start, length);
            int before = Editor.Text.Replace("\r\n", "\r").Length;
            Editor.Selection.Load(rtf, StringStreamType.RichTextFormat);
            int inserted = Editor.Text.Replace("\r\n", "\r").Length - before + length;
            Editor.Select(start, inserted);
            Editor.EditableRegions.Add(new EditableRegion(Author, id));
        }
        finally
        {
            Protect();
        }
    }

    private void SaveSections()
    {
        vm.Sections.Clear();
        foreach (var(id, name)in new[]
        {
            (ReportId, "Report"),
            (OpinionId, "Opinion")
        }

        )
        {
            var region = Region(id);
            region.Save(out string rtf, StringStreamType.RichTextFormat);
            vm.Sections.Add(new(id, name, region.Text, rtf));
        }

        AtomicWrite(Records, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(vm.Sections, JsonOptions)));
        State.Status = "Report and Opinion saved as independent text and RTF records";
    }

    private void RestoreSections()
    {
        var records = JsonSerializer.Deserialize<StoredSection[]>(File.ReadAllText(Records)) ?? throw new InvalidDataException("No section records.");
        Check(records.Select(x => x.Id).Order().SequenceEqual(new[] { ReportId, OpinionId }), "Expected one record for each section");
        foreach (var record in records.OrderByDescending(x => Region(x.Id).Start))
            ReplaceRegion(record.Id, record.Rtf);
        vm.Sections.Clear();
        foreach (var record in records)
            vm.Sections.Add(record);
        State.Status = "Rich sections restored · document protection active";
    }

    private void SaveDraft()
    {
        Editor.Save(out byte[] native, BinaryStreamType.InternalUnicodeFormat);
        AtomicWrite(Draft, native);
        vm.DraftStatus = "Draft saved · " + DateTime.Now.ToString("HH:mm:ss");
        State.Dirty = false;
    }

    private void Recover()
    {
        Editor.EditMode = EditMode.Edit;
        LoadDocument(File.ReadAllBytes(Draft), BinaryStreamType.InternalUnicodeFormat);
        _ = Region(ReportId);
        _ = Region(OpinionId);
        Protect();
        vm.DraftStatus = "Native draft recovered · region IDs and formatting retained";
        State.Status = vm.DraftStatus;
    }

    public static void AtomicWrite(string file, byte[] bytes)
    {
        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, bytes);
            if (File.Exists(file))
                File.Replace(temporary, file, null);
            else
                File.Move(temporary, file);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    protected override void DocumentChanged()
    {
        autosave.Stop();
        autosave.Start();
        State.Status = "Changed · draft save pending";
    }

    protected override void OnClosedWorkflow() => autosave.Stop();
    protected override List<Snapshot> ScreenshotScenarios() => [Shot("01-protected-template", () =>
    {
        ResetReport();
        WorkflowSidebar.IsShown = false;
        GoRegion(ReportId);
        Editor.ScrollLocation = new System.Windows.Point(0, 0);
        Ribbon.SelectedItem = WorkflowTab;
    }), Shot("02-rich-report", () =>
    {
        InsertExample();
        GoRegion(ReportId);
    }), Shot("03-saved-sections", () =>
    {
        SaveSections();
        SaveDraft();
        ShowWorkflow();
        GoRegion(ReportId);
    }), Shot("04-restored-report", () =>
    {
        ResetReport();
        RestoreSections();
        Recover();
        ShowWorkflow();
        Editor.Select(0, 0);
        Editor.ScrollLocation = new System.Windows.Point(0, 0);
    })];
    public override async Task RunChecks()
    {
        ResetReport();
        Directory.CreateDirectory(Path.GetDirectoryName(Asset("report-template.tx"))!);
        Editor.Save(Asset("report-template.tx"), StreamType.InternalUnicodeFormat);
        string fixedText = Editor.Text[..Editor.Text.IndexOf("Report\r", StringComparison.Ordinal)];
        int oldOpinion = Region(OpinionId).Start;
        Check(Editor.DocumentPermissions.ReadOnly && Editor.EditMode == EditMode.ReadAndSelect, "Protected editing mode");
        InsertExample();
        Check(Region(ReportId).Text.Contains("Continued findings") && Region(OpinionId).Start > oldOpinion, "Expanded region and shifted stable ID");
        Check(Editor.Pages >= 2 && Editor.Text.StartsWith(fixedText, StringComparison.Ordinal), "Page break and protected content");
        SaveSections();
        string original = Region(ReportId).Text;
        SaveDraft();
        ResetReport();
        RestoreSections();
        Check(Region(ReportId).Text == original, "Independent RTF restore");
        Recover();
        Check(Region(ReportId).Text == original && Editor.EditMode == EditMode.ReadAndSelect, "Native recovery preserves region IDs and protection");
        GoRegion(OpinionId);
        Editor.Selection.Text = "Fictional opinion updated through its editable section.";
        await Task.Delay(1500);
        Check(File.Exists(Draft) && vm.DraftStatus.StartsWith("Draft saved", StringComparison.Ordinal), "DispatcherTimer autosave");
        string pdf = Path.Combine(OutputFolder, "wpf-structured-report.pdf");
        Editor.Save(pdf, StreamType.AdobePDF);
        VerifyPdf(pdf);
        autosave.Stop();
    }
}
