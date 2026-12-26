using EInvoiceSender.Core.Batch;
using Xunit;

namespace EInvoiceSender.Core.Tests.Batch;

/// <summary>Die Liste mehrerer PDFs und ihre Zustandswechsel (ER-060-BAT-01).</summary>
public sealed class InvoiceBatchTests
{
    private readonly InvoiceBatch _batch = new();

    private BatchPdf Current => Assert.IsType<BatchPdf>(_batch.Current);

    [Fact]
    public void EineEinzelnePdfZeigtKeineListe()
    {
        Start("a.pdf");

        Assert.False(_batch.HasSeveral);
        Assert.False(_batch.CanSkip);
        Assert.False(_batch.CanMoveOn);

        _batch.Mark(Current, BatchPdfState.Done);

        Assert.False(_batch.CanMoveOn);
    }

    [Fact]
    public void EineNeueListeBeginntMitDerErstenUndAllesIstOffen()
    {
        Start("a.pdf", "b.pdf", "c.pdf");

        Assert.Equal("a.pdf", Current.FileName);
        Assert.All(_batch.Items, item => Assert.Equal(BatchPdfState.Open, item.State));
        Assert.Equal("Rechnung 1 von 3", _batch.PositionText);
        Assert.Equal("3 offen", _batch.SummaryText);
    }

    [Fact]
    public void DieAktuelleOffeneLässtSichNurÜberspringen()
    {
        Start("a.pdf", "b.pdf");

        Assert.True(_batch.CanSkip);
        Assert.False(_batch.CanMoveOn);
    }

    [Theory]
    [InlineData(BatchPdfState.Done)]
    [InlineData(BatchPdfState.Skipped)]
    [InlineData(BatchPdfState.Unsuitable)]
    public void NachJedemAbschlussGehtEsZurNächstenOffenen(BatchPdfState state)
    {
        Start("a.pdf", "b.pdf");

        _batch.Mark(Current, state);

        Assert.False(_batch.CanSkip);
        Assert.True(_batch.CanMoveOn);

        OpenNext();

        Assert.Equal("b.pdf", Current.FileName);
        Assert.Equal("Rechnung 2 von 2", _batch.PositionText);
        Assert.Equal(state, _batch.Items[0].State);
    }

    [Fact]
    public void ErledigteWerdenAusgelassenUndAmEndeGehtEsVornWeiter()
    {
        Start("a.pdf", "b.pdf", "c.pdf", "d.pdf");
        _batch.Mark(_batch.Items[1], BatchPdfState.Unsuitable);
        _batch.Open(_batch.Items[2]);
        _batch.Mark(Current, BatchPdfState.Done);

        OpenNext();
        Assert.Equal("d.pdf", Current.FileName);

        _batch.Mark(Current, BatchPdfState.Done);
        OpenNext();
        Assert.Equal("a.pdf", Current.FileName);
    }

    [Fact]
    public void ÜbersprungeneUndAbgelehnteKommenNichtVonSelbstWieder()
    {
        Start("a.pdf", "b.pdf");
        _batch.Mark(_batch.Items[0], BatchPdfState.Skipped);
        _batch.Mark(_batch.Items[1], BatchPdfState.Unsuitable);

        Assert.Null(_batch.FindNextOpen());
        Assert.False(_batch.CanMoveOn);
    }

    [Theory]
    [InlineData(BatchPdfState.Skipped)]
    [InlineData(BatchPdfState.Unsuitable)]
    [InlineData(BatchPdfState.Open)]
    public void ÜbersprungeneLassenSichWiederAufrufenUndSindDannOffen(BatchPdfState state)
    {
        Start("a.pdf", "b.pdf");
        BatchPdf second = _batch.Items[1];
        _batch.Mark(second, state);

        Assert.True(_batch.CanOpen(second));
        _batch.Open(second);

        Assert.Same(second, _batch.Current);
        Assert.Equal(BatchPdfState.Open, second.State);
        Assert.Equal(BatchPdfState.Open, _batch.Items[0].State);
    }

