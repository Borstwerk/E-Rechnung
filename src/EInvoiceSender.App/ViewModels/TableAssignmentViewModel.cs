using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EInvoiceSender.Core.Pdf.Detection;
using EInvoiceSender.Core.Services;
using EInvoiceSender.Core.Text;

namespace EInvoiceSender.App.ViewModels;

/// <summary>
/// Das Fenster „Spalten zuordnen“ (ER-060-TAB-01).
///
/// Was wählbar ist, was fehlt und ob die Tabelle aufgeht, entscheidet
/// <see cref="TableAssignment"/> im Kern. Hier stehen nur die Auswahl, die
/// Rückfrage vor dem Ersetzen und das Merken.
/// </summary>
public sealed partial class TableAssignmentViewModel : ObservableObject
{
    private readonly InvoiceDataViewModel _invoiceData;
    private readonly ISettingsStore _settingsStore;
    private readonly IClock _clock;
    private readonly TableAssignment? _assignment;

    public TableAssignmentViewModel(
        InvoiceDataViewModel invoiceData, ISettingsStore settingsStore, IClock clock)
    {
        _invoiceData = invoiceData ?? throw new ArgumentNullException(nameof(invoiceData));
        _settingsStore = settingsStore;
        _clock = clock;
        _assignment = TableAssignment.For(invoiceData.TableDetection);
        Rows = _assignment?.Rows ?? [];
        SelectedRow = _assignment?.SuggestRow();
    }

    /// <summary>Die Positionen sind übernommen. Das Fenster kann schließen.</summary>
    public event Action? Taken;

    /// <summary>
    /// Bittet das Fenster, die Tastatur wieder auf diese Überschrift zu
    /// setzen. Nach dem Trennen gibt es den gedrückten Knopf nicht mehr.
    /// </summary>
    public event Action<int>? HeadingFocusRequested;

    /// <summary>Alle Textzeilen der PDF.</summary>
    public IReadOnlyList<TableTextRow> Rows { get; }

    /// <summary>Über wie viele Zeilen die Überschriften gehen können.</summary>
    public static IReadOnlyList<HeadingRowChoice> RowCounts { get; } =
    [
        .. Enumerable.Range(1, TableAssignment.MaximumHeadingRows)
            .Select(count => new HeadingRowChoice(count, Plural.Count(count, "Zeile", "Zeilen"))),
    ];

    /// <summary>Die oberste Zeile mit Überschriften.</summary>
    [ObservableProperty]
    private TableTextRow? _selectedRow;

    [ObservableProperty]
    private int _rowCount = 1;

    /// <summary>Die Überschriften der gewählten Zeilen.</summary>
    public ObservableCollection<HeadingViewModel> Headings { get; } = [];

    public bool HasHeadings => Headings.Count > 0;

    /// <summary>Warum sich die gewählten Zeilen nicht verwenden lassen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectionProblem))]
    private string _selectionProblem = string.Empty;

    public bool HasSelectionProblem => SelectionProblem.Length > 0;

    /// <summary>Das letzte Ergebnis. Jede Änderung an der Zuordnung verwirft es.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReading))]
    [NotifyPropertyChangedFor(nameof(IsAccepted))]
    [NotifyPropertyChangedFor(nameof(IsRefused))]
    [NotifyCanExecuteChangedFor(nameof(TakeCommand))]
    private TableReading? _reading;

    public bool HasReading => Reading is not null;

    public bool IsAccepted => Reading is { IsAccepted: true };

    public bool IsRefused => Reading is { IsAccepted: false };

    /// <summary>Den Aufbau merken. Bewusst nicht vorausgewählt.</summary>
    [ObservableProperty]
    private bool _remembersLayout;

    /// <summary>Was vor dem Übernehmen zu bestätigen ist. Leer, solange nichts ansteht.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuestion))]
    [NotifyCanExecuteChangedFor(nameof(TakeCommand))]
    private string _question = string.Empty;

    public bool HasQuestion => Question.Length > 0;

    /// <summary>Warum gerade nicht übernommen wurde.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string _notice = string.Empty;

    public bool HasNotice => Notice.Length > 0;

    partial void OnSelectedRowChanged(TableTextRow? value) => ReadHeadings();

    partial void OnRowCountChanged(int value) => ReadHeadings();

    partial void OnRemembersLayoutChanged(bool value) => ClearQuestion();

    private void ReadHeadings()
    {
        if (_assignment is null || SelectedRow is null)
        {
            Show([]);

            return;
        }

        HeadingSelection selection = _assignment.SelectRows(SelectedRow.Number, RowCount);
        SelectionProblem = selection.Problem;
        Show(selection.Headings);
    }

    /// <summary>Trennt eine Überschrift, unter der zwei Spalten stehen.</summary>
    [RelayCommand]
    public void Split(HeadingViewModel heading)
    {
        int index = Headings.IndexOf(heading);
        Show(TableAssignment.Split(Current(), index));
        HeadingFocusRequested?.Invoke(index);
    }

    /// <summary>Verbindet eine Überschrift mit der rechts daneben.</summary>
    [RelayCommand]
    public void JoinWithNext(HeadingViewModel heading)
    {
        int index = Headings.IndexOf(heading);
        Show(TableAssignment.JoinWithNext(Current(), index));
        HeadingFocusRequested?.Invoke(index);
    }

    private IReadOnlyList<AssignedHeading> Current() => [.. Headings.Select(heading => heading.ToHeading())];

