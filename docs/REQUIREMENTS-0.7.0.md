# BorstWerk E-Rechnung – Anforderungen Version 0.7.0

**Vom 26.12.2026. Der Umfang ist mit dem Auftraggeber abgestimmt. Die Einzelheiten je Punkt sind ein
Vorschlag und gelten mit dem Auftrag, ihn umzusetzen. Den Auftrag gab es am selben Tag.**

**Ziel:** Weniger tippen beim Ausstellen, und empfangene E-Rechnungen lesen können.

| Reihenfolge | Anforderung | Nutzen | Aufwand | Stand |
|---|---|---|---|---|
| 1 | ER-070-DET-01 – Kontaktspalte neben der Tabelle, echte Rechnungen | hoch | mittel | umgesetzt, echte Rechnung offen |
| 2 | ER-070-KAE-01 – Angaben zum Käufer merken | hoch | mittel | umgesetzt |
| 3 | ER-070-TAX-01 – Innergemeinschaftliche Lieferung | mittel | mittel | umgesetzt |
| 4 | ER-070-LES-01 – E-Rechnungen lesbar anzeigen | hoch | groß | umgesetzt |
| 5 | ER-070-LES-02 – Auch UBL lesen | hoch | mittel | umgesetzt |
| 6 | ER-070-FIX-01 – Warnungen vor dem Erzeugen zeigen | hoch | klein | umgesetzt |
| 7 | ER-070-FIX-02 – Neue Listen für Vorleseprogramme | mittel | klein | umgesetzt |
| 8 | ER-070-FIX-03 – „E-Rechnung ansehen“ ohne Maus und mit Mausrad | hoch | klein | umgesetzt |
| 9 | ER-070-FIX-04 – Grund sofort nennen, Angaben ausrichten | niedrig | klein | umgesetzt |
| 10 | ER-070-REL-01 – Version 0.7.0 veröffentlichen | Abschluss | klein | veröffentlicht am 26.12.2026 |

Gearbeitet wird schon vorher, nach `main` kommt Code aber erst, wenn 0.6.0 veröffentlicht ist.
KAE-01 und TAX-01 ändern beide das Formular in Schritt 2 und laufen deshalb nacheinander. LES-02
braucht LES-01. DET-01 und LES-01 sind unabhängig.

