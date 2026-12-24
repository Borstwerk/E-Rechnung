# BorstWerk E-Rechnung – Anforderungen Version 0.3.2

## Status

| Anforderung | Stand |
|---|---|
| ER-032-TAX-01 – Rechnungen ohne Umsatzsteuer | freigegeben und umgesetzt, Windows-Abnahme offen |
| ER-032-DET-01 – Mengeneinheiten richtig und breiter erkennen | freigegeben und umgesetzt, Windows-Abnahme offen |
| ER-032-REL-01 – Version 0.3.2 festlegen und Veröffentlichung vorbereiten | vorbereitet, Abnahme und Veröffentlichung offen |

Produktgrenzen und allgemeine Qualitätsanforderungen gelten unverändert aus
[`REQUIREMENTS-0.3.0.md`](REQUIREMENTS-0.3.0.md).

## ER-032-TAX-01 – Rechnungen ohne Umsatzsteuer erzeugen können

**Status:** Anforderung und Plan am 24.12.2026 freigegeben, umgesetzt.
Windows-Abnahme und Veröffentlichung stehen aus.

### Problem / Grund

Dieser Abschnitt beschreibt den Stand vor der Änderung. Schritt 2 bietet je
Position sieben Steuerkategorien an. Für fünf davon verlangt EN 16931 eine
Begründung (BT-120), und die Regelprüfung hält die Rechnung ohne sie mit
`APP-VAT-012` an. Im Formular gibt es dafür kein Feld. Damit lässt sich keine
Rechnung mit einer dieser fünf Kategorien erzeugen.

Betroffen sind zum Beispiel Kleinunternehmer (§ 19 UStG), steuerfreie
Leistungen (§ 4 UStG) und Bauleistungen mit Steuerschuldnerschaft des
Leistungsempfängers (§ 13b UStG).

Eine Probe am 24.12.2026 hat den Kern der Anwendung (Stand `5b51841`) mit
Formulardaten ausgeführt und die XML mit Mustang 2.24.0 geprüft:

| Kategorie | vor der Änderung | mit Begründung, eigene Prüfung | mit Begründung, CEN-Schematron |
|---|---|---|---|
| E – steuerbefreit | angehalten | frei | gültig, auch nach § 19 ohne USt-IdNr. und gemischt mit 19 % |
| AE – Reverse Charge | angehalten | frei | gültig, auch gemischt mit 19 % |
| G – Ausfuhrlieferung | angehalten | frei | gültig; ohne USt-IdNr. des Verkäufers ungültig (`BR-G-02`) |
| K – innergemeinschaftliche Lieferung | angehalten | frei | **ungültig** (`BR-IC-12`: Lieferland fehlt) |
| O – nicht steuerbar | angehalten | frei | **ungültig** (`BR-O-05`; mit USt-IdNr. auch `BR-O-02`) |

Ein Begründungsfeld allein würde bei K, O und einem Teil von G also eine
ungültige E-Rechnung als fertig ausgeben. Geprüft wurde nur die XML, nicht die
Oberfläche und nicht die fertige PDF.

### Anforderung

Schritt 2 fragt die Begründung ab, sobald eine Position sie braucht. Auswählbar
ist eine Steuerkategorie nur, wenn die Anwendung daraus nachweislich eine
gültige E-Rechnung erzeugt.

### Akzeptanzkriterien

1. Verwendet mindestens eine Position E, AE oder G, erscheint unter der
   Positionstabelle je Kategorie genau ein Begründungsfeld. Ohne solche
   Position ist der Bereich nicht sichtbar.
2. Bei AE steht „Steuerschuldnerschaft des Leistungsempfängers“ im Feld, bei G
   „Steuerfreie Ausfuhrlieferung“. Beide Texte sind änderbar.
3. Bei E bleibt das Feld leer, weil der Grund nicht feststeht. Die Anwendung
   schlägt „Steuerbefreiung für Kleinunternehmer (§ 19 UStG)“ zur Auswahl vor;
   freier Text ist möglich.
4. Eine leere Begründung hält die Rechnung weiterhin mit `APP-VAT-012` an. Die
   Meldung nennt das Feld, in dem sie fehlt.
