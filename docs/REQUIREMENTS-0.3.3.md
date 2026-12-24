# BorstWerk E-Rechnung – Anforderungen Version 0.3.3

## Status

| Anforderung | Stand |
|---|---|
| ER-033-DET-01 – Positionen von Kleinunternehmern erkennen | umgesetzt am 24.12.2026, noch nicht veröffentlicht |
| ER-033-DET-02 – Tabellen und Summen anderer Programme erkennen | umgesetzt am 24.12.2026, noch nicht veröffentlicht |
| ER-033-DET-03 – Weitere Angaben im Rechnungskopf erkennen | umgesetzt am 24.12.2026, noch nicht veröffentlicht |
| ER-033-UI-01 – Schritt 2 oben öffnen | umgesetzt am 24.12.2026, noch nicht veröffentlicht |
| ER-033-UI-02 – Andere PDF beginnt ein neues Formular | umgesetzt am 24.12.2026, noch nicht veröffentlicht |
| ER-033-REL-01 – Version 0.3.3 veröffentlichen | freigegeben am 24.12.2026, Abnahme offen |

Produktgrenzen und allgemeine Qualitätsanforderungen gelten unverändert aus
[`REQUIREMENTS-0.3.0.md`](REQUIREMENTS-0.3.0.md).

## ER-033-DET-01 – Positionen von Kleinunternehmern erkennen

**Status:** Anforderung und Plan am 24.12.2026 freigegeben.

### Problem / Grund

Positionen werden nur übernommen, wenn die Rechnung 7 % oder 19 % Umsatzsteuer
nennt. Eine Rechnung nach § 19 UStG nennt keinen Steuersatz. Kleinunternehmer
erfassen deshalb jede Position, die Steuerkategorie und die Begründung von Hand.

Nachgestellt am 24.12.2026 in der installierten Fassung 0.3.2 mit einer in Word
erstellten Rechnung: zwei Positionen, der Satz „Gemäß § 19 UStG wird keine
Umsatzsteuer berechnet.“ und ein Gesamtbetrag. Kopfdaten und Gesamtbetrag wurden
erkannt, aber keine Position.

Zwei Prüfungen in `PositionDetector` verhindern die Übernahme:

- Ohne Steuerspalte muss das Dokument genau einen Satz von 7 % oder 19 % nennen.
- Die Summenprobe verlangt einen Nettobetrag oder Umsatzsteuer und Brutto.
  Kleinunternehmer nennen oft nur einen Gesamtbetrag.

### Anforderung

Beruft sich die Rechnung ausdrücklich auf § 19 UStG und widerspricht nichts im
Dokument, werden die Positionen als steuerbefreit übernommen.

### Akzeptanzkriterien

1. Als Hinweis zählt nur die ausdrückliche Nennung von § 19 UStG in einer Zeile,
   etwa „§ 19 UStG“, „§19 Abs. 1 UStG“, „§ 19 (1) UStG“ oder „§ 19 des
   Umsatzsteuergesetzes“.
2. Dann erhalten alle Positionen Kategorie E und Steuersatz 0. Die Begründung
   ist mit „Steuerbefreiung für Kleinunternehmer (§ 19 UStG)“ vorbelegt und
   bleibt änderbar.
3. Der Hinweis in Schritt 2 sagt, dass die Steuerbefreiung aus dem Hinweis auf
   § 19 UStG übernommen wurde und zu prüfen ist.
4. Die Summe der Positionen muss einem sicher erkannten Netto-, Gesamt- oder
   Zahlbetrag entsprechen. Sind mehrere erkannt, müssen alle passen.
5. Nichts wird übernommen, wenn das Dokument einen Steuersatz über 0 % oder einen
   Umsatzsteuerbetrag über 0 nennt oder die Zeile die Anwendung von § 19 UStG
   ausschließt, etwa „§ 19 UStG findet keine Anwendung“. Der übliche Satz
   „Umsatzsteuer wird nicht berechnet“ ist kein solcher Ausschluss.
6. Ein fehlender Steuersatz, „0 %“ oder „umsatzsteuerfrei“ ohne Nennung von § 19
   UStG gilt nie als Befreiung. Die Positionen bleiben dann leer wie bisher.
