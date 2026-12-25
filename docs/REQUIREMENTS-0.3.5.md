# BorstWerk E-Rechnung – Anforderungen Version 0.3.5

Anforderungen, Plan und beide Entscheidungen am 25.12.2026 vom Auftraggeber
freigegeben. UPD-01, TOT-01 und DET-01 sind umgesetzt und geprüft. **Noch nicht
veröffentlicht;** REL-01 ist offen.

**Ziel:** Rabatt und Versandkosten auf die ganze Rechnung übernehmen und neue
Versionen leichter finden. Weiter gilt: lieber nichts übernehmen als raten
(DEC-009).

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-035-UPD-01 – Nach neuer Version sehen | mittel | klein |
| ER-035-TOT-01 – Rabatt und Versandkosten eintragen | hoch | mittel |
| ER-035-DET-01 – Rabatt und Versandkosten erkennen | hoch | mittel |
| ER-035-REL-01 – Version 0.3.5 veröffentlichen | Abschluss | klein |

## ER-035-UPD-01 – Nach neuer Version sehen

**Problem:** In der Anwendung erfährt niemand, dass es neuere Versionen gibt.

1. „Über BorstWerk E-Rechnung“ bekommt neben der eigenen Version den Knopf „Nach
   neuer Version sehen“. Er öffnet die Seite der neuesten Version auf GitHub im
   Browser.
2. Die Anwendung selbst baut keine Verbindung auf. Sie fragt nichts ab, lädt
   nichts herunter, installiert nichts und erinnert nicht von selbst.
3. Die Adresse steht fest im Programm und enthält keine Angaben zu Version,
   Rechner oder Nutzer.
4. Die Adresse steht auch lesbar und kopierbar im Fenster, falls sich kein
   Browser öffnet.

## ER-035-TOT-01 – Rabatt und Versandkosten eintragen

**Problem:** Berechnung und XML kennen Rabatte und Zuschläge auf die ganze
Rechnung schon (BG-20, BG-21). In Schritt 2 fehlt die Eingabe. Außerdem würde
ein unlesbarer Betrag heute ohne Meldung als 0 gerechnet, und eine Prüfung
dieser Angaben fehlt.

1. Unter den Positionen gibt es eine kleine Tabelle „Rabatt und Zuschläge auf
   die ganze Rechnung“, die mit der ersten Zeile erscheint: Art (Rabatt oder Zuschlag), Grund,
   Nettobetrag in Euro, Steuerkategorie und Steuersatz.
2. Haben alle Positionen dieselbe Steuer, wird sie für eine neue Zeile
   vorgeschlagen. Sonst wählt der Nutzer sie selbst; bei mehreren Steuersätzen
   trägt er je Satz eine eigene Zeile ein.
3. Die Summen zeigen zusätzlich Positionssumme, Rabatt und Zuschläge, sobald es
   eine solche Zeile gibt.
4. Ein fehlender, unlesbarer, negativer oder auf 0 stehender Betrag und ein
   fehlender Grund werden beanstandet. Für Kategorie und Satz gelten dieselben
   Regeln wie bei Positionen, auch die Begründung einer Steuerbefreiung.
5. Rabatte dürfen die Bemessungsgrundlage eines Steuersatzes nicht unter 0
   drücken.
6. „Neue Rechnung“ und eine andere PDF entfernen die Zeilen.
7. Mitkorrigiert: Die Regel für negative Rabatte je Position nennt mit BR-31 die
   Normregel für den Rabatt auf die ganze Rechnung.

## ER-035-DET-01 – Rabatt und Versandkosten erkennen

**Problem:** Steht zwischen Positionen und Nettosumme ein Rabatt oder Versand,
geht die Rechenprobe nicht auf, und auch die Positionen werden verworfen.

1. Gelesen werden Zeilen zwischen der letzten Position und der Nettosumme, die
   eindeutig benannt sind: Rabatt oder Nachlass, auch in Prozent, sowie Versand,
   Porto, Fracht und Verpackung. Der Text der PDF wird zum Grund.
2. Es muss auf den Cent aufgehen: Positionen − Rabatt + Zuschläge = Nettosumme.
   Steuer und Gesamtbetrag müssen ebenfalls passen. Steht ein Prozentsatz da,
   muss er den genannten Betrag ergeben.
3. Eine Zwischensumme vor dem Rabatt ist nicht die Nettosumme.
4. Übernommen wird nur, wenn alle Positionen dieselbe Steuer haben. Sonst lässt
   sich der Betrag nicht sicher auf die Steuersätze verteilen.
5. Geht etwas nicht auf, bleiben Positionen, Rabatt und Zuschläge gemeinsam leer.
6. Nie als Rabatt oder Zuschlag gelten:
   - Skonto und andere Bedingungen für schnelle Zahlung
   - Anzahlungen und bereits gezahlte Beträge
   - Abzüge nach der Steuer
   - bloße Hinweise wie „versandkostenfrei“, „inkl. Versand“ oder „Sie sparen“
