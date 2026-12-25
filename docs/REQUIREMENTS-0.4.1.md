# BorstWerk E-Rechnung – Anforderungen Version 0.4.1

**Freigegeben am 25.12.2026.** DET-01 bis REP-01 sind umgesetzt und geprüft.
**Noch nicht veröffentlicht;** die Veröffentlichung ist beauftragt.

**Ziel:** Mehr Rechnungen vollständig aus der PDF übernehmen. Und wer eine
Rechnung hat, die nicht erkannt wird, soll das mit wenig Aufwand melden können.

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-041-DET-01 – Einzelpreise mit drei und vier Nachkommastellen | mittel | klein |
| ER-041-DET-02 – Tabellenköpfe über zwei Zeilen | hoch | mittel |
| ER-041-DET-03 – Zahlungsziel aus Tagen berechnen | hoch | mittel |
| ER-041-REP-01 – Problem mit wenigen Klicks melden | hoch | mittel |
| ER-041-REL-01 – Version 0.4.1 veröffentlichen | Abschluss | klein |

## ER-041-DET-01 – Einzelpreise mit drei und vier Nachkommastellen

**Problem:** Ein Preis wie 0,335 verwirft heute die ganze Tabelle. Eintragen,
berechnen und in die Datei schreiben lässt er sich seit 0.4.0.

1. In der Spalte Einzelpreis sind zwei bis vier Nachkommastellen erlaubt.
2. Alle anderen Beträge behalten genau zwei Nachkommastellen.
3. Die Rechenprobe bleibt: Menge mal Preis muss den gedruckten Zeilenbetrag auf
   den Cent treffen. Fehlt der Zeilenbetrag, muss die Summe der Rechnung passen.
4. Der Preis kommt ungerundet ins Formular und in die Datei.

**Negativfälle:** fünf Nachkommastellen, Punkt statt Komma, Preis je 100 Stück
ohne passende Rechenprobe.

## ER-041-DET-02 – Tabellenköpfe über zwei Zeilen

**Problem:** Steht im Kopf „Einzel-“ und darunter „preis“, oder „Einzelpreis“ und
darunter „netto“, wird die Tabelle verworfen. Erlaubt ist bisher nur eine zweite
Zeile mit „EUR“ oder „€“.

1. Zwei direkt untereinander stehende Kopfzeilen werden je Spalte
   zusammengelesen, auch über einen Trennstrich.
2. Das zusammengesetzte Wort muss eine bekannte Beschriftung ergeben. Ein
   unbekanntes Wort in einer der beiden Zeilen verwirft die Tabelle wie bisher.
3. Einzeilige Köpfe werden unverändert gelesen. Die Zeile darunter kommt nur
   dazu, wenn das Zusammengesetzte bekannt ist. Eine Zeile nur mit „EUR“ darf wie
   bisher noch folgen.
4. Eine Rechnungsposition oder Gruppe wird nie als zweite Kopfzeile gelesen.
5. Tabellen über mehrere Seiten müssen denselben zweizeiligen Kopf wiederholen.

**Negativfälle:** Wort zwischen zwei Spalten, zwei mögliche Deutungen, „brutto“
unter dem Einzelpreis, fremde Währung, Kopf über drei Zeilen.

## ER-041-DET-03 – Zahlungsziel aus Tagen berechnen

**Problem:** Ein Fälligkeitsdatum wird nur gelesen, wenn es als Datum dasteht.
„Zahlbar innerhalb von 14 Tagen“ und „14Tg/3%/30“ bleiben ohne Wirkung. Dann gilt
sogar die Tageszahl aus der Firmenvorlage, auch wenn die Rechnung etwas anderes
nennt.

1. Gelesen werden eindeutige Angaben wie „Zahlbar innerhalb von 14 Tagen“,
   „Zahlungsziel: 30 Tage“, „30 Tage netto“ und „14 Tage 3 % Skonto, 30 Tage
   netto“.
2. Dazu kommt die Kurzform mit drei Werten: „14Tg/3%/30“ heißt 14 Tage mit 3 %
   Skonto, 30 Tage ohne Abzug.
3. Das Fälligkeitsdatum ist das Rechnungsdatum plus die Tage **ohne Abzug**. Die
   Skontofrist wird nie zum Fälligkeitsdatum.