5. Wechselt eine Position auf E, AE oder G und ist ihr Steuersatz leer, wird
   `0` eingetragen. Ein schon eingetragener Satz bleibt stehen und wird wie
   bisher beanstandet.
6. G ohne USt-IdNr. des Verkäufers wird vor der Ausgabe verständlich angehalten.
7. K und O stehen nicht mehr zur Auswahl.
8. Schritt 3 zeigt die Begründungen neben den übrigen Kerndaten.
9. „Neue Rechnung“ entfernt die Begründungen.
10. Für jede auswählbare Kategorie besteht eine aus Formulardaten erzeugte
    PDF das CEN-Schematron und veraPDF.

### Nicht Bestandteil

- K und O als erzeugbare Kategorien. K braucht ein Feld für das Lieferland
  (BT-80). O braucht eine XML ohne Steuersatz und USt-IdNr. und lässt sich nicht
  mit anderen Kategorien mischen. Beides wäre eine eigene Anforderung.
- Erkennung von „§ 19 UStG“ oder steuerfreien Positionen aus der PDF. Tabellen
  ohne 7 % oder 19 % sind weiter von Hand zu erfassen.
- Speichern der Begründung in der Firmenvorlage.
- Verschiedene Begründungen für dieselbe Kategorie in einer Rechnung.
- Auswahl eines VATEX-Codes (BT-121). Er ist freiwillig, der Text genügt.
- Eine Aussage, ob eine Befreiung steuerlich zutrifft.

### Nachweis

Stand 24.12.2026, lokal unter Windows mit Mustang 2.24.0:

- Alle Tests grün: 1278 im Kern (vorher 1254), 110 Integrationstests (vorher
  102), keiner übersprungen. Die Golden Master sind unverändert.
- S, Z, E, AE und G bestehen vom Formularentwurf bis zur fertigen PDF
  Schematron und veraPDF, ebenso E und AE gemischt mit 19 % und § 19 ohne
  USt-IdNr.
- Alle drei Brechproben machen einen Test rot.
- Die Ansichten von Schritt 2 und 3 wurden in einer Hilfsanwendung bei
  940 × 640 mit simulierten Eingaben ausgeführt: Kategorie in der Tabelle
  wechseln, leere Begründung, eigener Text, Vorschlag wählen, zurücksetzen.

Offen ist die manuelle Prüfung der installierten Anwendung nach
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md).

Eine Abweichung vom Plan: In Schritt 3 steht die Begründung unter den
Kerndaten statt als Zeile darin. Das Raster dort macht alle Zeilen gleich hoch,
ein langer Text hätte jede gestreckt.

## Gate-2-Plan zu ER-032-TAX-01

### Bestand

| Baustein | Stand |
|---|---|
| `InvoiceDraft.ExemptionReasons`, `ExemptionReasonDraft` | vorhanden, wird nirgends befüllt |
| Umwandlung in `Invoice`, Ausgabe durch `CiiInvoiceWriter` | vorhanden und für E und AE über Golden Master belegt |
| `APP-VAT-012` | vorhanden, bleibt gleich streng; die Meldung nennt künftig das Feld |
| `InvoiceDraft.Reset` | leert die Begründungen bereits |
| Formularfeld, Anzeige in Schritt 3 | fehlt |

Die Lücke blieb unbemerkt, weil die Testfälle die Begründung direkt in die
`Invoice` schreiben. Kein Test führt eine Position ohne Umsatzsteuer vom
Formularentwurf bis zur fertigen Rechnung.

### Lösung

1. **Auswählbare Kategorien im Kern festlegen** (`Models/CodeValues.cs`): S, Z,
   E, AE und G. Die Auswahlliste im ViewModel entsteht daraus. So können Tests
   ohne WPF genau die Kategorien prüfen, die der Anwender sieht. Das Enum
   behält K und O.
2. **Begründungen im Entwurf abgleichen** (`Models/InvoiceDraft.cs`): Eine
   Methode legt für jede verwendete Kategorie mit Begründungspflicht einen
   Eintrag an und entfernt nicht mehr verwendete. Vorhandener Text bleibt
   unangetastet. Wird eine Kategorie ganz abgewählt, geht ihr Text verloren.