7. Rechnungen mit 7 % oder 19 % werden unverändert erkannt.

### Nicht Bestandteil

- Andere Befreiungen (§ 4 UStG), Reverse Charge und Ausfuhr.
- Prüfung, ob die Kleinunternehmerregelung tatsächlich zutrifft.
- Rabattspalten und Tabellen über mehrere Seiten.

### Geplanter Nachweis

- Tests je Schreibweise und je Ausschluss, jeweils zuerst rot.
- Eine erkannte Rechnung läuft bis zur fertigen Datei und besteht Schematron und
  veraPDF.
- Die Word-Rechnung von oben in der installierten Anwendung.
- Der Tabellenaufbau der älteren Musterrechnung einer IHK, nachgebaut mit
  erfundenen Daten: „Einzelpreis/€“, „4,5 Std.“, nur „Rechnungsbetrag“.

## Gate-2-Plan zu ER-033-DET-01

1. **Neuer `SmallBusinessNoteDetector`** im Ordner `Pdf/Detection`. Er sucht den
   Hinweis zeilenweise und liefert die Fundstelle oder nichts.
2. **`PositionDetector`** erhält das Ergebnis als Eingabe. Mit Hinweis und ohne
   Widerspruch gelten Kategorie E und Satz 0; eine vorhandene Steuerspalte darf
   dann leer sein oder 0 % nennen. Ohne Hinweis bleibt der Weg unverändert.
3. **Summenprobe:** Nur in diesem Fall genügt ein sicher erkannter Gesamt- oder
   Zahlbetrag, weil Netto und Brutto gleich sind.
4. **`DraftPrefiller`** setzt die Begründung; `PrefillNotice` nennt die
   Übernahme. Der Text kommt aus dem vorhandenen Vorschlag in
   `ExemptionReasonDraft` und wird nicht verdoppelt.

| Risiko | Umgang |
|---|---|
| „§ 19“ steht in den AGB oder meint ein anderes Gesetz | „UStG“ oder „Umsatzsteuergesetz“ muss in derselben Zeile stehen |
| Der Satz verneint die Regelung, etwa „§ 19 UStG findet keine Anwendung“ | eigene Negativfälle; „keine Umsatzsteuer“ darf nicht als Verneinung gelten |
| Der Hinweis ist über zwei Zeilen umbrochen | es genügt, wenn „§ 19“ und „UStG“ in einer Zeile stehen; sonst bleiben die Positionen leer wie heute |
| Eine zu locker gewordene Summenprobe wirkt auf andere Rechnungen | gilt nur mit Hinweis; alle vorhandenen Tests bleiben unverändert |

**Brechproben:** Hinweis nicht mehr verlangen; Ausschluss bei Umsatzsteuer
entfernen; Summenprobe entfernen. Jede muss Tests rot machen.

**Diff-Grenze:** die genannten Dateien in `Pdf/Detection`, `InvoiceDataDetector`,
der Vorschlagstext in `InvoiceDraft`, Tests sowie `README.md`,
`KNOWN-LIMITATIONS.md`, `TESTING.md`, `RELEASE-CHECKLIST.md` und `BACKLOG.md`.
Keine Änderung an Regelprüfung, XML oder Formularaufbau.

### Ergänzung bei der Umsetzung

- Im Original der IHK reicht die Bezeichnung über die Mitte zur Mengenspalte
  hinaus. Sie darf deshalb jetzt bis zur Beschriftung der nächsten Spalte gehen.
  Das gilt für alle Tabellen.
- Der Ausschluss von § 19 UStG wird auch in den Nachbarzeilen gesucht, weil der
  Satz umbrochen sein kann.

## ER-033-DET-02 – Tabellen und Summen anderer Programme erkennen

**Status:** Anforderung und Plan am 24.12.2026 freigegeben.

### Problem / Grund

Die Erkennung kennt nur wenige Beschriftungen. Ein einziges unbekanntes Wort im
Tabellenkopf oder in der Summenzeile verwirft alle Positionen.

Gemessen am 24.12.2026 mit dem Kern von 0.3.2:

- **Drei öffentliche Musterrechnungen**, zwei für Kleinunternehmer von einer IHK
  und eine von WISO MeinBüro: bei keiner wurde eine Position übernommen.
- **26 in Word erstellte Rechnungen**, die sich jeweils in einem Punkt
  unterscheiden: bei 9 wurden die Positionen übernommen, bei 17 nicht.

Belegt sind die Aufbauten von WISO, der IHK und einer verbreiteten Excel-Vorlage.
Die übrigen Beschriftungen sind übliche Schreibweisen ohne vorliegendes Original.

**Ein echter Fehler dabei:** Steht in der Zahlungsbedingung ein Betrag nach
Skonto, etwa „2% Skonto Zahlungsbetrag 1.771,68 €“, gilt er als Zahlbetrag der
Rechnung. Das verwirft die Positionen und führt in Schritt 3 zu einem falschen
Hinweis auf abweichende Beträge.

### Anforderung

Übliche Beschriftungen deutscher Rechnungsprogramme werden verstanden. Die Regel,
eine Tabelle ganz oder gar nicht zu übernehmen, und alle Rechenproben bleiben.

### Akzeptanzkriterien

1. Diese Beschriftungen werden zusätzlich verstanden:

   | Spalte | Neu |
   |---|---|
   | Nummer | Nr. |
   | Beschreibung | Artikel, Artikelbezeichnung, Leistungsbeschreibung, „Beschreibung / Leistung“ |
   | Menge und Einheit | ME; „Stunden“ als Menge mit der Einheit Stunde |
   | Einzelpreis | Stundensatz, „Einzelpreis netto“ |
   | Gesamtpreis | Summe, G-Preis, „Gesamt netto“ |

2. Ein Währungszusatz wie „(EUR)“, „(€)“, „in EUR“ oder „/€“ in einer
   Betragsspalte stört nicht. Eine andere Währung verwirft die Tabelle weiterhin.
3. Eine Artikelnummer zwischen Einheit und Bezeichnung ist erlaubt, wie bei WISO:
   „Pos. | Anzahl | Einheit | Artikelnr. | Bezeichnung | Einzelpreis | Gesamtpreis“.
4. Als Summen werden zusätzlich verstanden: „Summe“ als Netto, sofern sie mit
   Steuer und Gesamtbetrag aufgeht, „USt“ ohne Punkt, „Bruttobetrag“ und
   „Endsumme“.
5. Ein Betrag in einer Zeile mit Skonto wird nie Zahl- oder Gesamtbetrag.
6. Unbekannte Spalten, abweichende Zeilensummen und mehrdeutige Köpfe verwerfen
   die Tabelle weiterhin.
7. Bisher erkannte Rechnungen werden unverändert erkannt.

### Nicht Bestandteil

- **Rabattspalten.** Zuerst ist zu entscheiden, wie der Rabatt in der E-Rechnung
  steht. Das wird eine eigene Anforderung.
- **Gruppen mit Überschrift und Zwischensumme** innerhalb der Tabelle. Das
  WISO-Muster enthält sie und bleibt deshalb noch unerkannt; derselbe Aufbau ohne
  Gruppen wird erkannt.
- **Tabellenköpfe über zwei Zeilen**, wie in der neueren IHK-Musterrechnung.
- Tabellen über mehrere Seiten.

### Geplanter Nachweis

- Die 26 Messfälle als dauerhafte Tests. Erwartet: 25 mit Positionen; die
  Rabattspalte wird weiterhin verworfen.
- Zu jeder neuen Beschriftung ein Gegenfall, der weiterhin verworfen wird.
- Zwei Rechnungen laufen bis zur fertigen Datei durch Schematron und veraPDF.

## Gate-2-Plan zu ER-033-DET-02

1. **Messfälle zuerst** als synthetische PDFs, rot mit der heutigen Fassung. Die
   öffentlichen Muster werden nicht ins Repository übernommen, nur ihr Aufbau.
2. **`TotalsDetector`**: Skontozeilen ausschließen, neue Summenbegriffe ergänzen.
   „USt“ zählt nur als ganzes Wort, damit etwa „August“ nicht trifft.
3. **`PositionDetector.HeaderAliases`** erweitern und Währungszusätze nur in
   Betragsspalten überlesen.