    [Fact]
    public void FertigeUndDieAktuelleLassenSichNichtAufrufen()
    {
        Start("a.pdf", "b.pdf");
        BatchPdf first = _batch.Items[0];
        BatchPdf second = _batch.Items[1];
        _batch.Mark(second, BatchPdfState.Done);

        Assert.False(_batch.CanOpen(first));
        Assert.False(_batch.CanOpen(second));
        Assert.Throws<InvalidOperationException>(() => _batch.Open(second));
    }

    [Fact]
    public void DieselbeDateiZähltNurEinmal()
    {
        Start("a.pdf", "A.PDF", "b.pdf");
        Assert.Equal(2, _batch.Items.Count);

        Assert.Equal(1, _batch.Add([Full("b.pdf"), Full("c.pdf"), Full("c.pdf")]));
        Assert.Equal(["a.pdf", "b.pdf", "c.pdf"], _batch.Items.Select(item => item.FileName));
    }

    [Fact]
    public void AnhängenLässtDieAktuelleUndIhrenStandUnberührt()
    {
        Start("a.pdf");
        _batch.Mark(Current, BatchPdfState.Done);

        _batch.Add([Full("b.pdf")]);

        Assert.Equal("a.pdf", Current.FileName);
        Assert.Equal(BatchPdfState.Done, Current.State);
        Assert.True(_batch.HasSeveral);
        Assert.True(_batch.CanMoveOn);
    }

    [Fact]
    public void OhneAktuelleBleibtDieListeStehenUndLässtSichFortsetzen()
    {
        Start("a.pdf", "b.pdf");
        _batch.Mark(_batch.Items[0], BatchPdfState.Skipped);
        _batch.Mark(_batch.Items[1], BatchPdfState.Skipped);
        _batch.LeaveCurrent();

        Assert.Equal("2 Rechnungen", _batch.PositionText);
        Assert.False(_batch.CanSkip);
        Assert.False(_batch.CanMoveOn);
        Assert.All(_batch.Items, item => Assert.True(_batch.CanOpen(item)));

        _batch.Add([Full("c.pdf")]);
        OpenNext();
        Assert.Equal("c.pdf", Current.FileName);
    }

    [Fact]
    public void DieZusammenfassungNenntJedenVorhandenenStand()
    {
        Start("a.pdf", "b.pdf", "c.pdf", "d.pdf", "e.pdf");
        _batch.Mark(_batch.Items[0], BatchPdfState.Unsuitable);
        _batch.Mark(_batch.Items[1], BatchPdfState.Skipped);
        _batch.Mark(_batch.Items[2], BatchPdfState.Done);

        Assert.Equal("2 offen, 1 fertig, 1 übersprungen, 1 nicht geeignet", _batch.SummaryText);
        Assert.Equal(2, _batch.OpenCount);
    }

    [Fact]
    public void VerwerfenLeertDieListe()
    {
        Start("a.pdf", "b.pdf");

        _batch.Clear();

        Assert.Empty(_batch.Items);
        Assert.Null(_batch.Current);
        Assert.False(_batch.CanMoveOn);
    }

    [Fact]
    public void JedeÄnderungWirdGemeldet()
    {
        int changes = 0;
        _batch.Changed += (_, _) => changes++;

        Start("a.pdf", "b.pdf");
        _batch.Mark(Current, BatchPdfState.Skipped);
        OpenNext();
        _batch.Add([Full("c.pdf")]);
        _batch.LeaveCurrent();
        _batch.Clear();

        Assert.Equal(6, changes);
    }

    private void Start(params string[] names) => _batch.Start(names.Select(Full));

    private void OpenNext() => _batch.Open(Assert.IsType<BatchPdf>(_batch.FindNextOpen()));

    private static string Full(string name) => Path.Combine(Path.GetTempPath(), name);
}