4. Der Wert wird als „bitte prüfen“ gekennzeichnet. Der Hinweis nennt die
   Textstelle.
5. Ein gedrucktes Fälligkeitsdatum hat Vorrang. Widerspricht es der Tageszahl,
   bleibt das gedruckte Datum stehen, und die Anwendung weist darauf hin.
6. Der Originaltext kommt in das Feld Zahlungsbedingungen, damit das Skonto in
   der E-Rechnung steht. Eigene Eingaben werden nie überschrieben.

**Negativfälle:** „nach Erhalt der Ware“, „14 Tage nach Erhalt“, „sofort“, zwei
verschiedene Zahlungsziele, Lieferzeiten, Widerrufs- und Gewährleistungsfristen,
fehlendes Rechnungsdatum.

## ER-041-REP-01 – Problem mit wenigen Klicks melden

**Problem:** Wer einen Fehler melden will, muss die Projektseite selbst finden und
Version, Windows und Art der PDF von Hand eintragen. Für uns fehlt oft gerade die
Angabe, woran die Erkennung gescheitert ist. Eine echte Rechnung sollen Anwender
nicht hochladen.

1. Ein Fenster „Problem melden“ ist über „Über …“ und in Schritt 2 erreichbar.
   Nach einer unerwarteten Störung wird es angeboten.
2. Es zeigt einen fertigen Text mit Programmversion, Windows-Version, Schritt,
   Ausgabeformat, Art der PDF, **Namen** der erkannten und fehlenden Felder,
   Grund für eine verworfene Tabelle und Kennungen der Meldungen.
3. Der Text enthält **keine** Werte aus der Rechnung, keine Namen, Beträge,
   Dateinamen oder Pfade. Tests sichern das mit gefüllten Beispielrechnungen.
4. Der Anwender liest den Text vor dem Absenden und kann ihn ändern. „Text
   kopieren“ legt ihn in die Zwischenablage.
5. „Meldung auf GitHub öffnen“ öffnet das vorhandene Formular im Browser. In der
   Adresse stehen nur Programm- und Windows-Version. Den übrigen Text fügt der
   Anwender selbst ein, und er schickt das Formular selbst ab.
6. Die Anwendung sendet nichts und baut keine Verbindung auf. Eine Datei wird
   nicht angehängt.
7. Das Fenster sagt vorher, dass Meldungen öffentlich sind, ein GitHub-Konto nötig
   ist und keine echte Rechnung hochgeladen werden soll.
8. Das Formular auf GitHub bekommt ein Feld für diesen Text und eine eigene
   Vorlage „XRechnung bei einer Behörde eingereicht“. Sie fragt nur, ob die Datei
   angenommen wurde und wie die Ablehnung lautete.

Punkt 8 ist der Weg zu Rückmeldungen aus der Praxis: Ob eine echte Behörde die
Dateien annimmt, können nur Anwender herausfinden.

## ER-041-REL-01 – Version 0.4.1 veröffentlichen