3. **Aufruf im ViewModel** (`InvoiceDataViewModel`): in den vorhandenen
   Ereignissen für Positionsänderungen, ohne neue Ereigniswege.
4. **Formular** (`InvoiceDataView.xaml`): Bereich „Begründung der
   Steuerbefreiung“ zwischen Positionstabelle und Prüfergebnis.
5. **Regel für G** (`Rules/VatRules.cs`): neuer Befund `APP-VAT-016` zu
   `BR-G-02`.
6. **Schritt 3** (`ReviewView.xaml`, `ReviewViewModel`): eine Zeile
   „Steuerbefreiung“, nur wenn es eine Begründung gibt.

Keine neue Abhängigkeit, keine Änderung am XML-Writer, an der PDF-Verarbeitung,
an gespeicherten Daten oder am Installer.

### Grundlage der Textvorschläge

Wortlaut am 24.12.2026 auf gesetze-im-internet.de nachgelesen:

- § 14a Abs. 5 UStG schreibt die Angabe „Steuerschuldnerschaft des
  Leistungsempfängers“ wörtlich vor.
- § 34a Satz 1 Nr. 5 UStDV verlangt einen Hinweis, dass die Steuerbefreiung für
  Kleinunternehmer gilt.
- § 14 Abs. 4 Satz 1 Nr. 8 UStG verlangt bei einer Steuerbefreiung einen
  Hinweis darauf. Für G gibt es keinen festen Wortlaut; der Vorschlag ist eine
  eigene Formulierung.

### Risiken

| Risiko | Umgang |
|---|---|
| Ein vorbelegter Text wird ungeprüft übernommen | nur bei AE und G, wo die Kategorie den Grund festlegt; sichtbar in Schritt 2 und 3 |
| Der eingesetzte Steuersatz 0 überschreibt eine Eingabe | nur bei leerem Feld |
| Jemand vermisst K oder O | beide führten bisher nie zu einer Rechnung; Hinweis in `KNOWN-LIMITATIONS.md` |
| Käufer ohne USt-IdNr. bei AE | bleibt wie bisher angehalten (`APP-VAT-014`) |

### Tests

- **Entwurf:** Eintrag entsteht, verschwindet und behält seinen Text; Steuersatz
  nur bei leerem Feld; „Neue Rechnung“ leert.
- **Ende zu Ende:** Jede auswählbare Kategorie läuft vom `InvoiceDraft` bis zur
  fertigen PDF durch Mustang. Dazu § 19 ohne USt-IdNr. sowie E und AE gemischt
  mit 19 %.
- **Regel:** G mit und ohne USt-IdNr. des Verkäufers.
- **Oberfläche als Text:** Begründungsfeld und Zeile in Schritt 3 sind gebunden;
  die Auswahlliste stammt aus dem Kern.
- **Brechproben:** K wieder auswählbar machen, den Abgleich entfernen und
  `APP-VAT-016` entfernen. Jedes Mal muss mindestens ein Test rot werden.
- Vorhandene Golden Master bleiben byteweise gleich.

### Manuelle Prüfung unter Windows

- Kleinunternehmer-Rechnung ohne USt-IdNr. mit Lieferantennummer erzeugen.
- § 13b-Rechnung mit gemischten Positionen erzeugen.
- Kategorie wechseln, während die Zelle noch bearbeitet wird.
- Bedienung per Tastatur und Anzeige bei kleinster Fenstergröße.

### Dokumentation

`KNOWN-LIMITATIONS.md` (K, O, eine Begründung je Kategorie), `README.md`,
`RELEASE-CHECKLIST.md`, `TESTING.md`. Version, ProductCode und Release Notes
folgen mit einer eigenen Release-Anforderung.

### Diff-Grenze

Nur die genannten Dateien und zugehörige Tests. Kein Umbau von `InvoiceDraft`,
keine Änderung an der Datenerkennung.

### Mit der Freigabe am 24.12.2026 entschieden

1. K und O verschwinden aus der Auswahl, bis sie gültige Rechnungen ergeben.
2. AE und G werden mit änderbarem Text vorbelegt, E bleibt leer.
3. Die Arbeit läuft als 0.3.2, weil sie eine vorhandene Auswahl benutzbar macht.

