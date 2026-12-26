# BorstWerk E-Rechnung – Anforderungen Version 0.6.0

**Vom 26.12.2026, umgesetzt und noch nicht veröffentlicht. Der Stand je Punkt steht in der Tabelle.**

**Ziel:** Wird eine Rechnung nicht erkannt, zeigt der Anwender der Anwendung einmal, welche
Spalte was ist. Danach klappt es bei jeder weiteren Rechnung mit diesem Aufbau.

| Reihenfolge | Anforderung | Nutzen | Aufwand | Stand |
|---|---|---|---|---|
| 1 | ER-060-QUA-01 – Tabellenerkennung aufräumen | Grundlage für 2 | mittel | umgesetzt |
| 2 | ER-060-TAB-01 – Tabellenaufbau zeigen und merken | hoch | groß | umgesetzt |
| 3 | ER-060-BAT-01 – Mehrere PDFs nacheinander | hoch | mittel | umgesetzt |
| 4 | ER-060-UPD-01 – An neue Versionen erinnern | mittel | klein | umgesetzt |
| 5 | ER-060-DEP-01 – Pakete und Prüfsummen pflegen | Wartung | klein | umgesetzt, PDFsharp bleibt |
| 6 | ER-060-FIX-01 – Hereingezogene PDF ersetzt keine Rechnung in Arbeit | hoch | klein | umgesetzt |
| 7 | ER-060-DET-01 – Tabellenkopf über drei Zeilen lesen | mittel | klein | umgesetzt |
| 8 | ER-060-DET-02 – Rechnungen auf Briefpapier lesen | hoch | klein | umgesetzt |
| 9 | ER-060-FIX-02 – Neue Listen für Vorleseprogramme | mittel | klein | umgesetzt |
| 10 | ER-060-FIX-03 – Fenster passen auf kleine Bildschirme | hoch | klein | umgesetzt |
| 11 | ER-060-REL-01 – Version 0.6.0 veröffentlichen | Abschluss | klein | Probebau abgenommen, endgültiges Paket offen |

TAB-01 braucht QUA-01. TAB-01 und BAT-01 ändern beide `MainViewModel` und laufen deshalb
nacheinander. UPD-01 und DEP-01 sind unabhängig und jederzeit möglich.

## So wird damit gearbeitet

- **Freigabe:** Ein ausdrücklicher Auftrag des Auftraggebers wie „Setz ER-060-QUA-01 um“ gibt
  genau diesen Punkt frei, einschließlich der Empfehlungen unter „Entscheidungen“, sofern er
  nichts anderes sagt. Andere Punkte sind damit nicht freigegeben.
- **Ein Punkt je Sitzung und je Branch**, Name zum Beispiel `feature/er-060-qua-01`. Abgezweigt
  wird vom aktuellen `main`. Ist ein vorausgesetzter Punkt dort noch nicht enthalten, wird
  nicht begonnen, sondern nachgefragt.
- **Am Ende steht ein Pull Request.** Zusammengeführt, veröffentlicht oder gelöscht wird nur
  auf ausdrücklichen Auftrag.
- Commits beginnen mit der Kennung der Anforderung, zum Beispiel
  `ER-060-QUA-01 Kopfzeile in eigene Klasse ziehen`.
- Im selben Pull Request wird die Spalte „Stand“ oben gepflegt und am Ende dieser Datei
  eingetragen, wodurch jedes Akzeptanzkriterium belegt ist. Was nicht geprüft wurde, steht dort
  als nicht geprüft.
- Fällt bei der Arbeit etwas anderes auf, kommt es nach [`BACKLOG.md`](BACKLOG.md) und nicht in
  denselben Pull Request.

