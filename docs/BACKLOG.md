# Offene Punkte

Nur echte, noch nicht erledigte Aufgaben. Abgeschlossenes gehört nicht
hierher, sondern in die Commit-Historie.

Verbindliche Arbeit für eine konkrete Version steht in der jeweiligen
Requirements-Datei, zuletzt in [`REQUIREMENTS-0.6.0.md`](REQUIREMENTS-0.6.0.md).
Wiederkehrende manuelle Release- und Windows-Prüfungen stehen getrennt in
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md).

## Datenerkennung

Reihenfolge nach erwartetem Nutzen. Jeder Punkt braucht eine eigene Anforderung
mit Positiv- und ebenso strengen Negativfällen (DEC-009).

1. **Tabellenköpfe über drei Zeilen** oder mit senkrecht zentrierten
   Beschriftungen. Sie verwerfen die Tabelle weiterhin. ER-060-TAB-01 gibt dem
   Anwender dafür eine Zuordnung von Hand.

## Ausgabeformate

- **XRechnung 4.0.** Die endgültige Fassung wird im Frühjahr 2027 erwartet. Sie
  muss ergänzt sein, bevor Version 3.0 ausläuft.

## Bedienung

- **Fehler: Eine einzelne PDF lässt sich in jedem Schritt hereinziehen.** Geschieht das in
  Schritt 3 nach der Bestätigung, bleibt die Bestätigung stehen, und „Weiter“ erzeugt aus der
  neuen PDF eine E-Rechnung mit den Angaben der alten. Gefunden am 26.12.2026 bei
  ER-060-BAT-01, vorhanden mindestens seit 0.5.0. Die Liste mehrerer PDFs ist nicht betroffen,
  dort wird nur angehängt. Naheliegend: ab Schritt 2 nur anhängen oder ablehnen. Sollte vor
  der nächsten Veröffentlichung behoben sein.
- **K (innergemeinschaftliche Lieferung) und O (nicht steuerbar) anbieten.** K
  braucht ein Feld für das Lieferland, O eine XML ohne Steuersatz und
  USt-IdNr. des Verkäufers. Beide sind seit ER-032-TAX-01 nicht mehr wählbar.

## Pakete

- **PDFsharp hat keine Zukunft unter MIT.** Ab 6.5.0 gilt AGPL-3.0 oder eine kostenpflichtige
  Lizenz. 6.2.4 bekommt voraussichtlich keine Korrekturen mehr. Zu entscheiden ist, ob es dabei
  bleibt, eine Lizenz gekauft oder PDFsharp ersetzt wird. Es schreibt die fertige PDF/A-3, ein
  Ersatz wäre also ein großer Umbau.
- **MimeKit 5** ist aufgeteilt. `MimeKit.Core` käme ohne BouncyCastle aus und würde die
  Auslieferung verkleinern. Dagegen stehen viele geänderte Einzelheiten beim Schreiben von
  E-Mails; der `.eml`-Entwurf müsste neu geprüft werden.
- **PDFtoImage 6** bringt neue Fassungen von PDFium und SkiaSharp mit, samt 15 neu zu prüfenden
  Lizenztexten, und verändert womöglich die sichtbare Kopie.
- **xunit 4** verlangt für `dotnet test` unter .NET 10 eine andere Testplattform. Betroffen sind
  `global.json`, die CI und die Anleitungen.

## Code

- **Wiederholung im Eingabeformular auflösen.** Die Karten für Verkäufer und
  Käufer haben denselben Aufbau, unterscheiden sich aber in jedem
  Bindungspfad. Sauber wäre ein gemeinsames `PartyDraft` im Entwurf, an das
  beide Karten mit einer gemeinsamen Vorlage binden – dann verschwinden rund
  200 Zeilen XAML. Der Umbau greift in `InvoiceDraft`, in die Vorbefüllung und
  in die Regelprüfung; er gehört nicht in eine Fehlerbehebung.
- **Herkunftshinweis als eigenes Bedienelement.** Beschriftung, Feld und
  Hinweis stehen heute je Feld ausgeschrieben da. Ein kleines
  ContentControl mit einer Vorlage würde das zusammenfassen. Zurückgestellt,
  weil eine fehlerhafte ControlTemplate erst zur Laufzeit auffällt und die
  Oberfläche hier nicht ausgeführt werden kann.
- **InvoiceDraft verkleinern.** Die Klasse ist groß und enthält neben dem
  Entwurf auch die Umwandlung in das Domänenmodell. Ein erster mechanischer
  Zerlegungsversuch wurde zurückgenommen, weil Textersetzung Zeichenketten,
  FieldPath-Angaben und Namen in Objektinitialisierern veränderte. Ein späterer
  Umbau braucht einen begründeten Plan und werkzeuggestützte Refactorings –
  nicht bloß eine Reaktion auf die Zeilenzahl.

Große Klassen allein sind kein Fehler. `PdfAnalyzer`, `EInvoiceService`,
`InvoiceDraft` oder große XAML-Dateien werden nicht nur deshalb umgebaut, weil
sie viele Zeilen haben. Refactorings brauchen einen konkreten Nutzen für
Wartbarkeit, Testbarkeit oder Risikoreduktion und durchlaufen den normalen
BorstWerk-Planungsprozess.
