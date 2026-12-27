# BorstWerk E-Rechnung – Anforderungen Version 0.7.1

**Freigegeben am 26.12.2026: DET-01 und UI-01 nach Empfehlung. Veröffentlichung am 27.12.2026
beauftragt.**

**Ziel:** Zwei kleine Mängel beheben, die beim Test von 0.7.0 aufgefallen sind. Beide gab es schon
in 0.6.0.

| Reihenfolge | Anforderung | Nutzen | Aufwand | Stand |
|---|---|---|---|---|
| 1 | ER-071-DET-01 – Positionen mit 0 % Steuer lesen | hoch | mittel | umgesetzt und getestet |
| 2 | ER-071-UI-01 – Mit Tab durch die Tabellen in Schritt 2 | mittel | klein | umgesetzt und getestet |
| 3 | ER-071-REL-01 – Version 0.7.1 veröffentlichen | Abschluss | klein | vorbereitet, Abnahme des Pakets offen |

DET-01 und UI-01 sind unabhängig voneinander. Für Freigabe, Branches und Nachweise gelten die Regeln
aus [`REQUIREMENTS-0.6.0.md`](REQUIREMENTS-0.6.0.md#so-wird-damit-gearbeitet), mit `er-071` im
Branchnamen.

## ER-071-DET-01 – Positionen mit 0 % Steuer lesen

**Problem:** Bei Reverse Charge, Ausfuhr und Lieferungen in andere EU-Staaten bleibt die Tabelle leer.
Der Anwender tippt jede Position ab.

**Ursache:** `PositionRowReader` lässt in der Steuerspalte nur 7 % und 19 % zu, `PositionDetector` ohne
Steuerspalte ebenso. Die einzige Ausnahme ist der Hinweis auf § 19 UStG. Das war Absicht
(ER-033-DET-01, Punkt 6): 0 % sagt nicht, **warum** keine Steuer anfällt, und ein geratener Grund wäre
eine falsche Rechnung. Die Positionen lassen sich aber lesen, ohne den Grund zu raten.

### Regeln

1. Positionen mit 0 % werden gelesen, wenn eines davon zutrifft:
   - Die Steuerspalte nennt in der Zeile ausdrücklich 0, etwa „0 %“ oder „0,00 %“. Eine leere Zelle
     genügt nicht.
   - Es gibt keine Steuerspalte, und das Dokument nennt als einzigen Steuersatz 0 %.
   - Es gibt keine Steuerspalte und keinen Steuersatz, aber genau einen Grund nach Regel 2.
2. Als Grund zählt nur eine ausdrückliche Angabe:

   | Angabe in der Rechnung | Steuerkategorie |
   |---|---|
   | „innergemeinschaftliche Lieferung“, § 4 Nr. 1b oder § 6a UStG | K |
   | „Steuerschuldnerschaft des Leistungsempfängers“, „Reverse Charge“, § 13b UStG | AE |
   | „Ausfuhrlieferung“, § 4 Nr. 1a oder § 6 UStG | G |
   | § 19 UStG | E, wie bisher |

3. Steht genau ein Grund da, bekommen alle Positionen mit 0 % diese Kategorie, und die Begründung ist
   wie bei der Auswahl von Hand vorbelegt. Schritt 2 sagt, woher das kommt und dass es zu prüfen ist.
4. **Steht kein Grund da oder stehen mehrere da, wird keiner geraten.** Die Positionen kommen mit 0 %
   in die Tabelle, und die Kategorie bleibt offen: Das Formular verlangt wie heute eine andere
   Steuerkategorie, vorher entsteht keine Rechnung. Schritt 2 sagt das in einem Satz.
5. Wählt der Anwender in diesem Fall bei einer Position die Kategorie, gilt sie auch für die übrigen
   noch offenen Positionen mit 0 %. Selbst gewählte Kategorien ändern sich dadurch nie.
6. Ein Satz, der den Grund ausschließt, zählt nicht, etwa „§ 13b UStG findet keine Anwendung“.
7. Nennt die Rechnung Umsatzsteuer über 0 und keine Position mit 7 % oder 19 %, wird die Tabelle
   verworfen. Positionen mit 0 % und 19 % nebeneinander sind erlaubt.
8. Zeilen- und Summenprüfung bleiben streng. Ohne Umsatzsteuer genügt wie bei § 19 UStG ein sicher
   erkannter Gesamt- oder Zahlbetrag, weil Netto und Brutto gleich sind.
9. Rechnungen, die heute gelesen werden, ergeben dasselbe wie bisher.

Regel 4 ersetzt Punkt 6 aus ER-033-DET-01, Regel 2 ersetzt Punkt 6 aus ER-070-TAX-01.

**Nicht Bestandteil:** Nullsatz (Z), nicht steuerbare Umsätze (O), andere Befreiungen nach § 4 UStG als
eigener Grund. Ob die Befreiung zutrifft, prüft die Anwendung nicht. Käufer und Lieferland werden wie
bisher ermittelt.

### Plan

1. `SmallBusinessNoteDetector` wird zu einem Finder für alle vier Gründe erweitert. Er liefert genau
   einen Grund oder nichts.
2. `PositionSource`, `PositionDetector` und `PositionTableBody` bekommen den Grund statt des
   Ja/Nein-Werts für § 19 UStG.
3. `PositionRowReader` nimmt eine ausdrückliche 0 an. Ohne Grund bleibt die Kategorie S; damit greift
   die vorhandene Meldung APP-VAT-003.
4. `DraftPrefiller` und `PrefillNotice` nennen Grund oder offene Kategorie.
5. Regel 5 kommt in `InvoiceDraft`, damit sie ohne Fenster testbar ist.

| Risiko | Umgang |
|---|---|
| „Reverse Charge“ steht nur in den Geschäftsbedingungen | zählt nur bei 0 % und ohne ausgewiesene Steuer; der Hinweis verlangt eine Prüfung |
| Regel 5 ändert unbemerkt andere Zeilen | gilt nur für offene Zeilen aus der Erkennung, nie für selbst angelegte oder schon geänderte |
| Eine unbekannte Spalte mit Nullen gilt als Steuerspalte | es zählt nur eine Spalte mit bekannter Überschrift |

**Nachweis:** Ein Test je Schreibweise, je Grund und je Ausschluss, zuerst rot. Je Kategorie eine
nachgebaute PDF bis zur fertigen Datei, geprüft mit Mustang und als XRechnung mit KoSIT. Vergleich alt
und neu mit den vorhandenen Testseiten. Brechproben: Grund raten, leere Zelle zulassen, Summenprüfung
weglassen. Am Windows-Rechner: die Probe-Rechnung nach Österreich und eine ohne genannten Grund.

**Stand 27.12.2026:**

- 63 neue Testfälle, 43 davon vor der Umsetzung rot. Die übrigen sind Gegenfälle und spätere
  Ergänzungen. Vier ältere Erwartungen sind bewusst geändert: 0 % ohne Grund und
  „§ 13b UStG“ neben „§ 19 BGB“ ließen die Tabelle bisher leer.
- Mustang und KoSIT nehmen K, AE und G an, dazu eine Rechnung ohne Grund nach der Auswahl von Hand.
- Vergleich mit 0.7.0 über 1.192 PDFs, die meisten aus unseren Tests: 1.129 Ergebnisse sind gleich,
  63 Rechnungen mit 0 % werden neu gelesen. Keine bisher gelesene Rechnung ändert sich.
- Neun Brechproben, darunter die drei geplanten, lassen je mindestens einen Test scheitern.
- Im Fenster am 27.12.2026 mit einem Testbau dieses Branches: K, AE und G mit genanntem Grund, dazu
  Rechnungen ohne Grund mit einer und mehreren Positionen und mit Rabatt. Eine Auswahl gilt für alle
  offenen Zeilen, eine selbst angelegte bleibt unverändert. Ohne Auswahl ist Schritt 3 gesperrt.
  Mustang nimmt alle sechs erzeugten ZUGFeRD-Dateien an, die Originale sind unverändert.
- Eine Auswahl wirkt wie bisher erst, wenn man die Zeile verlässt.
- Ergänzt gegenüber dem Plan: Ein erkannter Rabatt oder Zuschlag auf die ganze Rechnung folgt der
  Auswahl aus Regel 5 ebenfalls. Sonst bliebe er als einzige Zeile offen und sperrte die Ausgabe.
  § 19 UStG geht einem zweiten Grund vor, damit bisher gelesene Rechnungen gleich bleiben.
- Die README nennt die Neuerung erst mit der Veröffentlichung.

## ER-071-UI-01 – Mit Tab durch die Tabellen in Schritt 2

**Problem:** Tab aus der letzten Zelle der Positionen springt an den Anfang des Formulars. Von oben
kommend überspringt Tab die Tabelle sogar ganz.

**Ursache:** Die Felder haben eine feste Reihenfolge, die Zellen der Tabelle keine. WPF stellt sie
deshalb ans Ende des Formulars. Nachgestellt am 26.12.2026 in einem kleinen Testfenster: Mit
`KeyboardNavigation.TabNavigation="Local"` an der Tabelle geht Tab hinein, durch die Zellen und danach
zum nächsten Knopf. Umschalt+Tab geht denselben Weg zurück, auch aus einer Zelle in Bearbeitung.

1. Tab geht vom Feld davor in die erste Zelle, durch die Tabelle und danach zum nächsten Bedienelement.
   Umschalt+Tab geht umgekehrt.
2. Das gilt für alle drei Tabellen in Schritt 2: Positionen, Rabatt und Versand, Anzahlungen.
3. Strg+Tab verlässt eine Tabelle weiterhin sofort.
4. Eine leere Tabelle hält Tab nicht auf.

**Plan:** eine Einstellung je Tabelle in `InvoiceDataView.xaml`. Wegen Regel 3 und 4 wird auch die
Reihenfolge über Strg+Tab und bei leerer Tabelle geprüft.

**Nachweis:** Test, der die Einstellung an allen drei Tabellen verlangt. Dazu ein Durchlauf mit echten
Tasten im Fenster: der Test allein genügt nicht, siehe ER-070-FIX-03.

**Stand 27.12.2026:** Einstellung an allen drei Tabellen gesetzt, Test zuerst rot. Durchlauf mit echten
Tasten bestanden: hinein, hindurch, weiter zum nächsten Knopf und zurück, auch aus einer Zelle in
Bearbeitung, dazu Strg+Tab und die leere Tabelle.

## ER-071-REL-01 – Version 0.7.1 veröffentlichen

Wie ER-070-REL-01, nur mit ausdrücklicher Freigabe. Update von 0.7.0; alle Dateien des Anwenders
bleiben erhalten. Dabei auch Tastatur und Mausrad im Fenster „E-Rechnung ansehen“ prüfen: Am
endgültigen Paket von 0.7.0 lief dieser Test nicht. Mit dem Testbau vom 27.12.2026 ist er bestanden, am Paket
von 0.7.1 wird er wiederholt.

## Entscheidungen

Ohne andere Ansage gilt die Empfehlung.

| Frage | Empfehlung | Alternative |
|---|---|---|
| Rechnung nennt den Grund ausdrücklich | Kategorie übernehmen und um Prüfung bitten, wie bei § 19 UStG | immer den Anwender wählen lassen |
| Rechnung nennt keinen Grund | Positionen lesen, Kategorie offen lassen | wie heute nichts lesen |
| Kategorie bei mehreren Positionen | einmal wählen, gilt für alle offenen | jede einzeln wählen |