    private void Show(IReadOnlyList<AssignedHeading> headings)
    {
        Headings.Clear();

        for (int index = 0; index < headings.Count; index++)
        {
            Headings.Add(new HeadingViewModel(headings[index], isLast: index == headings.Count - 1, ClearReading));
        }

        ClearReading();
        OnPropertyChanged(nameof(HasHeadings));
        CheckCommand.NotifyCanExecuteChanged();
    }

    private void ClearReading()
    {
        Reading = null;
        ClearQuestion();
    }

    private void ClearQuestion()
    {
        Question = string.Empty;
        Notice = string.Empty;
    }

    /// <summary>Liest die Tabelle mit dieser Zuordnung, ohne etwas zu übernehmen.</summary>
    [RelayCommand(CanExecute = nameof(CanCheck))]
    public void Check()
    {
        ClearQuestion();
        Reading = _assignment?.Read(Current());
    }

    private bool CanCheck() => HasHeadings;

    /// <summary>
    /// Übernimmt die Positionen. Werden dabei vorhandene Positionen oder eine
    /// gemerkte Zuordnung ersetzt, kommt zuerst die Rückfrage.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanTake))]
    public async Task TakeAsync(CancellationToken cancellationToken = default)
    {
        if (Reading is not { IsAccepted: true, Layout: { } layout })
        {
            return;
        }

        ClearQuestion();
        var questions = new List<string>();
        int existingLines = _invoiceData.Draft.Lines.Count;

        if (existingLines > 0)
        {
            questions.Add(existingLines == 1
                ? "Im Formular steht schon eine Position. Sie wird ersetzt."
                : $"Im Formular stehen schon {existingLines} Positionen. Sie werden ersetzt.");
        }

        if (RemembersLayout)
        {
            IReadOnlyList<TableLayout> layouts = await _settingsStore.LoadTableLayoutsAsync(cancellationToken)
                .ConfigureAwait(true);

            if (!TableLayouts.HasRoomFor(layouts, layout))
            {
                Notice = $"Es sind schon {TableLayouts.MaximumCount} Aufbauten gemerkt. Löschen Sie in den "
                         + "Einstellungen einen, oder nehmen Sie das Häkchen weg.";

                return;
            }

            if (TableLayouts.ChangesExisting(layouts, layout))
            {
                questions.Add("Diese Überschriften sind schon mit einer anderen Zuordnung gemerkt. "
                    + "Die alte Zuordnung wird ersetzt.");
            }
        }

        if (questions.Count > 0)
        {
            Question = string.Join(" ", questions);

            return;
        }

        await FinishAsync(cancellationToken).ConfigureAwait(true);
    }

    private bool CanTake() => IsAccepted && !HasQuestion;

    /// <summary>Beantwortet die Rückfrage mit Ja.</summary>
    [RelayCommand]
    public Task ConfirmAsync(CancellationToken cancellationToken = default)
        => HasQuestion ? FinishAsync(cancellationToken) : Task.CompletedTask;

    /// <summary>Beantwortet die Rückfrage mit Nein. Es ändert sich nichts.</summary>
    [RelayCommand]
    public void Cancel() => ClearQuestion();

    private async Task FinishAsync(CancellationToken cancellationToken)
    {
        if (Reading is not { IsAccepted: true, Layout: { } layout } reading)
        {
            return;
        }

        ClearQuestion();
        _invoiceData.TakeTable(reading);

        if (RemembersLayout)
        {
            await RememberAsync(layout, cancellationToken).ConfigureAwait(true);
        }

        Taken?.Invoke();
    }

    /// <summary>Die Positionen sind schon übernommen. Ein Schreibfehler nimmt sie nicht zurück.</summary>
    private async Task RememberAsync(TableLayout layout, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<TableLayout> layouts = await _settingsStore.LoadTableLayoutsAsync(cancellationToken)
                .ConfigureAwait(true);
            TableLayout dated = layout with { SavedOn = DateOnly.FromDateTime(_clock.Now.DateTime) };

            await _settingsStore
                .SaveTableLayoutsAsync(TableLayouts.Remember(layouts, dated), cancellationToken)
                .ConfigureAwait(true);
            _invoiceData.TableMessage += " Der Aufbau ist gemerkt.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _invoiceData.TableMessage += " Der Aufbau konnte nicht gespeichert werden.";
        }
    }
}

/// <summary>Eine Auswahl „Die Überschriften gehen über … Zeilen“.</summary>
public sealed record HeadingRowChoice(int Count, string Text)
{
    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Text;
}

/// <summary>Ein Eintrag der Auswahl, was unter einer Überschrift steht.</summary>
public sealed record ColumnRoleChoice(ColumnRole Role, string Text)
{
    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Text;
}

/// <summary>Eine Überschrift mit ihrer Zuordnung.</summary>
public sealed partial class HeadingViewModel(AssignedHeading heading, bool isLast, Action changed) : ObservableObject
{
    public static IReadOnlyList<ColumnRoleChoice> Roles { get; } =
        [.. ColumnRoleText.Choices.Select(role => new ColumnRoleChoice(role, ColumnRoleText.Of(role)))];

    public string Text { get; } = heading.Text;

    public bool CanSplit { get; } = heading.CanSplit;

    public bool CanJoin { get; } = !isLast;

    public string RoleQuestion => $"Was steht unter „{Text}“?";

    public string SplitText => $"„{Text}“ trennen";

    public string JoinText => $"„{Text}“ mit der nächsten Überschrift verbinden";

    [ObservableProperty]
    private ColumnRole? _role = heading.Role;

    partial void OnRoleChanged(ColumnRole? value) => changed();

    public AssignedHeading ToHeading() => heading with { Role = Role };

    /// <inheritdoc cref="VatCategoryChoice.ToString" />
    public override string ToString() => Text;
}