## ER-032-DET-01 – Mengeneinheiten richtig und breiter erkennen

**Status:** Anforderung und Plan am 24.12.2026 freigegeben, umgesetzt.
Windows-Abnahme und Veröffentlichung stehen aus.

### Problem / Grund

Dieser Abschnitt beschreibt den Stand vor der Änderung.

1. **„m²“ und „m³“ werden als Meter übernommen.** `NormalizeUnit` entfernt
   alles, was kein Buchstabe und keine Ziffer ist. Die Hochzahl gilt dabei nicht
   als Ziffer, übrig bleibt „m“. Das betrifft Tabellen mit eigener Spalte
   „Einheit“, vermutlich seit 0.2.0. Der Anwender sieht „Meter“ im Formular,
   erhält aber keinen Hinweis; die Summen stimmen trotzdem.
2. **Übliche Einheiten verwerfen die ganze Tabelle.** Erkannt werden nur Stück,
   Stunde, Kilogramm und Meter. Bei „Tag“, „km“ oder „psch.“ sind alle
   Positionen von Hand zu erfassen, obwohl das Formular die Einheiten kennt.

Beides wurde am 24.12.2026 mit synthetischen PDFs über den produktiven
Erkennungsweg nachgestellt.

### Anforderung

Eine Einheit wird nur übernommen, wenn ihre Schreibweise eindeutig ist. Die
üblichen Einheiten kleiner Betriebe gehören dazu.

### Akzeptanzkriterien

1. „m²“ und „m³“ ergeben nie Meter, sondern Quadrat- und Kubikmeter.
2. Zusätzlich erkannt werden, in eigener Spalte und hinter der Menge:

   | Code | Schreibweisen |
   |---|---|
   | `DAY` | Tag, Tage |
   | `WEE` | Woche, Wochen |
   | `MON` | Monat, Monate |
   | `MIN` | Min., Minute, Minuten |
   | `KMT` | km, Kilometer |
   | `MTK` | m², m2, qm |
   | `MTQ` | m³, m3, cbm |
   | `LTR` | l, Liter |
   | `TNE` | t, Tonne, Tonnen |
   | `LS` | psch., pausch., pauschal, Pauschale |

3. Unbekannte Einheiten wie „Fass“ oder „lfd. m“ verwerfen weiterhin die ganze
   Tabelle. Ein Sonderzeichen in einer Einheit wird nie stillschweigend
   entfernt; nur ein Punkt am Ende ist erlaubt.
4. Fehlt die Einheit in der Rechnung, bleibt das Feld leer wie bisher.
5. Bisher erkannte Rechnungen werden unverändert erkannt.

### Nicht Bestandteil

- Umrechnung zwischen Einheiten, Deutung aus der Beschreibung.
- „VE“, „Pkg.“, „Set“ und „Paar“: Bedeutung oder Code sind nicht eindeutig
  genug, solange kein Beispiel vorliegt.
- Eine Menge ohne Zahl, etwa nur „pauschal“ in der Mengenspalte.

### Nachweis

Stand 24.12.2026, lokal unter Windows mit Mustang 2.24.0:

- Alle Tests grün: 1357 im Kern (vorher 1278), 111 Integrationstests (vorher
  110), keiner übersprungen. Die Golden Master sind unverändert.
- Jede Schreibweise der Tabelle wird in beiden Aufbauten erkannt.
- Eine PDF mit allen zehn neuen Einheiten läuft über Erkennung und Formular bis
  zur fertigen Datei und besteht Schematron und veraPDF.
- Eine angehobene „2“ als eigenes Zeichen ergab in vier Höhen nie Meter.
- Drei Brechproben machen Tests rot: Hochzahl entfernen, unbekannte Einheit
  durchlassen, „Kilometer“ aus der Auswahl nehmen.

Offen ist die manuelle Prüfung nach
[`RELEASE-CHECKLIST.md`](RELEASE-CHECKLIST.md).

Abweichungen vom Plan:

- `UnitCodeList.CommonUnits` enthält zusätzlich Minute und Kilometer. Beide
  fehlten in der Auswahl von Schritt 2, eine erkannte Einheit wäre dort als
  leeres Feld erschienen.
