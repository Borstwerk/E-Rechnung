# BorstWerk E-Rechnung – Anforderungen Version 0.3.4

Anforderungen, Plan und beide Entscheidungen am 24.12.2026 vom Auftraggeber
freigegeben. Umgesetzt, noch nicht veröffentlicht.

**Ziel:** Rechnungen mit Rabatt, Gruppen und mehreren Seiten übernehmen. Weiter
gilt: lieber eine Tabelle verwerfen als raten (DEC-009).

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-034-DET-01 – Textzeilen zuverlässig zusammensetzen | hoch, betrifft alle Programme | klein |
| ER-034-LIN-01 – Rabatt je Position | hoch | mittel |
| ER-034-DET-02 – Gruppen und Zwischensummen | mittel | mittel |
| ER-034-DET-03 – Tabellen über mehrere Seiten | hoch | groß |
| ER-034-UI-01 – Bestellnummer und Kundenreferenz | mittel | klein |
| ER-034-REL-01 – Version 0.3.4 veröffentlichen | Abschluss | klein |

## ER-034-DET-01 – Textzeilen zuverlässig zusammensetzen

**Problem:** `PdfTextExtractor.BuildLines` rundet die Höhe jedes Wortes auf ein
Raster von 2,5 Punkt, statt den Abstand zu messen. Fast gleich hohe Wörter
können so in zwei Zeilen landen. Gesehen an zwei öffentlichen Mustern: Bei der
neueren IHK-Rechnung steht „Gesamt/€“ dadurch in einer eigenen Zeile, beim
WISO-Muster die Einheit von Position 3.

1. Wörter gehören zur selben Zeile, wenn ihre Grundlinien höchstens 2,5 Punkt
   auseinanderliegen, egal wo sie auf der Seite stehen.
2. Eine Reihe kleiner Versätze verbindet keine echten Nachbarzeilen.
3. Was heute erkannt wird, bleibt gleich: alle Tests und die 26 Word-Rechnungen.

## ER-034-LIN-01 – Rabatt je Position

**Problem:** Eine Rabattspalte verwirft heute die ganze Tabelle. Auch von Hand
lässt sich kein Rabatt eintragen, obwohl Modell, Berechnung und XML ihn schon
kennen (BT-136).

1. Die Positionstabelle bekommt eine Spalte „Rabatt“ als Betrag in Euro.
2. Spalten wie „Rabatt“, „Nachlass“ oder „Rabatt %“ werden gelesen, als Prozent
   oder Betrag. Es muss gelten: Menge × Einzelpreis − Rabatt = Zeilenbetrag.
3. Der Rabatt steht mit dem Grund „Rabatt“ in der E-Rechnung.
4. Ist nicht eindeutig, ob Prozent oder Betrag gemeint ist, wird die Tabelle
   verworfen. Ein Rabatt auf die ganze Rechnung ist nicht Teil dieser Version.

## ER-034-DET-02 – Gruppen und Zwischensummen

1. Gruppenüberschriften ohne Beträge werden übersprungen, aber nur, wenn die
   Gruppe mit einer passenden Zwischensumme endet.
2. Eine Zwischensumme muss der Summe ihrer Positionen entsprechen. Sonst wird
   die Tabelle verworfen.
3. Überschriften und Zwischensummen werden nie zu Positionen.

## ER-034-DET-03 – Tabellen über mehrere Seiten

1. Eine Tabelle geht auf der nächsten Seite weiter, wenn dort derselbe Kopf an
   derselben Stelle steht.
2. „Übertrag“ muss der bisherigen Summe entsprechen und wird keine Position.
3. Fortlaufende Nummern und die Summe über alle Seiten müssen passen.
4. Fehlt der Kopf auf der Folgeseite, wird die Tabelle weiter verworfen.

## ER-034-UI-01 – Bestellnummer und Kundenreferenz

1. Schritt 2 bekommt zwei freiwillige Felder: Bestellnummer (BT-13) und
   Kundenreferenz (BT-10). Beide Werte schreibt die XML schon heute.
2. Die Bestellnummer wird aus eindeutigen Beschriftungen wie „Ihre
   Bestellnummer“ gelesen, sonst bleibt das Feld leer.

## ER-034-REL-01 – Version 0.3.4 veröffentlichen

Veröffentlichung am 24.12.2026 vom Auftraggeber beauftragt.

- `VersionPrefix` ist `0.3.4` und bleibt die einzige Versionsquelle.
- 0.3.4 hat genau einen festen, neuen ProductCode. Alle früheren Codes und der
  UpgradeCode bleiben unverändert.
- Das Paket entsteht aus dem gemergten, sauberen Stand von `main`. Abgenommen und
  veröffentlicht wird derselbe Dateisatz.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.3.4-WINDOWS.md`](ACCEPTANCE-0.3.4-WINDOWS.md) und
[`RELEASE-NOTES-0.3.4.md`](RELEASE-NOTES-0.3.4.md).

## Plan (Gate 2)

Reihenfolge wie in der Tabelle, jeder Punkt als eigener Commit mit roten Tests
und Negativfällen zuerst. DET-01 kommt zuerst, weil alles andere auf den Zeilen
aufbaut. Danach Messung mit den 26 Word-Rechnungen, neuen Word-Rechnungen und
den öffentlichen Mustern, dann vollständige Prüfung und Windows-Abnahme.

**Diff-Grenze:** `PdfTextExtractor`, `PositionDetector`, `DocumentFieldDetector`,
Entwurf und Vorbefüllung, Schritt 2, Tests, Dokumente. Keine neue Abhängigkeit.

**Risiko:** DET-01 ändert die Grundlage der gesamten Erkennung. Verschlechtert
sich eine Rechnung, wird die Regel enger gefasst oder zurückgenommen.

## Nicht in 0.3.4

- Kurzform „14Tg/3%/30“ aus Issue 21: Erst nötig ist Gewissheit, wie Lexware sie
  meint. Skonto- und Zahlungsfrist dürfen nicht verwechselt werden.
- Kategorien K und O, Rabatt auf die ganze Rechnung, OCR, XRechnung.
- Das neuere IHK-Muster bleibt wohl auch danach unerkannt: Im ausgelesenen Text
  fehlt die Menge der ersten Position.

## Entschieden

1. **Rabatt** steht als eigene Angabe in der E-Rechnung und wird nicht im
   Einzelpreis verrechnet. So stimmt sie mit der sichtbaren PDF überein.
2. **Mehrere Seiten** gehören als letzter Punkt zu 0.3.4.

## Nachweis

- Rote Tests vor jeder Umsetzung, Negativfälle für jeden Punkt und zehn
  Brechproben: Jede absichtlich gelockerte Regel fällt in den Tests auf.
- 26 vorhandene und 14 neue Word-Rechnungen sowie öffentliche Muster gemessen.
  Das WISO-Muster liefert jetzt alle acht Positionen, eine Word-Rechnung über
  drei Seiten alle 130. Keine bisher erkannte Rechnung wurde schlechter.
- Drei Durchstiche von der PDF zur fertigen Datei (Rabatt, anderes Programm,
  zwei Seiten mit Gruppen) sind laut Mustang gültig.
- In der laufenden Anwendung geprüft: eine Word-Rechnung mit 60 Positionen,
  Rabatt, Gruppen, zwei Seiten und Bestellnummer. Die erzeugte Datei ist laut
  Mustang gültig, das Original unverändert.
- **Nicht geprüft:** Rechnungen aus echten Programmen mit Rabatt oder mehreren
  Seiten; solche Dateien liegen nicht vor.
