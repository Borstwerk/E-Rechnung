namespace EInvoiceSender.Core.Pdf.Detection;

/// <summary>
/// Warum keine Positionen übernommen wurden.
///
/// Die Zahl steht in Meldungen von Anwendern und darf sich deshalb nicht
/// ändern. Neue Gründe kommen hinten dazu.
/// </summary>
public enum PositionRejection
{
    None = 0,
    NoHeader = 1,
    SeveralTables = 2,
    VatRateUnclear = 3,
    CarryMismatch = 4,
    NumberingBroken = 5,
    LineNotUnderstood = 6,
    EndNotFound = 7,
    PositionsAfterEnd = 8,
    AllowanceMismatch = 9,
    TotalsMismatch = 10,

    /// <summary>Mehrere gemerkte Aufbauten passen. Dann wird keiner verwendet.</summary>
    SeveralLayouts = 11,
}