Veröffentlichung am 25.12.2026 vom Auftraggeber beauftragt. Es gelten die Regeln
von ER-040-REL-01.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.4.1-WINDOWS.md`](ACCEPTANCE-0.4.1-WINDOWS.md) und
[`RELEASE-NOTES-0.4.1.md`](RELEASE-NOTES-0.4.1.md).

## Plan (Gate 2)

Jeder Punkt wird ein eigener Commit, rote Tests und Negativfälle zuerst.

1. **DET-01:** `PositionDetector` bekommt für den Einzelpreis ein eigenes Muster.
   `MoneyCell` bleibt für alle anderen Beträge unverändert.
2. **DET-02:** Vor `TryBuildHeader` werden zwei benachbarte Zeilen nach ihrer
   Lage auf der Seite zusammengefügt. Danach gelten dieselben Regeln wie heute.
3. **DET-03:** Ein eigener Detektor liest die Tage. `DraftPrefiller` berechnet das
   Datum, die Vorgabe aus der Firmenvorlage tritt dahinter zurück.
4. **REP-01:** Der Text entsteht in `EInvoiceSender.Core` aus einer festen Liste
   erlaubter Angaben, nicht durch Entfernen aus einem vollen Text. Der
   `PositionDetector` nennt dafür eine Kennung, warum er eine Tabelle verwirft;
   bisher meldet er nur, dass es keine gibt. `ProjectLinks`
   liefert die Adresse. `WindowsShellService` muss Adressen kodiert übergeben.

**Nachweis:** Durchstiche von der PDF zur gültigen Datei, Messung aller
bisherigen Beispielrechnungen, Brechproben, Prüfung in der laufenden Anwendung.
Das Formular wird im Browser nur geöffnet, nicht abgeschickt.

## Nachweis

| Anforderung | Belegt durch |
|---|---|
| DET-01 | `PrecisePriceDetectionTests`, `MultiPagePositionTests` |
| DET-02 | `TwoLineHeaderTests` |
| DET-03 | `PaymentTermDetectionTests` |
| REP-01 | `ProblemReportTests`, `ProblemReportWindowTests` |
| alle drei Erkennungspunkte bis zur Datei | `DetectedInvoiceConformanceTests` |

- 1949 Kerntests und 143 Integrationstests bestanden, dabei kein externer
  Validator übersprungen. Mustang nimmt die ZUGFeRD-Datei aus dem Durchstich an,
  der KoSIT-Validator die XRechnung.
- 33 Brechproben. Vier blieben zuerst unbemerkt; für drei davon gibt es jetzt
  eigene Tests. Die vierte entfernt eine zusätzliche Absicherung bei einzeiligen
  Köpfen und ändert kein Ergebnis.
- Die letzte Durchsicht vor der Freigabe fand einen Fehler: Brach ein Skontosatz
  hinter der Frist um, wurde die Skontofrist zur Fälligkeit. Behoben, mit eigenen
  Tests für Umbrüche vor und hinter der Frist.
- Alle bisherigen Beispielrechnungen neu gemessen: Bei sieben kommt ein
  Zahlungsziel dazu, sonst ist nichts anders.
- Vier neue PDFs aus Word: Umbruch mit und ohne Trennstrich und zwei Seiten werden
  gelesen, die mit falscher Summe wird verworfen.
- In der laufenden Anwendung geprüft: berechnetes Fälligkeitsdatum mit Hinweis,
  Meldetext aus Schritt 2 und „Über …“, Grund einer verworfenen Tabelle, Kopieren
  und das Angebot nach einer absichtlich ausgelösten Störung. Dabei fiel auf, dass
  Kopieren bei kurz gesperrter Zwischenablage scheiterte; es wird jetzt wiederholt.
- **Nicht geprüft:** das ausgefüllte Formular auf GitHub. Das neue Feld und die
  neue Vorlage gibt es dort erst, wenn dieser Stand auf `main` ist.

## Risiken

- **Falsches Fälligkeitsdatum:** Es fällt weniger auf als ein leeres Feld. Darum
  zählen nur eindeutige Formulierungen, und der Wert ist gekennzeichnet.
- **Falsch gelesener Kopf:** Spalten könnten vertauscht werden. Dagegen stehen die
  bekannte Wortliste und die Rechenprobe.
- **Vertrauliche Angaben in einer Meldung:** Dagegen stehen die feste Liste, die
  Vorschau und der Hinweis. Was der Anwender selbst dazuschreibt, kann die
  Anwendung nicht prüfen.
- Echte Rechnungen aus anderen Programmen liegen nicht vor. Geprüft wird mit
  selbst erstellten PDFs.

## Nicht in 0.4.1

- **XRechnung 4.0.** Die endgültige Fassung wird im Frühjahr 2027 erwartet. Sie
  bekommt danach eine eigene Version. Vorher wäre die Arbeit doppelt.
- Köpfe über drei Zeilen oder mit senkrecht zentrierten Beschriftungen
- Skonto in der maschinenlesbaren Form der XRechnung
- automatisches Senden von Meldungen, Anhängen der PDF oder des Diagnoseprotokolls

## Entschieden am 25.12.2026

1. **Gibt es einen Meldeweg ohne GitHub-Konto?** Nein, gemeldet wird nur über
   GitHub. Eine E-Mail-Adresse würde öffentlich im Programm stehen und Rechnungen
   mit echten Kundendaten anziehen. Der kopierte Text lässt sich trotzdem frei
   verwenden.
