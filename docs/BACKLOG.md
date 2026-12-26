# Offene Punkte

Nur echte, noch nicht erledigte Aufgaben. Abgeschlossenes gehört nicht
hierher, sondern in die Commit-Historie.

Verbindliche Arbeit für eine konkrete Version steht in der jeweiligen
Requirements-Datei, zuletzt in [`REQUIREMENTS-0.7.1.md`](REQUIREMENTS-0.7.1.md).
Wiederkehrende manuelle Release- und Windows-Prüfungen stehen getrennt in
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md).

## Ausgabeformate

- **XRechnung 4.0.** Die endgültige Fassung wird im Frühjahr 2027 erwartet. Sie
  muss ergänzt sein, bevor Version 3.0 ausläuft.

## Bedienung

- **Positionen bei 0 % Steuer erkennen.** Die Tabelle wird dann nicht gelesen, auch nicht bei
  innergemeinschaftlichen Lieferungen. Gefunden beim Test von 0.7.0, in 0.6.0 ebenso. Geplant als
  ER-071-DET-01.
- **Tab aus der Tabelle der Positionen in Schritt 2** springt an den Anfang des Formulars statt zum
  nächsten Knopf. Strg+Tab geht richtig. In 0.6.0 ebenso. Geplant als ER-071-UI-01.
- **Ältere Listen für Vorleseprogramme.** Die Erkennungsübersicht in Schritt 1 und die Tabelle der
  Positionen in Schritt 2 nennen für jede Zeile technische Namen wie `DetectionNote { … }`. Gefunden
  bei der Abnahme von 0.6.0, Ursache und Lösung wie bei ER-060-FIX-02.
- **O (nicht steuerbar) anbieten.** Dafür müssten Steuersatz und USt-IdNr. des Verkäufers aus der
  XML entfallen. Nicht wählbar seit ER-032-TAX-01.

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