- Statt einer Rechnung je Code prüft eine Rechnung alle zehn Codes. Das
  Schematron bewertet jede Position einzeln.

Dabei bestätigt: Ragt eine lange Einheit wie „Pauschale“ über eine schmale
Spalte hinaus, wird die Tabelle verworfen. Diese Grenze galt schon vorher und
steht in `KNOWN-LIMITATIONS.md`.

## Gate-2-Plan zu ER-032-DET-01

1. **Fehler zuerst:** Tests für „m²“ und „m³“ in einer eigenen Spalte, rot mit
   der heutigen Fassung.
2. **`PositionDetector.NormalizeUnit`** entfernt nur noch Leerraum am Rand und
   einen Punkt am Ende. Hochzahlen werden zu „2“ und „3“. Andere Zeichen bleiben
   stehen und führen damit zur Ablehnung.
3. **`PositionDetector.UnitMappings`** erhält die Schreibweisen aus der Tabelle.
4. **`QuantityWithUnit`** lässt „²“ und „³“ in der Form zu; über die Einheit
   entscheidet weiter die feste Liste.

| Risiko | Umgang |
|---|---|
| Bisher tolerierte Schreibweisen mit Sonderzeichen fallen weg | vorhandene Tests bleiben unverändert grün; Freigabe siehe unten |
| Kurze Kürzel wie „t“ und „l“ treffen etwas anderes | nur in der Einheitenspalte oder direkt hinter der Menge, Zeilen- und Summenprüfung bleiben |
| Hochzahl steht in der PDF als eigenes, kleineres Zeichen | eigener Testfall; ist sie nicht sicher zuzuordnen, wird die Tabelle verworfen |

**Tests:** je Schreibweise ein Positivfall in beiden Aufbauten; Negativfälle
„Fass“, „lfd. m“, „m/h“, „m²/Tag“; eine erkannte Rechnung je Code bis zur XML
durch das Schematron. Brechproben: Hochzahl wieder entfernen, eine unbekannte
Einheit durchlassen.

**Diff-Grenze:** `PositionDetector.cs`, zugehörige Tests, `README.md`,
`KNOWN-LIMITATIONS.md`, `TESTING.md`, `RELEASE-CHECKLIST.md`. Keine Änderung an
Tabellenkopf, Summenprüfung oder Formular.

**Mit der Freigabe am 24.12.2026 entschieden:**

1. Die Liste der Schreibweisen gilt wie in der Tabelle.
2. Lieber eine Tabelle verwerfen als eine Einheit mit unbekanntem Sonderzeichen
   zu deuten.
3. Die Arbeit läuft mit in 0.3.2.

## ER-032-REL-01 – Version 0.3.2 festlegen und Veröffentlichung vorbereiten

**Status:** Vorbereitet, Windows-Abnahme und Freigabe zur Veröffentlichung offen

### Problem / Grund

Die Änderungen erreichen Anwender nur mit einer neuen Fassung. Sie braucht eine
eigene Versionsnummer und einen eigenen festen ProductCode, damit das Upgrade von
0.3.1 funktioniert.

### Akzeptanzkriterien

- `VersionPrefix` ist `0.3.2` und bleibt die einzige Versionsquelle.
- 0.3.2 hat genau einen festen, neuen ProductCode. Die Codes von 0.1.0 bis 0.3.1
  und der UpgradeCode bleiben unverändert.
- Das veröffentlichte Paket entsteht aus dem gemergten, sauberen Stand von
  `main`. Abgenommen und veröffentlicht wird derselbe Dateisatz.
- Tag, GitHub Release und die Umstellung der README auf 0.3.2 brauchen eine
  eigene Freigabe. Vorher zeigen die Downloadlinks weiter auf 0.3.1.

### Nicht Bestandteil

- Änderungen an Installerregeln, Buildskripten oder CI sowie Code Signing.

### Nachweis

- `VersioningTests` und `InstallerScopeTests`.
- [`ACCEPTANCE-0.3.2-WINDOWS.md`](ACCEPTANCE-0.3.2-WINDOWS.md) und
  [`RELEASE-NOTES-0.3.2.md`](RELEASE-NOTES-0.3.2.md).