4. **`HasSupportedOrder`**: Artikelnummer auch nach Menge und Einheit zulassen.
5. **„Stunden“ als Mengenspalte** liefert die Einheit `HUR`. Eine zusätzliche
   Einheitsspalte macht den Kopf mehrdeutig und verwirft die Tabelle.

| Risiko | Umgang |
|---|---|
| „Summe“ meint Netto oder Brutto | nur übernehmen, wenn Netto, Steuer und Gesamtbetrag aufgehen |
| „Netto“ allein ist heute eine Gesamtspalte und kollidiert mit „Einzelpreis netto“ | die längere, genauere Beschriftung gewinnt; Regel besteht schon |
| Ein neues Wort macht bisher erkannte Köpfe mehrdeutig | alle vorhandenen Aufbauten bleiben als Tests unverändert |

**Brechproben:** Skontoausschluss entfernen; Währungszusatz in jeder Spalte
zulassen; Rechenprobe für „Summe“ entfernen.

**Diff-Grenze:** `PositionDetector`, `TotalsDetector`, zugehörige Tests und die
bei ER-033-DET-01 genannten Dokumente. Keine Änderung an Formular oder XML.

### Ergänzung bei der Umsetzung

- „USt“ zählt wie „Summe“ nur, wenn Netto, Steuer und Gesamtbetrag aufgehen. Sonst
  würde eine Leistung wie „Voranmeldung USt“ zum Steuerbetrag.
- Die neuen Summenbegriffe gelten nur, wenn die Rechnung die Summe nicht schon
  mit einem bisher bekannten Begriff nennt.
- „Einzelpreis/$“ galt bisher als Eurospalte. Fremde Währungszeichen verwerfen den
  Tabellenkopf jetzt auch in dieser Form.
- Zusätzlich verstanden wird „Gesamtpreis netto“.

## ER-033-DET-03 – Weitere Angaben im Rechnungskopf erkennen

**Status:** Anforderung und Plan am 24.12.2026 freigegeben.

### Problem / Grund

In derselben Messung fehlten Angaben, die ausdrücklich in der Rechnung stehen.

### Akzeptanzkriterien

1. „Beleg-Nr.“ und „Belegnr.“ liefern die Rechnungsnummer, „Belegnummer“ wie
   bisher.
2. „Das Rechnungsdatum entspricht dem Leistungsdatum“ übernimmt das erkannte
   Rechnungsdatum als Leistungsdatum, mit dem Zusatz „bitte prüfen“.
   Einschränkungen wie „sofern nicht anders angegeben“ gelten nicht als Angabe.
3. „Leistungsmonat: Dezember 2026“ ergibt den Leistungszeitraum vom ersten bis
   zum letzten Tag des Monats.

### Nicht Bestandteil

- Fälligkeit aus „innerhalb von 14 Tagen“. Das Formular berechnet sie schon aus
  der Firmenvorlage; zwei Quellen könnten sich widersprechen.

## Gate-2-Plan zu ER-033-DET-03

`DocumentFieldDetector` um die Begriffe und die beiden Sätze ergänzen, jeweils
mit rotem Test und Gegenfall. **Diff-Grenze:** `DocumentFieldDetector`, Tests und
Dokumente.

## ER-033-UI-01 – Schritt 2 oben öffnen

**Status:** Anforderung und Plan am 24.12.2026 freigegeben.

### Problem / Grund

Bei der zweiten Rechnung öffnet Schritt 2 an der zuletzt benutzten Scrollstelle.
Der Hinweis, was aus der PDF übernommen wurde und was zu prüfen ist, liegt dann
außerhalb des sichtbaren Bereichs. Beobachtet am 24.12.2026 mit 0.3.2.

### Akzeptanzkriterien

1. Nach „Neue Rechnung“ und nach der Wahl einer anderen PDF beginnt Schritt 2
   oben.
2. Beim Zurückgehen aus Schritt 3 bleibt die Scrollstelle erhalten.
3. Bleibt „Weiter“ wegen eines Befunds in Schritt 2, ändert sich die Scrollstelle
   nicht.

## Gate-2-Plan zu ER-033-UI-01