**Einrichtung in der Cloud** und was dort nicht prüfbar ist, steht in
[`DEVELOPMENT.md`](../DEVELOPMENT.md#arbeiten-in-einer-cloud-sitzung).

**Fertige Aufträge zum Kopieren:**

```text
Lies AGENTS.md und docs/REQUIREMENTS-0.6.0.md. Setz ER-060-QUA-01 um und öffne einen Pull Request.
```

```text
Lies AGENTS.md und docs/REQUIREMENTS-0.6.0.md. Setz ER-060-TAB-01 um und öffne einen Pull Request.
```

Für die anderen Punkte nur die Kennung austauschen. ER-060-REL-01 braucht den Windows-Rechner,
der Auftrag dafür steht in [`ACCEPTANCE-0.6.0-WINDOWS.md`](ACCEPTANCE-0.6.0-WINDOWS.md).

## Warum gerade das

- **Größte Lücke:** Kennt die Anwendung einen Tabellenkopf nicht, verwirft sie die ganze
  Tabelle. Der Anwender tippt dann alle Positionen ab, und bei der nächsten Rechnung wieder.
  Neue Beschriftungen kamen bisher nur mit einer neuen Version dazu.
- **Mehrere Rechnungen:** Wer am Monatsende zehn Rechnungen hat, wählt heute zehnmal eine Datei.
- **Alte Versionen:** Die meisten Downloads entfallen auf 0.3.0. Die Anwendung weist nirgends
  von sich aus darauf hin, dass es etwas Neueres geben könnte.
- **Code, gemessen am 26.12.2026:** Die 2.211 Kerntests sind grün und durchlaufen rund 77 % der
  Zeilen im Kern. Es gibt keine gemeldeten Sicherheitslücken und keine unterdrückten Warnungen.
  Alle 81 Suchmuster blieben mit absichtlich ungünstigem Text unter 15 Millisekunden; ein
  Zeitlimit dafür ist nicht nötig. Auffällig ist `PositionDetector.cs`: 1.749 Zeilen, seit
  August 2026 19-mal geändert, eine Methode mit rund 220 Zeilen.

## ER-060-QUA-01 – Tabellenerkennung aufräumen

**Zweck:** TAB-01 soll einen Tabellenkopf von außen vorgeben können. Heute stecken Kopf, Zeilen
und Ablauf in einer Klasse. Das ist der konkrete Nutzen, den `BACKLOG.md` für einen Umbau
verlangt.

1. `PositionDetector.cs` wird in klar benannte Teile unter
   `src/EInvoiceSender.Core/Pdf/Detection/` zerlegt. Vorschlag:

   | Datei | Inhalt | Kommt aus |
   |---|---|---|
   | `PositionTableHeader.cs` | Spaltenrollen, Aufbau, Beschriftungen, Lesen des Kopfs | `TryBuildHeader`, `FindHeaderMatches`, `HasSupportedOrder`, `ColumnRole`, `HeaderLayout` |
   | `PositionRowReader.cs` | eine Zeile lesen und nachrechnen | `TryReadPrimaryLine`, `TryAssignCells`, `TryReadAllowance`, `PassesLineEvidence` |
   | `PositionUnits.cs` | Einheiten und ihre Schreibweisen | `UnitMappings`, `TryMapUnit` |
   | `PositionDetector.cs` | Ablauf und Abgleich mit den Rechnungssummen | `Detect`, `DetectTable`, `PassesDocumentTotalsGate` |

2. `DetectTable` und `TryBuildHeader` werden in benannte Schritte geteilt.
3. **Das Verhalten bleibt gleich.** Kein erwartetes Ergebnis in einem bestehenden Test ändert
   sich, auch kein Ablehnungsgrund und keine Nummer in `PositionRejection`.
4. Der Aufruf `PositionDetector.Detect(...)` bleibt für die Tests und `InvoiceDataDetector`
   gleich. `FindHeader` wird auch von `InvoiceKindDetector` benutzt.
5. Kommentare, die eine Regel begründen, wandern mit der Regel mit.

**Vorgehen:** Nach dem Skill `borstwerk-refactoring` unter `.agents/skills/`. Erst verschieben, dann teilen, jeder Schritt ein eigener Commit mit grünen Tests.
Verschoben wird vollständig und nicht mit Suchen und Ersetzen; ein früherer Versuch an
`InvoiceDraft` ist genau daran gescheitert (siehe `BACKLOG.md`).

**Nachweis:** alle Kern- und Integrationstests, Formatprüfung, dazu mindestens fünf Brechproben:
je eine Regel in Kopf, Zeile, Einheit, Übertrag und Summenabgleich kurz absichtlich falsch
machen, und jedes Mal muss ein Test rot werden.

**Nicht enthalten:** `PartyDetector`, `InvoiceDraft`, `PdfAnalyzer` und andere große Klassen.

## ER-060-TAB-01 – Tabellenaufbau zeigen und merken

### Ablauf für den Anwender

1. Hat die Anwendung keinen bekannten Tabellenkopf gefunden (`PositionRejection.NoHeader`),
   steht in Schritt 2 bei den Positionen: „Die Tabelle wurde nicht erkannt.“ mit dem Knopf
   „Spalten zuordnen“.
2. Ein Fenster zeigt die Textzeilen der PDF. Der Anwender wählt die Zeile mit den
   Überschriften, bei mehrzeiligen Köpfen bis zu drei direkt aufeinanderfolgende Zeilen.
3. Zu jeder Überschrift wählt er aus einer Liste, was darunter steht: Positionsnummer,
   Artikelnummer, Bezeichnung, Menge, Einheit, Lieferdatum, Einzelpreis, Rabatt, Gesamtpreis,
   Steuersatz, Steuerbetrag, Bruttobetrag oder „Nicht verwenden“. Bekannte Überschriften sind
   vorausgewählt. Eng stehende Wörter gelten als eine Überschrift und lassen sich trennen.
4. „Prüfen“ liest die Tabelle mit dieser Zuordnung und zeigt die gefundenen Positionen, oder in
   einem Satz, warum es nicht aufgeht.
5. Geht es auf, übernimmt der Anwender die Positionen. Das Kästchen „Diesen Aufbau merken“ ist
   dabei **nicht** vorausgewählt.
6. Bei der nächsten Rechnung mit denselben Überschriften werden die Positionen gleich in
   Schritt 1 gelesen. Die Übersicht nennt: „Positionen: mit Ihrem gemerkten Aufbau gelesen“.
7. In den Einstellungen stehen die gemerkten Aufbauten mit ihren Überschriften und lassen sich
   einzeln löschen.

### Regeln

1. **Die Rechenprüfung bleibt so streng wie jetzt.** Jede Zeile und die Rechnungssumme müssen
   aufgehen (`PassesLineEvidence`, `PassesDocumentTotalsGate`). Eine Zuordnung kann keine
   Prüfung abschalten. Sonst wird nichts übernommen und nichts gemerkt, auch nicht in Teilen.
2. Die eingebaute Erkennung hat Vorrang. Ein gemerkter Aufbau kommt nur zum Zug, wenn sie mit
   `NoHeader` endet. Was heute erkannt wird, ändert sich also nicht.
3. Pflicht sind Bezeichnung, Menge und Einzelpreis. Jede Rolle außer „Nicht verwenden“ gibt es
   höchstens einmal.
4. Verglichen werden die normalisierten Überschriften, in derselben Reihenfolge und
   vollständig. Ähnlich genügt nicht. Die Lage der Spalten kommt immer aus der aktuellen PDF.
5. Passen zwei gemerkte Aufbauten, wird keiner verwendet. Dieselben Überschriften mit anderer
   Zuordnung ersetzen den alten Eintrag nach Rückfrage.
6. Steht unter einer Spalte „Nicht verwenden“ ein Betrag, weist das Fenster darauf hin. Ein
   übergangener Zuschlag darf nicht unbemerkt fehlen.
7. Schon eingetragene Positionen werden nur nach Rückfrage ersetzt. Alle anderen Felder des
   Formulars bleiben, wie sie sind.
8. **Gespeichert werden nur** die Überschriften, ihre Zuordnung und das Datum, in
   `%LOCALAPPDATA%\EInvoiceSender\tabellenaufbau.json`. Keine Beträge, Namen, Dateinamen oder
   Pfade. Zeilen mit einem Betrag lassen sich nicht als Überschrift wählen. Höchstens 20
   Einträge.
9. Eine fehlende oder beschädigte Datei verhindert nichts. Dann gibt es eben keine gemerkten
   Aufbauten. `firmenvorlage.json` wird dafür nicht angefasst.
10. Die Fehlermeldung für GitHub nennt nur, **ob** ein gemerkter Aufbau benutzt wurde, nie die
    Überschriften.
11. Alles ist mit der Tastatur und mit einem Vorleseprogramm bedienbar.

### Hinweise zur Umsetzung

- Die Logik gehört in den Kern: Aufbau, Vergleich, Lesen mit vorgegebenem Kopf. Das Fenster
  zeigt nur an, dann ist fast alles unter Linux testbar.
- Ansatzpunkte: `InvoiceDataDetector.Detect`, `PositionDetector.Detect`, `JsonSettingsStore`
  (atomares Schreiben), `ISettingsStore`, `DetectionOverview`, `ProblemReport`,
  `InvoiceDataViewModel.ApplyDetection`.
- `HasSupportedOrder` lässt nur bestimmte Spaltenfolgen zu, etwa Rabatt zwischen Einzelpreis und
  Gesamtpreis. Beim zugeordneten Kopf bleibt die Regel zunächst bestehen. Gelockert wird sie nur
  mit einem Test, der zeigt, dass eine falsche Zuordnung trotzdem auffällt.
- Neue Ablehnungsgründe kommen in `PositionRejection` hinten dazu, ab Nummer 11.
- Die Entscheidung, warum gemerkt und nicht geraten wird, kommt als DEC-010 in
  [`DECISIONS.md`](DECISIONS.md).

### Nachweis

- unbekannter Kopf: vorher `NoHeader`, mit Zuordnung alle Positionen, danach mit gemerktem
  Aufbau ohne Zutun
- Kopf über drei Zeilen und mehrseitige Tabelle mit wiederholtem Kopf
- Menge und Einzelpreis vertauscht, Netto und Brutto vertauscht, Zuschlagspalte übergangen:
  jeweils keine Übernahme, oder ein begründeter Hinweis, wo die Rechnung rechnerisch gleich
  bleibt. Menge mal Preis ist auch vertauscht gleich; dagegen hilft nur die Vorschau.
- eine Überschrift anders: gemerkter Aufbau greift nicht
- alle bisherigen Erkennungstests unverändert grün
- beschädigte Datei, zwei passende Einträge, Löschen, Obergrenze
- die gespeicherte Datei enthält keinen Wert aus der Rechnung
- am Windows-Rechner: Fenster mit Maus, Tastatur und bei 150 % Skalierung

**Grenze:** Hilft nur bei unbekannten Überschriften. Rechnungen ohne Text, ohne Überschriften,
mit mehreren verschiedenen Tabellen oder ohne sicher erkannte Rechnungssumme bleiben Handarbeit.

## ER-060-BAT-01 – Mehrere PDFs nacheinander

1. „PDF auswählen“ und das Hereinziehen nehmen mehrere PDFs an. Mit einer einzelnen PDF bleibt
   alles genau wie bisher.
2. Die Anwendung zeigt „Rechnung 2 von 5“ und eine Liste mit dem Stand: offen, fertig,
   übersprungen, nicht geeignet.
3. In Schritt 5 führt „Nächste Rechnung“ zur nächsten offenen PDF. Überspringen geht jederzeit.
   Übersprungene lassen sich noch einmal aufrufen.
4. Eine ungeeignete PDF hält die übrigen nicht auf.
5. **Jede Rechnung wird einzeln geprüft und bestätigt.** Es gibt kein „Alle erzeugen“. Auch die
   Zustimmung zur sichtbaren Kopie und zur XRechnung ohne PDF beginnt jedes Mal bei „nein“.
6. Aus der vorigen Rechnung bleibt nichts stehen. Dafür gilt derselbe Weg wie bei „Neue
   Rechnung“ (`BeginInvoiceAsync`).
7. Dieselbe Datei zählt nur einmal. Andere Dateitypen und Ordner werden mit einem Hinweis
   ausgelassen.
8. „Neue Rechnung“ fragt nach, wenn noch PDFs offen sind.
9. Die Liste wird nicht gespeichert. Das steht sichtbar daneben.

**Hinweise zur Umsetzung:** Die Liste mit ihren Zuständen gehört als eigene Klasse in den Kern,
damit sie ohne Oberfläche prüfbar ist. Ansatzpunkte: `MainWindow.xaml.cs` (`IsSinglePdf`,
`OnFileDropped`), `MainViewModel` (`StartOverAsync`, `BeginInvoiceAsync`), `ResultView.xaml`.

**Nachweis:** Tests für alle Zustandswechsel, doppelte Dateien und ungeeignete PDFs; ein Test, der
für jedes Feld belegt, dass nichts aus der vorigen Rechnung übrig bleibt; am Windows-Rechner ein
Durchlauf mit fünf PDFs, davon eine ungeeignet und eine übersprungen.

## ER-060-FIX-01 – Hereingezogene PDF ersetzt keine Rechnung in Arbeit

Gefunden bei BAT-01, am 26.12.2026 vom Auftraggeber zur Behebung freigegeben. Der Fehler steckt
auch in 0.5.0.

**Befund:** Eine einzelne PDF ließ sich in jedem Schritt hereinziehen. Nach der Bestätigung in
Schritt 3 blieb die Bestätigung stehen, und „Weiter“ erzeugte aus der neuen PDF eine E-Rechnung
mit den Angaben der alten.

1. Nur in Schritt 1 ersetzt eine hereingezogene PDF die bisherige.
2. Ab Schritt 2 wird sie an die Liste angehängt. PDF, Eingaben und Bestätigung der Rechnung in
   Arbeit bleiben unverändert, und die Statuszeile sagt das.
3. Dasselbe gilt in Schritt 1, solange die vorige PDF noch geprüft wird.

## ER-060-FIX-02 – Neue Listen für Vorleseprogramme

Gefunden am 26.12.2026 bei der Abnahme am Windows-Rechner. Verletzt Regel 11 von TAB-01.

**Befund:** Die Auswahlfelder in „Spalten zuordnen“ nannten Vorleseprogrammen
`HeadingRowChoice { Count = 1, … }` statt „1 Zeile“. In der Rechnungsliste hießen die Zeilen
ähnlich, und nach dem ersten Wechsel war „Aufrufen“ in jeder Zeile, deren Stand gleich blieb,
für sie nicht mehr erreichbar. Mit Maus und Augen war alles in Ordnung.

1. Auswahlfelder, Rechnungsliste, Überschriften, Vorschau und gemerkte Aufbauten nennen den Text,
   der zu sehen ist.
2. Jeder sichtbare Knopf in Rechnungsliste und gemerkten Aufbauten bleibt nach jeder Änderung der
   Liste erreichbar.

## ER-060-FIX-03 – Fenster passen auf kleine Bildschirme

Ebenfalls bei der Abnahme gefunden. Für die übrigen Fenster steckt der Fehler auch in 0.5.0.

**Befund:** Ein Full-HD-Laptop mit 150 % Skalierung hat weniger Höhe, als die Fenster vorgeben.
Das Hauptfenster ragte oben aus dem Bildschirm, samt Titelleiste. In „Spalten zuordnen“ lagen
„Positionen übernehmen“ und „Schließen“ hinter der Taskleiste.

Beim Öffnen ist kein Fenster größer als der Platz über der Taskleiste. Auf größeren Bildschirmen
bleibt die Größe, wie sie war.

## ER-060-DET-01 – Tabellenkopf über drei Zeilen lesen

Nachgetragen am 26.12.2026, nachdem der Auftraggeber weitere Punkte für 0.6.0 freigegeben hat.
Löst den Negativfall „Kopf über drei Zeilen“ aus ER-041-DET-02 ab.

**Problem:** Steht „Einzel-“ über „preis“ und „Pos.“ senkrecht mittig daneben, sind das in der
PDF drei Textzeilen. Die Anwendung setzt nur zwei zusammen und verwirft die Tabelle, obwohl sie
jede Überschrift kennt.

1. Bis zu drei untereinander stehende Zeilen werden zu einem Kopf zusammengesetzt. Das deckt
   auch Überschriften ab, die mittig neben zweizeiligen stehen.
2. Angenommen wird das Ergebnis nur, wenn jedes Wort zu einer bekannten Überschrift gehört und
   die Zuordnung eindeutig ist, wie bei ein und zwei Zeilen.
3. Köpfe mit einer oder zwei Zeilen werden unverändert gelesen. Auch die Zeile nur mit „EUR“
   darf weiter folgen.
4. Eine Position oder Gruppe wird nie Teil des Kopfes.
5. Auf jeder Seite muss derselbe Kopf stehen.

**Negativfälle:** unbekanntes Wort in der dritten Zeile, vier Zeilen, zu großer Abstand, Wort
unter zwei Spalten, eigenständiger Kopf in den unteren beiden Zeilen.

## ER-060-DET-02 – Rechnungen auf Briefpapier lesen

Nachgetragen am 26.12.2026. Anlass ist die Rückmeldung vom selben Tag in
[Issue 21](https://github.com/Borstwerk/E-Rechnung/issues/21): Bei einer echten Rechnung auf
Briefpapier fehlen Rechnungssteller, Empfänger und Positionen. Die Datei selbst liegt nicht vor.
Die Ursachen unten sind an nachgebauten Rechnungen belegt; ob eine davon dort zutrifft, ist offen.

**Problem:** Vier Eigenheiten von Briefpapier und Druckertreibern lassen Angaben verschwinden:

- Jeder Buchstabe ist für Fettschrift leicht versetzt doppelt gedruckt. Dann wird nichts erkannt.
- Senkrechter Text am Rand gerät in die Zeile, auf deren Höhe er beginnt.
- Der Absender über dem Anschriftfeld steht in zwei Zeilen; sein Name gilt als zweiter Empfänger.
- Die Überschrift heißt nur „Rechnung“, die Nummer steht im Block rechts.

1. Derselbe Buchstabe zählt nur einmal, wenn er höchstens ein Zehntel der Schriftgröße versetzt
   ist. Der Wert gilt für alle Zeichen gleich, damit nie nur ein Teil einer Nummer bereinigt wird.
2. Je Seite zählt nur Text in der Richtung, in der der meiste steht.
3. Was in der Anschriftspalte bis einschließlich zum Ort des Absenders steht, ist nie der Käufer.
4. „Rechnung“ ohne Nummer genügt als Überschrift, wenn es keine mit Nummer gibt und über der
   Anschrift eine Absenderzeile steht. Sonst könnte die Anschrift der eigene Briefkopf sein.

**Negativfälle:** größerer Versatz, echte Doppelbuchstaben, waagerechter Text in der Tabelle, Name
über der Anschrift ohne Ort, Überschrift ohne Nummer und ohne Absenderzeile.

**Nicht enthalten:** eine waagerechte Spalte mit Kontaktdaten neben der Tabelle. Sie verwirft die
Tabelle weiterhin, siehe ER-070-DET-01.

## ER-060-UPD-01 – An neue Versionen erinnern

**Empfehlung: ohne Internet.** Seit ER-035-UPD-01 baut die Anwendung selbst keine Verbindung
auf, und ein Test wacht darüber. Das ist ein Versprechen an die Anwender und soll bleiben.

1. Ist die installierte Version älter als 90 Tage, steht beim Start ein Hinweis: „Diese Version
   ist vom 26.12.2026. Vielleicht gibt es inzwischen eine neuere.“
2. „Nachsehen“ öffnet die Downloadseite im Browser, dieselbe Adresse wie im Fenster „Über …“.
   „Später“ blendet den Hinweis für 30 Tage aus.
3. Der Hinweis behauptet nie, dass es eine neue Version gibt. Er sperrt nichts, verdeckt nichts
   und lässt sich in den Einstellungen abschalten.
4. Das Datum der Veröffentlichung steht als fester Wert neben `VersionPrefix` in
   `Directory.Build.props`. Liegt die Uhr des Rechners davor, erscheint kein Hinweis.
5. `UpdateLinkTests.DasProgrammEnthältKeineNetzwerkfunktion` bleibt unverändert grün.

**Nachweis:** Tests mit fester Uhr für 89, 90 und 91 Tage, „Später“, abgeschaltet und falsche Uhr.

**Grenze:** Wer schon 0.3.0 benutzt, sieht davon nichts. Das hilft erst ab 0.6.0.

## ER-060-DEP-01 – Pakete und Prüfsummen pflegen

Stand 26.12.2026. Jedes Paket ist ein eigener Commit mit allen Tests.

| Paket | jetzt | innerhalb der Hauptversion | neueste |
|---|---|---|---|
| PDFtoImage | 5.3.0 | 5.4.0 | 6.1.0 |
| PdfSharp | 6.2.4 | 6.5.1 | 6.5.1 |
| PdfPig | 0.1.15 | 0.1.16 | 0.1.16 |
| MimeKit | 4.17.0 | 4.18.2 | 5.2.0 |
| Microsoft.Extensions.*, ProtectedData | 10.0.10 | 10.0.16 | 11.0.1 |
| Microsoft.NET.Test.Sdk | 18.8.1 | 18.13.0 | 18.13.0 |
| xunit.v3 | 3.2.2 | – | 4.0.4 |
| xunit.runner.visualstudio | 3.1.5 | – | 4.0.2 |

1. Zuerst die mittlere Spalte. Eine neue Hauptversion nur, wenn ihre Änderungsliste gelesen ist
   und der Umstieg klein bleibt; sonst bleibt sie mit Begründung liegen.
2. `Microsoft.Extensions.*` bleibt bei 10, passend zu .NET 10.
3. PdfSharp, PdfPig und PDFtoImage verändern Lesen oder Schreiben von PDFs. Hier zählen auch die
   externen Prüfwerkzeuge und die Erkennungstests, nicht nur der grüne Bau.
4. Lizenzen prüfen und die Hinweise in `docs/THIRD-PARTY-NOTICES.md` und
   `installer/Drittanbieterhinweise` anpassen.
5. `.github/dependabot.yml` meldet einmal im Monat neue Paket- und Action-Versionen als Pull
   Request, gebündelt. Hauptversionen von `Microsoft.Extensions.*` sind ausgenommen. Automatisch
   zusammengeführt wird nichts.
6. `SHA256SUMS.txt` bekommt Unix-Zeilenenden, damit `sha256sum -c` auch unter Linux geht. Stelle:
   `WriteAllLines` in `build/Release-Packaging.psm1`. Dazu ein Test in
   `build/Test-ReleasePackaging.ps1`, der ein Wagenrücklaufzeichen ablehnt.

**Nachweis:** alle Tests, Golden Master ohne ungewollte Änderung, externe Prüfwerkzeuge in der CI
grün, Paketierungstests.

## ER-060-REL-01 – Version 0.6.0 veröffentlichen

Nur am Windows-Rechner und nur mit ausdrücklicher Freigabe, nach
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md):

1. Version, fester ProductCode, Veröffentlichungsdatum, README, bekannte Grenzen, Release Notes
   und Abnahmeprotokoll.
2. Update von 0.5.0, Sperre gegen ältere Versionen, Reparatur, Deinstallation und
   Neuinstallation. `firmenvorlage.json` und `tabellenaufbau.json` bleiben dabei erhalten.
3. Die neuen Fenster mit Maus und Tastatur durchgehen, je eine ZUGFeRD-Datei und eine
   XRechnung erzeugen und extern prüfen.

## Entscheidungen

Ohne andere Ansage gilt die Empfehlung.

| Frage | Empfehlung | Alternative |
|---|---|---|
| Hinweis auf neue Versionen | nach Alter, ohne Internet, abschaltbar | Abfrage bei GitHub, nur nach Einschalten. Bricht mit ER-035-UPD-01 und braucht eine eigene Entscheidung in `DECISIONS.md`. |
| Aufbau merken | erst nach Ankreuzen | immer merken |
| Mehrere PDFs | jede einzeln bestätigen | alle auf einmal erzeugen; widerspricht der Regel, dass der Anwender jede Rechnung vergleicht |

## Risiken

- **Falsche Zuordnung:** Der schwerste Fehler wären übernommene, aber falsche Positionen. Dagegen
  stehen Rechenprüfung, Vorschau und Schritt 3.
- **Umbau verändert unbemerkt die Erkennung:** Dagegen stehen die bestehenden Tests und die
  Brechproben. Echte Rechnungen vieler Programme liegen nicht vor.
- **Oberfläche in der Cloud nicht sichtbar:** Fenster aus TAB-01, BAT-01 und UPD-01 gelten erst
  nach dem Durchgang am Windows-Rechner als geprüft.

## Nicht in 0.6.0

- XRechnung 4.0; die endgültige Fassung wird im Frühjahr 2027 erwartet
- Kundenverwaltung, Rechnungsnummern, Buchhaltung, Versand
- Anzeige empfangener Rechnungen über das vorhandene Prüffenster hinaus
- Texterkennung für eingescannte Rechnungen, KI-Erkennung, Word- und Excel-Dateien
- Gemerkte Aufbauten austauschen oder hochladen
- Umbau von `InvoiceDraft`, gemeinsames `PartyDraft`

**Macht der Auftraggeber selbst:** ein Antrag auf kostenlose Signatur für Open-Source-Programme,
etwa bei der [SignPath Foundation](https://signpath.org/). Damit entfiele der Hinweis auf den
unbekannten Herausgeber. Ob das Projekt angenommen wird, ist offen. Eine Zusage bekäme eine
eigene Anforderung.

## Nachweise

Hier trägt jede Umsetzung ihre Akzeptanzkriterien und Belege ein.

### ER-060-QUA-01, 26.12.2026

| Kriterium | Beleg |
|---|---|
| 1. In benannte Teile zerlegt | `PositionTableHeader`, `PositionRowReader`, `PositionUnits`, `PositionDetector`. Abweichend vom Vorschlag steht die Schleife über die Tabellenzeilen in einer fünften Datei, `PositionTableBody`. `PositionDetector.cs` hat noch 334 statt 1.749 Zeilen. |
| 2. `DetectTable` und `TryBuildHeader` geteilt | Beide enthalten nur noch den Ablauf; jede Zeilenart und jede Kopfprüfung hat eine eigene Methode. |
| 3. Verhalten gleich | Kein bestehender Test geändert. Alte und neue Fassung lieferten für 20.000 zufällig verfremdete Tabellen dasselbe Ergebnis, darunter 4.141 gelesene und alle zehn Ablehnungsgründe. |
| 4. Aufrufe gleich | `PositionDetector.Detect` und `FindHeader` unverändert, ebenso alle Aufrufer |
| 5. Begründungen mitgewandert | Zeilenvergleich nach dem Umzug: Es änderten sich nur Sichtbarkeit, Klassennamen und Rahmen. |

- **Vorher geschlossene Lücke:** Kein Test prüfte den genannten Ablehnungsgrund.
  `PositionRejectionTests` deckt jetzt alle zehn ab, 17 neue Tests vor dem Umbau.
- **Brechproben:** 19 Regeln in Kopf, Zeile, Einheit, Übertrag, Ablauf und Summenabgleich, vor und
  nach dem Umbau dieselben. 18 machen einen Test rot. Die Prüfung auf zwei gleich gute
  Beschriftungen bleibt grün, weil die Prüfung auf übrige Wörter denselben Kopf schon verwirft.
- **Tests:** 2.228 Kerntests und 103 Integrationstests grün, Bau ohne Warnung, Formatprüfung sauber.
- **Nicht geprüft:** echte Rechnungen anderer Programme; die Vergleichstabellen sind künstlich.
  In der Cloud-Sitzung übersprungen sind 54 Integrationstests, weil sich Mustang dort nicht laden
  ließ. Maßgeblich dafür ist der Lauf der CI.

### ER-060-DEP-01

Abweichung von der Tabelle oben: **PdfSharp bleibt bei 6.2.4.** Ab 6.5.0 steht es unter
AGPL-3.0 oder einer kostenpflichtigen Lizenz, 6.2.4 unter MIT.

| Kriterium | Beleg |
|---|---|
| 1 mittlere Spalte, je Paket ein Commit | fünf Commits. Vor jedem liefen alle Kern- und Integrationstests mit den externen Prüfwerkzeugen, danach die Gegenprüfung der Golden Master |
| 1 neue Hauptversionen | Änderungslisten gelesen. PDFtoImage 6, MimeKit 5 und xunit 4 bleiben liegen, weil der Umstieg nicht klein ist; Gründe in [`BACKLOG.md`](BACKLOG.md) |
| 2 `Microsoft.Extensions.*` bei 10 | 10.0.16, auch `ProtectedData` |
| 3 Lesen und Schreiben von PDFs | Erkennungstests und externe Prüfwerkzeuge je Commit grün. PDFium und SkiaSharp sind mit PDFtoImage 5.4.0 unverändert |
| 4 Lizenzen und Hinweise | an NuGet-Paketen und Quelltext-Tags geprüft, `ThirdPartyNoticeTests` grün. MimeKit 4.18.2 hat keinen Tag; der Text stammt von 4.18.1 und ist gleich wie bei 4.17.0 |
| 5 Dependabot | `.github/dependabot.yml`, zusätzlich ohne `ProtectedData` 11 und ohne PdfSharp ab 6.5. GitHub hat die Datei geprüft und angenommen |
| 6 Unix-Zeilenenden | `Test-ReleasePackaging.ps1` lehnt ein Wagenrücklaufzeichen ab; `sha256sum -c` unter Linux ausgeführt |

Die eigene Vorgabe für `System.Security.Cryptography.Pkcs` entfällt. MimeKit 4.18.2 verlangt
selbst 10.0.13; angreifbar sind Fassungen bis 10.0.12.

**Nicht geprüft:** Installation und Start auf einem Windows-Rechner.

### ER-060-UPD-01

| Kriterium | Beleg |
|---|---|
| 1 Hinweis ab mehr als 90 Tagen, mit Wortlaut | `UpdateReminderTests`: 89 und 90 Tage ohne, 91 Tage mit Hinweis |
| 2 „Nachsehen“ und „Später“ | `UpdateReminderTests`: nach „Später“ 29 Tage still, am 30. wieder da; dieselbe Adresse wie „Über …“ im Quelltext geprüft |
| 3 behauptet nichts, sperrt nichts, abschaltbar | Wortlaut und abgeschalteter Hinweis geprüft; eigene Zeile im Fenster, Schalter in den Einstellungen im Quelltext geprüft |
| 4 festes Datum neben `VersionPrefix`, falsche Uhr | `VersioningTests` und `UpdateReminderTests`, Uhr vor der Veröffentlichung und „Später“ aus der Zukunft |
| 5 keine Netzwerkfunktion | `UpdateLinkTests.DasProgrammEnthältKeineNetzwerkfunktion` unverändert grün |

**Nicht geprüft:** das Aussehen und die Bedienung im laufenden Fenster. Das geht nur unter
Windows und steht in der [Release-Checkliste](RELEASE-CHECKLIST.md).

### ER-060-DET-01

| Kriterium | Beleg |
|---|---|
| 1 bis zu drei Zeilen, auch mittig | `TwoLineHeaderTests`: fünf Köpfe über drei Zeilen, dazu einer mit halber Zeile Versatz |
| 2 nur mit bekannten Überschriften | `TwoLineHeaderTests`: sieben Gegenfälle |
| 3 eine und zwei Zeilen wie bisher | 20.000 künstliche Tabellen alt und neu verglichen: kein Unterschied |
| 4 keine Position oder Gruppe im Kopf | bisherige Tests unverändert grün |
| 5 auf jeder Seite derselbe Kopf | `DreizeiligerKopfAufJederSeite` |

- **Vergleich mit dreizeiligen Köpfen:** 20.000 Tabellen, 3.083 vorher gelesen, 3.692 danach. Bei
  keiner vorher und nachher gelesenen ändert sich ein Wert. Fünf vorher gelesene werden jetzt
  verworfen, weil weiter unten eine zweite Tabelle mit eigenem Kopf steht, die vorher unbemerkt
  blieb.
- **Ein Test geändert:** `DreizeiligerKopfVerwirftDieTabelle` hielt die bisherige Grenze fest. Sein
  Kopf gehört jetzt zu den lesbaren.
- **Brechproben:** sieben Regeln. Vier machten einen Test rot; die drei übrigen gab es schon
  vorher, ohne dass ein Test sie prüfte. Jetzt sind alle sieben abgesichert.
- **Tests:** 2.302 Kerntests und 157 Integrationstests grün, Formatprüfung sauber.

**Nicht geprüft:** echte Rechnungen anderer Programme.

### ER-060-DET-02

| Kriterium | Beleg |
|---|---|
| 1 Doppeldruck | `DoppeltGedruckterTextZähltEinmal`, `WeiterVersetzterDoppeldruckErgibtKeineFalschenWerte`, `EchteDoppelbuchstabenUndZiffernBleiben` |
| 2 senkrechter Text | `SenkrechterTextAmRandStörtNicht` an sechs Stellen, Gegenfall waagerecht |
| 3 Absender in zwei Zeilen | `AbsenderInZweiZeilenIstNichtDerKäufer`, Gegenfall ohne Ort |
| 4 Überschrift ohne Nummer | `ÜberschriftOhneNummerGenügtMitAbsenderzeile`, drei Gegenfälle, `ZweiteÜberschriftOhneNummerStörtNicht` |

- **Bibliotheksfunktion verworfen:** `DuplicateOverlappingTextProcessor` aus PdfPig richtet den
  Versatz nach der Breite des Zeichens. Aus „5012“ würde „50112“.
- **Brechproben:** Zehn Änderungen an den Regeln machten je mindestens einen Test rot. Eine elfte
  ließ sich nicht bauen; denselben Fall deckt eine der zehn ab.
- **Tests:** 2.391 Kerntests und 157 Integrationstests mit externen Prüfwerkzeugen grün,
  Formatprüfung sauber, Bau der Anwendung ohne Warnung.

**Nicht geprüft:** die Rechnung aus Issue 21 und andere echte Rechnungen auf Briefpapier.

### ER-060-FIX-01

| Kriterium | Beleg |
|---|---|
| 1 bis 3 | `AbSchrittZweiErsetztKeineDateiDieRechnungInArbeit`, vor der Behebung rot. Durchlauf wie bei BAT-01 mit einer weiteren PDF in den Schritten 2, 3 und 5 und während der Prüfung: vorher fünf Abweichungen, danach keine |

Das Hereinziehen im laufenden Fenster ist am Windows-Rechner geprüft, siehe
[Abnahmeprotokoll](ACCEPTANCE-0.6.0-WINDOWS.md).

### ER-060-FIX-02

| Kriterium | Beleg |
|---|---|
| 1 sichtbarer Text | `ScreenReaderListTests`, vor der Behebung rot; im laufenden Fenster über die Schnittstelle gelesen, die auch Vorleseprogramme nutzen |
| 2 Knöpfe erreichbar | `ZeilenNeuGefüllterListenGleichenNurSichSelbst`, vorher rot; im Fenster eine unveränderte Zeile über diese Schnittstelle aufgerufen, vorher nicht möglich |

**Nicht geprüft:** mit laufender Sprachausgabe selbst. Ältere Listen nennen weiterhin technische
Namen, siehe [`BACKLOG.md`](BACKLOG.md).

### ER-060-FIX-03

`WindowFitTests`, vorher rot. Bei 200 % auf 2560 × 1440, das entspricht Full HD mit 150 %, lagen
Hauptfenster, „Spalten zuordnen“ und Einstellungen vorher teils außerhalb der Arbeitsfläche und
danach vollständig darin. Bei 150 % auf demselben Bildschirm ändert sich nichts.

**Grenze:** Maßgeblich ist der Hauptbildschirm. „Über …“ hat keine feste Höhe und ist nicht dabei.

### ER-060-BAT-01

„Durchlauf“ meint einen Probelauf in der Cloud mit den echten ViewModels und dem echten Kern,
aber ohne Fenster: fünf PDFs, davon eine beschädigt, eine mit fehlenden Schriften und
übersprungen, drei erzeugt. Er liegt nicht im Repository.

| Kriterium | Beleg |
|---|---|
| 1 mehrere PDFs annehmen, einzelne wie bisher | `PdfDropTests`, `InvoiceBatchFlowTests`; Durchlauf: eine einzelne PDF zeigt keine Liste, eine andere ersetzt sie |
| 2 „Rechnung 2 von 5“ und Liste mit Stand | `InvoiceBatchTests` für Position, Zusammenfassung und jeden Stand |
| 3 „Nächste Rechnung“, Überspringen, wieder aufrufen | `InvoiceBatchTests` für alle Wechsel, `WizardFinishTests`; Durchlauf aus den Schritten 1, 2 und 5 |
| 4 Ungeeignete hält nicht auf | Durchlauf mit beschädigter und mit inzwischen gelöschter PDF |
| 5 jede einzeln bestätigt | `InvoiceBatchFlowTests`: nur ein Weg zur Erzeugung, Zustimmungen beginnen bei „nein“; Durchlauf ebenso |
| 6 nichts bleibt stehen | `JedesFeldJedesSchrittsWirdZurückgesetzt` und `InvoiceDraftResetTests`; Durchlauf vergleicht 140 Angaben der Schritte 2 bis 5 nach jedem Wechsel mit dem Anfangszustand |
| 7 Doppelte, andere Dateitypen, Ordner | `InvoiceBatchTests`, `PdfDropTests` |
| 8 Rückfrage bei „Neue Rechnung“ | `InvoiceBatchFlowTests`; Durchlauf mit „Nein“ |
| 9 nicht gespeichert, steht daneben | `InvoiceBatchFlowTests` |

Der Durchlauf mit fünf PDFs am Windows-Rechner steht im
[Abnahmeprotokoll](ACCEPTANCE-0.6.0-WINDOWS.md). **Nicht geprüft:** die Liste nur mit der Tastatur.

### ER-060-TAB-01

„Durchlauf“ meint wie bei BAT-01 einen Probelauf mit den echten ViewModels, aber ohne Fenster. Er
liegt nicht im Repository.

| Regel | Beleg |
|---|---|
| 1 Rechenprüfung gleich streng | `TableAssignmentTests` für falsche Summe, Netto und Brutto vertauscht, übergangenen Zuschlag. Fenster und gemerkter Aufbau rufen dieselbe Prüfung auf |
| 2 eingebaute Erkennung hat Vorrang | `EingebauteErkennungHatVorrang`; alle 2.285 bisherigen Kerntests unverändert grün |
| 3 Pflichtspalten, jede Rolle einmal | `TableAssignmentTests` |
| 4 genau dieselben Überschriften | Gegenfälle mit anderer, fehlender und zusätzlicher Überschrift; verschobene Spalten stören nicht |
| 5 zwei passende, Ersetzen nach Rückfrage | `ZweiPassendeAufbautenHebenSichAuf`, `TableLayoutStoreTests`; Rückfrage im Durchlauf |
| 6 Hinweis auf übergangene Beträge | geprüft bei Erfolg und bei Ablehnung |
| 7 Ersetzen nur nach Rückfrage, andere Felder bleiben | `ÜbernehmenErsetztNurDiePositionen`, `EigenerBefreiungsgrundBleibtBeimErsetzen`; „Ja“ und „Nein“ im Durchlauf |
| 8 gespeichert nur Überschriften, Zuordnung, Datum | `TableLayoutStoreTests` vergleicht die ganze Datei; Obergrenze geprüft |
| 9 fehlende oder beschädigte Datei | `TableLayoutStoreTests`; Durchlauf mit Schreibfehler: Positionen trotzdem übernommen |
| 10 Fehlermeldung nennt nur, ob | `FehlermeldungNenntNurObEinAufbauBenutztWurde` |
| 11 Tastatur und Vorleseprogramm | `TableAssignmentWindowTests`; am Windows-Rechner vollständig ohne Maus bedient; für Vorleseprogramme siehe FIX-02 |

- **Vertauschte Menge und Einzelpreis** gehen rechnerisch auf. Das Fenster weist bei jeder
  gelesenen Tabelle darauf hin.
- **Kommt über die Regeln hinaus dazu:** Rabatt oder Zuschläge auf die ganze Rechnung, mit denen
  die Tabelle nachgerechnet ist, kommen mit, solange im Formular noch keine stehen.
- **Brechproben:** 19 Regeln einzeln falsch gemacht. 17 machten sofort einen Test rot. Für die
  beiden übrigen, den vollständigen Vergleich und die Fehlermeldung, sind Tests geschärft.
- **Tests:** 2.354 Kerntests und 157 Integrationstests grün, keiner übersprungen, Bau der
  Anwendung ohne Warnung, Formatprüfung sauber.

Das laufende Fenster ist am Windows-Rechner geprüft, siehe
[Abnahmeprotokoll](ACCEPTANCE-0.6.0-WINDOWS.md). **Nicht geprüft:** echte Rechnungen anderer
Programme; alle Tabellen in den Tests sind künstlich.

### ER-060-REL-01

Vorbereitet am 26.12.2026: Version, fester ProductCode, bekannte Grenzen, Release Notes und
[Abnahmeprotokoll](ACCEPTANCE-0.6.0-WINDOWS.md) mit allen automatischen Vorprüfungen. Die
README-Umstellung liegt auf `feature/er-060-readme` und kommt erst nach der Veröffentlichung
dazu, vorher gibt es die Downloads nicht.

Ein Probebau ist am Windows-Rechner abgenommen. Dabei fielen FIX-02 und FIX-03 auf.

**Offen:** das endgültige Paket aus dem gemergten Stand mit diesen Korrekturen.
