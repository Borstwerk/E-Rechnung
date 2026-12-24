# Offene Punkte

Nur echte, noch nicht erledigte Aufgaben. Abgeschlossenes gehört nicht
hierher, sondern in die Commit-Historie.

Verbindliche Arbeit für eine konkrete Version steht in der jeweiligen
Requirements-Datei, aktuell in [`REQUIREMENTS-0.3.3.md`](REQUIREMENTS-0.3.3.md).
Wiederkehrende manuelle Release- und Windows-Prüfungen stehen getrennt in
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md).

## Datenerkennung

Reihenfolge nach erwartetem Nutzen. Jeder Punkt braucht eine eigene Anforderung
mit Positiv- und ebenso strengen Negativfällen (DEC-009).

1. **Rabattspalten.** Eine Spalte für Rabatt oder Nachlass verwirft die Tabelle.
   Offen ist, ob der Rabatt als eigene Angabe oder im Einzelpreis landet.
2. **Gruppen und zweizeilige Tabellenköpfe.** Das WISO-Muster enthält Gruppen mit
   Zwischensummen, die neuere IHK-Musterrechnung einen Kopf über zwei Zeilen.
   Beide bleiben deshalb unerkannt.
3. **Tabellen über mehrere Seiten.** Heute muss die Tabelle auf einer Seite
   stehen. Übertrag und wiederholter Kopf müssten sicher erkannt werden.
4. **Kurzformen von Zahlungsbedingungen** wie „14Tg/3%/30“. Skonto und Zahlungsziel
   dürfen dabei nicht verwechselt werden.

## Bedienung

- **Andere PDF ohne „Neue Rechnung“.** Wer aus Schritt 2 zurückgeht und eine
  andere PDF wählt, sieht im Formular weiter die Angaben der ersten. Zu
  entscheiden ist, ob das Formular dann neu gefüllt wird und was mit
  Handeingaben geschieht (beobachtet am 24.12.2026).
- **Felder für Bestellnummer und Kundenreferenz.** Der Entwurf kennt beide Werte,
  das Formular zeigt sie nicht. Manche Empfänger verlangen sie.
- **K (innergemeinschaftliche Lieferung) und O (nicht steuerbar) anbieten.** K
  braucht ein Feld für das Lieferland, O eine XML ohne Steuersatz und
  USt-IdNr. des Verkäufers. Beide sind seit ER-032-TAX-01 nicht mehr wählbar.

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