1. `InvoiceDataView` setzt seinen `ScrollViewer` an den Anfang, sobald das
   ViewModel eine neue Rechnung meldet.
2. Das ViewModel meldet das an den beiden Stellen, an denen es heute schon
   zurückgesetzt wird.

**Nachweis:** Tests für die Meldung im ViewModel, Prüfung der drei Kriterien in
der laufenden Anwendung.

**Diff-Grenze:** `InvoiceDataView`, `InvoiceDataViewModel`, zugehörige Tests und
`RELEASE-CHECKLIST.md`.

### Abweichung bei der Umsetzung

Das Zurücksetzen allein deckt den Wechsel der PDF ohne „Neue Rechnung“ nicht ab.
Auslöser ist deshalb der Übergang aus Schritt 1 mit einer neu eingelesenen PDF.
Dafür wurde auch `MainViewModel` geändert.

## ER-033-UI-02 – Andere PDF beginnt ein neues Formular

**Status:** Korrektur am 24.12.2026 vom Auftraggeber beauftragt.

### Problem / Grund

Wer aus Schritt 2 zurückgeht und eine andere PDF wählt, sieht im Formular weiter
die Angaben der ersten. Nachgestellt am 24.12.2026: Die Rechnungsnummer der
ersten PDF blieb stehen. So kann eine PDF mit den Daten einer anderen Rechnung
verbunden werden.

### Akzeptanzkriterien

1. Mit einer anderen PDF wird das Formular geleert und aus dieser PDF und der
   Firmenvorlage neu gefüllt, wie nach „Neue Rechnung“. Auch die Bestätigung aus
   Schritt 3 gilt nicht mehr.
2. Die Statuszeile sagt, dass das Formular neu ausgefüllt wurde.
3. „Weiter“ ist erst möglich, wenn die gewählte PDF vollständig ausgewertet ist.
4. Wird dieselbe Datei noch einmal gewählt, bleiben alle Eingaben stehen. Maßgeblich
   ist der Inhalt, nicht der Dateiname.
5. Für eine PDF gelten nie die Erkennungsergebnisse einer früheren.

### Entscheidung

Handeingaben zur vorigen PDF werden verworfen und nicht übernommen. Sie gehören
zu einer anderen Rechnung; eine falsche E-Rechnung wiegt schwerer als erneutes
Eintippen.

**Nachweis:** Tests für die Verdrahtung, Prüfung in der laufenden Anwendung.
**Diff-Grenze:** `MainViewModel`, `PdfSelectionViewModel`, Tests und Dokumente.

## ER-033-REL-01 – Version 0.3.3 veröffentlichen

**Status:** Veröffentlichung am 24.12.2026 vom Auftraggeber beauftragt.

- `VersionPrefix` ist `0.3.3` und bleibt die einzige Versionsquelle.
- 0.3.3 hat genau einen festen, neuen ProductCode. Die Codes von 0.1.0 bis 0.3.2
  und der UpgradeCode bleiben unverändert.
- Das Paket entsteht aus dem gemergten, sauberen Stand von `main`. Abgenommen und
  veröffentlicht wird derselbe Dateisatz.
- Installerregeln, Buildskripte und CI bleiben unverändert.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.3.3-WINDOWS.md`](ACCEPTANCE-0.3.3-WINDOWS.md) und
[`RELEASE-NOTES-0.3.3.md`](RELEASE-NOTES-0.3.3.md).

## Entscheidungen

Am 24.12.2026 wie empfohlen freigegeben.

1. **Nur § 19 UStG als Auslöser:** ja. Wörter wie „Kleinunternehmer“
   allein sagen nicht sicher, dass die Rechnung ohne Umsatzsteuer gemeint ist.
2. **Begründung vorbelegen:** ja, weil der Hinweis ausdrücklich in
   der Rechnung steht. Bei Kategorie E von Hand bleibt das Feld weiterhin leer.
3. **Umfang von 0.3.3:** alle vier Punkte, umgesetzt in der
   Reihenfolge DET-02, DET-01, DET-03, UI-01. Rabattspalten, Gruppen und
   mehrzeilige Tabellenköpfe folgen in 0.3.4.