Für Freigabe, Branches, Pull Requests und Nachweise gelten die Regeln aus
[`REQUIREMENTS-0.6.0.md`](REQUIREMENTS-0.6.0.md#so-wird-damit-gearbeitet), mit `er-070` im
Branchnamen.

## Warum gerade das

- **Erkennung:** Die bisher einzige Rückmeldung aus der Praxis
  ([Issue 21](https://github.com/Borstwerk/E-Rechnung/issues/21)) betrifft eine Rechnung auf
  Briefpapier. ER-060-DET-02 behebt vier Ursachen, eine fünfte ist bekannt und offen.
- **Tippen:** Das Land des Käufers steht oft nicht in der PDF. Die Lieferantennummer liest die
  Anwendung nie, für XRechnungen fehlen manchmal E-Mail-Adresse oder Leitweg-ID. Beim nächsten
  Mal beginnt das von vorn.
- **Empfangen** müssen E-Rechnungen seit 2025 alle Unternehmen im Inland, auch Kleinunternehmer.
  „E-Rechnung prüfen“ zeigt Nummer, Datum und Summen, aber weder Firmennamen noch Positionen.
  Eine XRechnung in UBL wird erkannt, aber nicht gelesen.
- **Lieferungen ins EU-Ausland** kann die Anwendung nicht ausgeben, siehe ER-032-TAX-01.

## ER-070-DET-01 – Kontaktspalte neben der Tabelle, echte Rechnungen

**Problem:** Manches Briefpapier hat am Rand eine Spalte mit Anschrift, Telefon und Bank. Läuft
sie neben der Tabelle her, verwirft die Anwendung alle Positionen.

1. Die Spalte wird nur weggelassen, wenn alles zutrifft:
   - Sie steht ganz rechts oder ganz links, und auf der Höhe der Tabelle ragt kein Text hinein.
   - Sie reicht über die Tabelle hinaus, nach oben oder nach unten.
   - Auf der Höhe der Tabelle enthält sie keinen Betrag, kein „%“, keine Währung und keine
     bekannte Überschrift.
   - Mindestens eine Position hat keinen Text in dieser Spalte.
2. Zuerst wird wie bisher gelesen. Weggelassen wird nur, wenn das ohne Positionen endet. Was heute
   erkannt wird, ändert sich nicht.
3. Zeilen- und Summenprüfung bleiben unverändert.
4. Kommt eine anonymisierte echte Rechnung, wird sie zuerst untersucht. Was daran scheitert,
   bekommt hier einen eigenen Punkt mit nachgebauter Testseite. Die Datei selbst kommt nicht ins
   Repository.

**Negativfälle:** unbekannte Tabellenspalte mit Werten in jeder Zeile, Spalte mit Betrag oder
Prozent, Spalte nur auf der Höhe der Tabelle, Text zwischen zwei Tabellenspalten.

**Nachweis:** Tests für beide Seiten und jeden Negativfall, Vergleich alt und neu mit künstlichen
Tabellen, Brechproben.

## ER-070-KAE-01 – Angaben zum Käufer merken

Die Regel „verwaltet keine Kunden“ ist dafür auf Wunsch des Auftraggebers gelockert, siehe
[DEC-011](DECISIONS.md). Eine Kundenverwaltung entsteht nicht: Es gibt keine Kundennummern, keine
Suche, keine Umsätze und keine Seite zum Anlegen.

### Ablauf für den Anwender

1. In Schritt 2 steht beim Käufer „Angaben zu diesem Käufer merken“, zunächst nicht angekreuzt.
2. Gespeichert wird erst, wenn die E-Rechnung erfolgreich erzeugt ist.
3. Kommt derselbe Käufer wieder, füllt die Anwendung leere Felder mit den gemerkten Angaben. Neben
   jedem steht „gemerkt“, und das Kästchen ist angekreuzt.
4. Ändert der Anwender eine Angabe und lässt das Kästchen an, gilt beim nächsten Mal die neue.
   Nimmt er es weg, bleibt der gemerkte Stand, wie er ist.
5. In den Einstellungen stehen die gemerkten Käufer mit Name und Ort. Sie lassen sich einzeln oder
   alle löschen, aber dort nicht anlegen oder ändern.

### Regeln

1. **Gemerkt werden nur** Land, USt-IdNr., E-Mail, Lieferantennummer und eine gültige Leitweg-ID,
   dazu Name und Postleitzahl zum Wiedererkennen und der Ort für die Liste. Eine andere
   Käuferreferenz gehört zur einzelnen Bestellung und wird nicht gemerkt. Keine Beträge,
   Rechnungsnummern, Positionen oder Dateinamen.
2. Wiedererkannt wird ein Käufer nur, wenn Name und Postleitzahl genau übereinstimmen. Nur Groß-
   und Kleinschreibung und mehrfache Leerzeichen zählen nicht. Ähnlich genügt nicht.
3. **Die PDF hat Vorrang.** Gemerkte Angaben füllen nur leere Felder. Weicht eine gelesene Angabe
   von der gemerkten ab, bleibt die gelesene, und ein Hinweis nennt den Unterschied.
4. **Ändert der Anwender danach Name oder Postleitzahl des Käufers, verschwinden alle gemerkten
   Angaben wieder**, die er nicht selbst geändert hat. Eine Lieferantennummer darf nie auf der
   Rechnung an jemand anderen landen.
5. Gespeichert wird in `%LOCALAPPDATA%\EInvoiceSender\kaeufer.json`. Name und Angaben sind wie die
   IBAN mit dem Windows-Konto geschützt. Ist der Schutz nicht verfügbar, wird nichts gespeichert,
   und das Kästchen sagt warum.
6. Höchstens 200 Käufer. Danach entscheidet der Anwender, was er löscht.
7. Eine fehlende oder beschädigte Datei verhindert nichts. `firmenvorlage.json` und
   `tabellenaufbau.json` bleiben unberührt.
8. Fehlermeldung für GitHub und Diagnoselog nennen weder Namen noch Anzahl der Käufer.
9. Bei mehreren PDFs nacheinander gilt das für jede einzeln.
10. Alles ist mit der Tastatur und mit einem Vorleseprogramm bedienbar.

### Hinweise zur Umsetzung

- Ansatzpunkte: `ISettingsStore`, `JsonSettingsStore`, `FieldOrigin` mit einem eigenen Wert für
  „gemerkt“, `DraftPrefiller`, `InvoiceDataViewModel`, `SettingsViewModel`.
- Vergleich, Füllen und Zurücknehmen gehören in den Kern und sind dort testbar.
- `README.md` und `KNOWN-LIMITATIONS.md` sagen heute, dass die Lieferantennummer nie gespeichert
  wird. Das ist mit der Umsetzung anzupassen, nicht vorher.

**Nachweis:** Tests zu jeder Regel, vor allem 3 und 4. Vollständiger Vergleich der gespeicherten
Datei, Durchlauf mit mehreren PDFs an verschiedene Käufer. Am Windows-Rechner: Formular,
Einstellungen, Schutz der Datei.

## ER-070-TAX-01 – Innergemeinschaftliche Lieferung

**Problem:** Für die Steuerkategorie K fehlt das Lieferland (BR-IC-12). Seit ER-032-TAX-01 steht
sie deshalb nicht zur Auswahl.

1. „K – innergemeinschaftliche Lieferung“ ist wieder wählbar, mit Steuersatz 0.
2. Nur dann erscheint „Lieferung nach“ mit dem Lieferland (BT-80), vorbelegt mit dem Land des
   Käufers. Für eine XRechnung kommen Postleitzahl (BT-78) und Ort (BT-77) dazu, dort sind sie
   Pflicht (BR-DE-10, BR-DE-11).
3. Vor der Ausgabe werden verlangt: USt-IdNr. von Verkäufer und Käufer (BR-IC-02), Lieferdatum
   oder Leistungszeitraum (BR-IC-11), Lieferland (BR-IC-12) und Begründung (BR-IC-10). Jede
   Meldung führt zum Feld.
4. Die Begründung ist mit „Steuerfreie innergemeinschaftliche Lieferung“ vorbelegt und änderbar.
5. Ein Hinweis erscheint, wenn Lieferland oder USt-IdNr. des Käufers zu Deutschland oder nicht zur
   EU gehören. Sitzt der Rechnungssteller in einem anderen Land, zählt dieses statt Deutschland.
   Nordirland (USt-IdNr. mit XI) zählt beim Warenverkehr zur EU. Er sperrt nichts: Ob die Lieferung steuerfrei ist, beurteilt die Anwendung nicht.
6. Aus der PDF wird K nicht erkannt.
7. Rechnungen ohne K bleiben Byte für Byte gleich.

**Nachweis:** `EndToEndConformanceTests` für ZUGFeRD und XRechnung mit K, auch bei Gutschrift und
mit zweiter Steuerkategorie, jeweils mit Mustang und KoSIT. Ein Test je Pflichtangabe, bisherige
Golden Master unverändert, eine neue Datei mit K.

**Grenze:** Kategorie O (nicht steuerbar), Dreiecksgeschäfte und Fahrzeuglieferungen an
Privatpersonen bleiben außen vor.

## ER-070-LES-01 – E-Rechnungen lesbar anzeigen

### Ablauf für den Anwender

1. „E-Rechnung prüfen“ heißt „E-Rechnung ansehen“ und öffnet wie bisher eine ZUGFeRD-PDF oder XML.
   Die Datei lässt sich auch in das Fenster ziehen.
2. Zuerst steht die Rechnung da, wie man sie kennt: Rechnungssteller, Empfänger, Nummer, Datum,
   Lieferdatum, Positionen, Rabatte und Zuschläge, Steuer je Satz, Summen, Zahlungsziel,
   Bankverbindung und Bemerkungen.
3. Dahinter, auf einer zweiten Seite, stehen die technischen Angaben und Befunde von heute.

### Regeln

1. **Gezeigt wird, was in der Datei steht.** Nichts wird berechnet, ergänzt oder korrigiert. Fehlt
   etwas, steht dort ein Strich.
2. Codes bekommen einen Klartext, etwa „H87 – Stück“. Unbekannte Codes erscheinen unverändert.
3. Steht in der Datei eine Angabe, die das Fenster nicht zeigt, sagt es das und nennt die Stelle.
   Niemand soll glauben, alles gesehen zu haben, wenn etwas fehlt.
4. Der Hinweis bleibt: Das ist keine Prüfung, ob die Rechnung gültig oder richtig ist.
5. Bei einer ZUGFeRD-PDF steht dabei, dass die sichtbare Seite abweichen kann. Profile ohne
   Positionen (MINIMUM, BASIC WL) werden als solche benannt.
6. Name und Größe eingebetteter Anlagen werden angezeigt, die Anlagen aber nicht geöffnet.
7. Die Datei wird nur gelesen. Es gelten die vorhandenen Grenzen für Größe und Tiefe
   (`SecureXml`). Rechnungen mit 1.000 Positionen bleiben bedienbar.
8. Inhalte stehen weder im Diagnoselog noch in der Fehlermeldung für GitHub.
9. Tastatur, Vorleseprogramm und 150 % Skalierung funktionieren.

### Hinweise zur Umsetzung

- Ein eigenes Lesemodell mit rohen Werten, wie `CiiInvoiceSummary`. Nicht `Invoice`: Eine fremde
  Rechnung darf Pflichtangaben verletzen.
- Das Modell kennt die XML-Sprache nicht, damit LES-02 nur einen zweiten Leser ergänzt.
- `CiiInvoiceReader.ReadCore` bleibt für die Gegenprüfung der Erzeugung die gemeinsame Stelle.

**Nachweis:** Eigene Golden Master gelesen und mit den Ausgangsdaten verglichen, dazu fremde
Beispiele aller Profile. Fehlende, doppelte und unbekannte Angaben. Am Windows-Rechner das Fenster.

**Nicht enthalten:** Drucken, Speichern als PDF, Übergabe an Buchhaltung, Archiv, Ordner
überwachen, E-Mail abrufen.

## ER-070-LES-02 – Auch UBL lesen

1. Rechnungen und Gutschriften in UBL erscheinen im selben Fenster mit denselben Angaben.
2. Dieselbe Rechnung in CII und in UBL ergibt dieselbe Anzeige.
3. Die Meldung „UBL wird hier nicht ausgewertet“ entfällt. Andere XML-Dateien werden weiter mit
   Begründung abgelehnt.
4. Die Anwendung **erzeugt** weiterhin nur CII.

**Nachweis:** Vergleich über Paare derselben Rechnung in beiden Sprachen. Geeignet wäre die
[Testsammlung der KoSIT](https://github.com/itplr-kosit/xrechnung-testsuite). Vor der Nutzung sind
Lizenz und Inhalt zu prüfen; sonst werden die Paare selbst gebaut und mit dem KoSIT-Prüfwerkzeug
bestätigt.

## ER-070-FIX-01 – Warnungen vor dem Erzeugen zeigen

Die Punkte FIX-01 bis FIX-04 wurden am 26.12.2026 am Windows-Rechner gefunden, als alle fünf
Entwürfe zusammen getestet wurden.

**Befund:** Bei einer innergemeinschaftlichen Lieferung mit Lieferland Deutschland meldete Schritt 3
„vollständig und in sich stimmig“. Die Warnung stand erst in Schritt 5 neben der fertigen Datei.
Das galt für jede Warnung, auch schon in 0.6.0.

1. Schritt 3 zeigt alle Warnungen aus Schritt 2, ohne zu rollen. Sie halten nichts auf.
2. Mit Warnung sagt die Statuszeile nicht mehr, alles sei stimmig, sondern nennt ihre Zahl.
3. Nach einer Korrektur verschwinden sie.

## ER-070-FIX-02 – Neue Listen für Vorleseprogramme

**Befund:** wie ER-060-FIX-02, jetzt bei den gemerkten Käufern, in „E-Rechnung ansehen“ und bei den
Befunden. Nach dem Löschen eines Käufers war der Knopf des nächsten für Vorleseprogramme weg.

1. Jede Zeile nennt den Text, der zu sehen ist.
2. Jeder sichtbare Knopf bleibt nach jeder Änderung der Liste erreichbar.

## ER-070-FIX-03 – „E-Rechnung ansehen“ ohne Maus und mit Mausrad

**Befund:** Mit der Tastatur kam man nicht bis zu Steuer und Summen. Am Ende von 1.000 Positionen
blieb das Mausrad stehen.

1. Tab geht vom Reiter auf die ganze Seite, dann in die Tabelle. Bild auf und ab, Strg+Pos1 und
   Strg+Ende rollen die Seite. Beides gilt auch für die technischen Angaben.
2. Strg+Tab verlässt die Tabelle.
3. Am Anfang und am Ende der Tabelle bewegt das Mausrad die ganze Seite.

## ER-070-FIX-04 – Grund sofort nennen, Angaben ausrichten

1. Lässt sich eine Datei nicht als E-Rechnung lesen, steht der Grund direkt unter dem Dateinamen.
2. Beschriftung und Wert beginnen auf derselben Höhe, kein Wort bricht mittendrin um.

## ER-070-REL-01 – Version 0.7.0 veröffentlichen

Wie ER-060-REL-01, nur am Windows-Rechner und nur mit ausdrücklicher Freigabe. Update von 0.6.0;
`firmenvorlage.json`, `tabellenaufbau.json` und `kaeufer.json` bleiben erhalten.

## Entscheidungen

Ohne andere Ansage gilt die Empfehlung.

| Frage | Empfehlung | Alternative |
|---|---|---|
| Käufer merken | erst nach Ankreuzen | immer merken; dann entstünde ungefragt eine Kundenliste |
| Datei mit Käufern | wie die IBAN geschützt | lesbar; dafür auf einen anderen Rechner übertragbar |
| Name des Fensters | „E-Rechnung ansehen“ | „E-Rechnung prüfen“ behalten |
| Kommt bis Februar keine echte Rechnung | DET-01 nur mit nachgebauten Seiten abschließen | DET-01 verschieben |

## Risiken

- **Angabe beim falschen Käufer:** der schwerste Fehler in KAE-01. Dagegen stehen der genaue
  Vergleich, das Zurücknehmen nach Regel 4 und Schritt 3, der seitdem auch Lieferantennummer und
  Referenz zeigt.
- **Weggelassene Spalte war doch Teil der Tabelle:** Dagegen stehen die Bedingungen in DET-01. Eine
  Spalte ohne Betrag fiele in der Summenprüfung nicht auf.
- **Anzeige verschweigt etwas:** Dagegen steht LES-01, Regel 3.
- **Umfang:** LES-01 ist der größte Punkt. Dauert er zu lange, erscheint 0.7.0 ohne LES-01 und
  LES-02, und beide kommen in 0.8.0.

## Nicht in 0.7.0

- Texterkennung für eingescannte Rechnungen, KI-Erkennung
- XRechnung 4.0; die endgültige Fassung wird im Frühjahr 2027 erwartet
- Ersatz für PDFsharp und die übrigen Punkte aus [`BACKLOG.md`](BACKLOG.md)
- Rechnungen schreiben, Rechnungsnummern, Buchhaltung, Mahnungen, Versand, Archiv

**Macht der Auftraggeber selbst:** Antrag auf kostenlose Signatur bei der
[SignPath Foundation](https://signpath.org/terms) und die Aufnahme in
[winget](https://learn.microsoft.com/windows/package-manager/package/repository). Ob winget eine
Signatur verlangt, ist noch zu klären.

## Nachweise

Hier trägt jede Umsetzung ihre Akzeptanzkriterien und Belege ein.

### ER-070-DET-01

Alle Tests stehen in `MarginColumnTests`.

| Kriterium | Beleg |
|---|---|
| rechts und links | `KontaktspalteRechtsStörtNicht` an sieben Höhen, `KontaktspalteLinksStörtNicht`, `KontaktspalteAufBeidenSeitenDerRechnung` |
| nichts ragt hinein | `TextDichtAmLetztenBetrag…`, `TextZwischenDenSpalten…`, `LangesWortDerLinkenSpalte…`, `LangesWortNebenDenSummen…` |
| reicht über die Tabelle hinaus | `EsGenügtWennDieSpalteNachEinerSeiteHinausreicht`, Gegenfall `SpalteNurNebenDerTabelle…` |
| kein Betrag, keine bekannte Überschrift | `SpalteMitBetrag…` mit vier Schreibweisen, `BekannteÜberschriftInDerSpalte…`, `BekannteÜberschriftKnappÜberDemKopf…` |
| eine Position ohne Text daneben | `UnbekannteSpalteMitWertInJederZeile…`, `TextNebenJederPosition…` |
| zuerst wie bisher, Prüfungen unverändert | Vergleich alt und neu, `RechenprobeGiltAuchOhneDieSpalte` |

- **Strenger als gefordert:** Betrag, „%“ und Währung zählen auf der ganzen Seite, nicht nur neben
  der Tabelle. Außerdem braucht die Spalte neben der Tabelle mindestens eine eigene Zeile.
- **Vergleich alt und neu:** 8.000 zufällige Tabellen ohne Kontaktspalte ergeben dasselbe. Mit
  Kontaktspalte kamen von 547 Tabellen, die der alte Stand deswegen verwarf, 307 dazu. Alle 307
  stimmen mit derselben Rechnung ohne Spalte überein.
- **Grenze bei kurzen Tabellen:** Steht zufällig neben jeder Position Kontakttext, bleibt es beim
  Verwerfen. Mit einer einzigen Position wurden 52 von 103 Tabellen gelesen. Verglichen mit einer
  Fassung, die auch die Höhe der Wörter auswertet, sind das 31 weniger. Diese Fassung weicht von
  der letzten Bedingung ab und ist deshalb nicht eingebaut.
- **Schon vorher so und nicht geändert:** Beginnt eine linke Spalte erst unter dem Tabellenkopf,
  kann ein Wort daraus in Beschreibung oder Bezeichnung landen. Regel 2 lässt das unberührt.
- **Brechproben:** 13 Änderungen an den Regeln machten je mindestens einen Test rot, die Gegenprobe
  blieb grün. Dabei fiel eine Lücke auf: Eine Überschrift knapp über dem Kopf wurde nicht geprüft.
- **Tests:** 2.419 Kerntests und 157 Integrationstests mit externen Prüfwerkzeugen grün,
  Formatprüfung sauber, Bau der Anwendung ohne Warnung.
- **Dauer:** Eine künstliche Datei mit 100 dicht beschriebenen Seiten braucht 8 statt 7 Sekunden.

**Nicht geprüft:** die Rechnung aus Issue 21 und andere echte Rechnungen auf Briefpapier.

### ER-070-KAE-01

- `BuyerMemoryTests`, `RememberedBuyerStoreTests` und `BuyerMemoryViewTests`: jede Regel, der
  gespeicherte Inhalt vollständig, 19 Brechproben rot, Gegenprobe grün.
- 2.478 Kerntests und 157 Integrationstests mit Mustang und KoSIT grün.
- Durchlauf mit den echten ViewModels und vier PDFs: Die Rechnung an Käufer Y enthält nichts von
  Käufer X, die nächste an X enthält das Gemerkte. Der Schutz war dabei ein Ersatz für DPAPI.
- **Offen:** Fenster, Tastatur, Sprachausgabe und der echte Schutz mit DPAPI am Windows-Rechner,
  siehe `RELEASE-CHECKLIST.md`.

### ER-070-TAX-01

- `EndToEndConformanceTests` führt K vom Formular bis zur fertigen PDF, allein, neben 19 % und als
  Gutschrift. `XRechnungReferenceTests` prüft dieselben Fälle als XRechnung, dazu Nordirland.
- Je Pflichtangabe lehnt der KoSIT-Validator die unvollständige Datei mit derselben Regel ab, die
  auch die Anwendung nennt: BR-IC-02, BR-IC-10, BR-IC-11, BR-IC-12, BR-DE-10 und BR-DE-11.
- Die 15 bisherigen Soll-Dateien sind unverändert, `16-innergemeinschaftlich.xml` ist neu.
- 2.515 Kerntests und 163 Integrationstests grün, 15 Brechproben rot, Gegenprobe grün.
- **Nebenbei behoben:** Eine USt-IdNr. mit XI (Nordirland) galt als ungültig. Fehlte die Begründung,
  nannte der Befund immer die Regel für Kategorie E. „Zum Feld“ führt jetzt auch zur Begründung.
- **Offen:** das Formular am Windows-Rechner, siehe `RELEASE-CHECKLIST.md`.

### ER-070-LES-01

- **Vollständig:** `alle-angaben.xml` enthält jede Angabe der Norm. `InvoicePageTests` ändert jeden
  Wert und jedes Attribut darin einzeln, und jedes Mal ändert sich die Seite.
- **Eigene Rechnungen:** Alle 16 Sollfassungen werden gelesen und mit den Ausgangsdaten verglichen.
- **Fremde Rechnungen:** einmalig alle 42 CII-Dateien der
  [KoSIT-Testsammlung](https://github.com/itplr-kosit/xrechnung-testsuite) (Stand 23.12.2026,
  Apache-Lizenz 2.0), dazu die Musterdatei, zusammen 4.731 Werte. Verglichen wurde mit der Umrechnung
  `cii-xr.xsl`, die Mustang mitliefert. Kein Wert fehlte. Diese Umrechnung vertauscht die beiden
  Steuersummen BT-110 und BT-111; hier gilt die amtliche Prüfregel BR-CO-15.
- Die Sammlung liegt nicht im Repository. Sie enthält keine Dateien in MINIMUM, BASIC und
  EXTENDED. Diese Profile sind nur mit selbst gebauten Beispielen geprüft.
- Der Ablauf im echten ViewModel mit CII, 1.000 Positionen, beschädigter XML und gewöhnlicher PDF
  stimmt. 1.000 Positionen sind unter Linux nach etwa einer halben Sekunde gelesen.
- 2.558 Kerntests und 163 Integrationstests grün, 17 Brechproben rot, Gegenprobe grün.
- **Offen:** das Fenster am Windows-Rechner, siehe `RELEASE-CHECKLIST.md`.

### ER-070-LES-02

- **Dieselbe Anzeige:** Die Musterrechnung mit jeder Angabe der Norm liegt auch als UBL-Rechnung und
  UBL-Gutschrift vor. Beide ergeben die Anzeige der CII-Fassung, bis auf fünf im Test
  einzeln genannte Unterschiede der Sprachen und der Rechnungsart. Alle drei Dateien
  bestehen das amtliche XML-Schema.
- **Fremde Rechnungen:** einmalig 53 UBL-Dateien der KoSIT-Testsammlung und die zwei Musterdateien
  mit den Umrechnungen verglichen, die Mustang mitliefert. In der Tabelle der Positionen fehlen
  nur die 80 Unterpositionen der XRechnung-Erweiterung; das Fenster nennt sie unter „Weitere
  Angaben“. Eine angebliche Abweichung bei Bemerkungen ist gewollt: Das Kennzeichen steht getrennt.
- **Paare:** 40 Rechnungen der Sammlung liegen in beiden Sprachen vor. 18 stimmen völlig überein.
  Bei den übrigen unterscheiden sich die Dateien selbst; je Datei stimmt die Anzeige mit der
  Umrechnung überein.
- Die Gegenprüfung erzeugter Dateien liest weiterhin nur CII.
- 2.573 Kerntests und 163 Integrationstests grün, 9 von 11 Brechproben rot, Gegenprobe grün. Die
  zwei grünen ändern nichts am Verhalten: Jede Stelle wird nur einmal gelesen.
- **Offen:** das Fenster am Windows-Rechner, siehe `RELEASE-CHECKLIST.md`.

### ER-070-FIX-01 bis FIX-04

Jeder Punkt hatte vor der Behebung mindestens einen roten Test. Danach lief er im echten Fenster.

| Punkt | Tests | Im Fenster |
|---|---|---|
| FIX-01 | `ReviewWarningTests` | Lieferland Deutschland: beide Warnungen in Schritt 3 sichtbar; nach der Korrektur weg |
| FIX-02 | `ScreenReaderListTests` | über die Schnittstelle der Vorleseprogramme: kein technischer Name bei sechs Dateien; zwei Käufer nacheinander gelöscht |
| FIX-03 | `EInvoiceCheckUiTests` | mit echten Tasten bis zu den Summen und zurück; Mausrad bei 1.000 Positionen in beide Richtungen |
| FIX-04 | `EInvoiceCheckDisplayFormattingTests` | gewöhnliche PDF, fremde XML und beschädigte Datei nennen den Grund oben |

- Der erste Stand von FIX-03 war im Test grün und im Fenster wirkungslos: Ein Rollbereich ist in WPF
  von sich aus kein Tab-Halt. Der Test prüft das jetzt mit.
- 2.595 Kerntests und 163 Integrationstests mit Mustang und KoSIT grün, Formatprüfung sauber.
- Beim Test davor schon in Ordnung: Kontaktspalte rechts und links, Merken mit dem echten Schutz durch
  DPAPI, alle Käufer löschen mit „Ja“ und „Nein“, Lieferung nach Österreich als ZUGFeRD und als
  XRechnung, 150 % und 200 % Skalierung.

**Nicht geprüft:** laufende Sprachausgabe und echte Rechnungen.

### ER-070-REL-01

Veröffentlicht am 26.12.2026. Installer, mehrere PDFs nacheinander an verschiedene Käufer und alle neuen
Funktionen sind am endgültigen Paket geprüft, siehe [Abnahmeprotokoll](ACCEPTANCE-0.7.0-WINDOWS.md).