7. Von Hand eingetragene Zeilen werden nicht überschrieben. Übernommene Werte
   sind wie andere gelesene Werte erkennbar und änderbar.

## ER-035-REL-01 – Version 0.3.5 veröffentlichen

Veröffentlichung am 25.12.2026 vom Auftraggeber beauftragt. Es gelten die Regeln
von ER-034-REL-01: eine Versionsquelle, ein neuer fester ProductCode, Paket aus
dem gemergten Stand von `main`, Abnahme und Veröffentlichung mit demselben
Dateisatz.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.3.5-WINDOWS.md`](ACCEPTANCE-0.3.5-WINDOWS.md) und
[`RELEASE-NOTES-0.3.5.md`](RELEASE-NOTES-0.3.5.md).

## Plan (Gate 2)

Reihenfolge wie in der Tabelle, jeder Punkt als eigener Commit mit roten Tests
und Negativfällen zuerst.

1. **UPD-01:** Der Knopf nutzt den vorhandenen `IShellService.OpenUriAsync`.
   Tests sichern feste Adresse und das Fehlen jeder Netzwerkfunktion.
2. **TOT-01:** `InvoiceDraft` meldet Eingabefehler, eine neue Regelklasse prüft
   die Angaben, Schritt 2 bekommt die Tabelle. Berechnung und XML bleiben
   voraussichtlich unverändert.
3. **DET-01:** Ein eigener Detektor liest die Zeilen, `PositionDetector` bezieht
   sie in die Rechenprobe ein, `TotalsDetector` trennt Zwischen- und Nettosumme.

**Nachweis:** Durchstiche von der PDF zur fertigen Datei mit Rabatt, mit Versand,
mit beidem und für Kleinunternehmer, jeweils laut Mustang gültig. Dazu alle
vorhandenen und neue Word-Rechnungen, Brechproben für die strengen Regeln und die
Windows-Abnahme. Keine bisher erkannte Rechnung darf schlechter werden.

**Diff-Grenze:** Über-Fenster, Schritt 2, Entwurf und Vorbefüllung, Prüfregeln,
Positions- und Summenerkennung, Tests, Dokumente. Keine neue Abhängigkeit.

**Risiko:** DET-01 greift in die Rechenprobe ein, die falsche Positionen abhält.
Sie wird nur um eindeutig gelesene Beträge ergänzt und nicht gelockert.

## Nachweis

- Rote Tests vor jeder Umsetzung, Negativfälle für jeden Punkt und 15
  Brechproben: Jede absichtlich gelockerte Regel fällt in den Tests auf. Zwei
  blieben zuerst unbemerkt; die Tests dazu wurden geschärft.
- 46 vorhandene Rechnungen neu gemessen, das Ergebnis ist Zeile für Zeile gleich.
- 13 neue Word-Rechnungen: Zehn liefern Positionen samt Rabatt oder Versand, eine
  mit kostenlosem Versand nur die Positionen. Zwei absichtlich unpassende
  (falscher Rabatt, Anzahlung) bleiben leer.
- Fünf Durchstiche bis zur fertigen Datei sind laut Mustang gültig: Rabatt,
  Versand, beides, Kleinunternehmer und ein von Hand auf 7 und 19 Prozent
  verteilter Rabatt.
- In der laufenden Anwendung geprüft: Rabatt und Versand aus einer Word-Rechnung,
  Zeile hinzufügen und entfernen, kleinste Fensterbreite, fertige Datei und die
  Adresse im Über-Fenster.
- **Nicht geprüft:** Rechnungen aus echten Programmen mit Rabatt oder Versand;
  solche Dateien liegen nicht vor. Der Knopf „Nach neuer Version sehen“ wurde in
  der laufenden Anwendung nicht gedrückt.

## Nicht in 0.3.5

- automatische Suche nach Updates, Download oder Installation aus der Anwendung
- Verteilen eines erkannten Rabatts auf mehrere Steuersätze
- Zuschläge je Position, Anzahlungen und Skonto
- zweizeilige Tabellenköpfe und Kurzformen von Zahlungsbedingungen
- XRechnung; der Umfang von 0.4.0 wird nach 0.3.5 geplant

## Entschieden

1. **Update-Hinweis:** nur ein Knopf, der den Browser öffnet. Eine automatische
   Suche würde bei jedem Start eine Verbindung aufbauen und der Zusage
   widersprechen, dass die Anwendung vollständig auf dem Rechner arbeitet.
2. **Mehrere Steuersätze:** Rabatt und Versand werden dann nicht automatisch
   übernommen, sondern je Satz von Hand eingetragen.
