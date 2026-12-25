# BorstWerk E-Rechnung – Anforderungen Version 0.4.0

**Freigegeben am 25.12.2026** (Gate 2: alle Punkte). Umgesetzt und geprüft bis auf
ER-040-REL-01. **Noch nicht veröffentlicht;** die Veröffentlichung ist beauftragt.

**Ziel:** Aus einer vorhandenen PDF-Rechnung auch eine XRechnung für Behörden
erzeugen. ZUGFeRD bleibt der Normalfall und ändert sich nur im genauen Einzelpreis
(ER-040-XML-02).

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-040-OUT-01 – XRechnung als zweites Ausgabeformat | hoch | mittel |
| ER-040-FLD-01 – Pflichtangaben für Behörden erfassen | hoch | mittel |
| ER-040-XML-01 – XRechnung-Datei erzeugen und prüfen | hoch | mittel |
| ER-040-XML-02 – Einzelpreis auch in ZUGFeRD ungerundet | mittel | klein |
| ER-040-DET-01 – Leitweg-ID aus der PDF erkennen | mittel | klein |
| ER-040-MAIL-01 – E-Mail-Entwurf nur mit der XML | mittel | klein |
| ER-040-CHK-01 – XRechnung-Datei öffnen und prüfen | mittel | mittel |
| ER-040-REL-01 – Version 0.4.0 veröffentlichen | Abschluss | klein |

## Grundlage

Geprüft am 25.12.2026:

- Gültig ist **XRechnung 3.0**, mindestens bis 31.07.2027
  ([xeinkauf.de](https://xeinkauf.de/xrechnung/versionen-und-bundles/)).
- **XRechnung 4.0** liegt nur als Vorabversion vor; die endgültige Fassung wird im
  Frühjahr 2027 erwartet. Ab wann sie Pflicht wird, steht noch nicht fest.
- Der Bund nimmt eine XRechnung nur als **reine XML-Datei** an, auch im
  ZUGFeRD-Profil XRECHNUNG. Eine PDF mit eingebetteten Daten genügt nicht
  ([e-rechnung-bund.de](https://e-rechnung-bund.de/ubertragungskanale/peppol)).
- Beim Bund gehen Rechnungen über die Plattform OZG-RE ein: Weberfassung, Upload,
  E-Mail oder Peppol, jeweils nach Anmeldung. Bei E-Mail führen zusätzliche
  Anhänge zur Ablehnung
  ([e-rechnung-bund.de](https://e-rechnung-bund.de/ubertragungskanale/e-mail)).
- Länder und Kommunen haben eigene Regeln. Die Anwendung kennt sie nicht.

## ER-040-OUT-01 – XRechnung als zweites Ausgabeformat

1. In Schritt 2 wählt der Nutzer „ZUGFeRD-PDF“ oder „XRechnung (XML für
   Behörden)“. ZUGFeRD ist vorausgewählt, auch nach „Neue Rechnung“.
2. Ein kurzer Text sagt, wofür XRechnung gedacht ist und dass die XML ohne
   sichtbare Rechnung auskommt. Die Anwendung entscheidet nicht selbst, welches
   Format der Empfänger verlangt.
3. Bei XRechnung entsteht genau eine XML-Datei und auf Wunsch der Prüfbericht.
   Die Original-PDF wird nur gelesen und nicht eingebettet.
4. Hindernisse, die nur das Einbetten betreffen, etwa fehlende Schriften, halten
   eine XRechnung nicht auf.
5. Eine Umschaltung löscht keine Eingaben.

## ER-040-FLD-01 – Pflichtangaben für Behörden erfassen

**Problem:** XRechnung verlangt Angaben, die ZUGFeRD offenlässt. Ansprechpartner
und Telefon kennt der Entwurf schon, in der Oberfläche fehlen sie.

1. Neue Felder beim Verkäufer: Ansprechpartner und Telefon. Beide lassen sich in
   der Firmenvorlage speichern; ältere Vorlagen bleiben lesbar.
2. Nur bei XRechnung sind Pflicht: Ansprechpartner, Telefon und E-Mail des
   Verkäufers, Postleitzahl und Ort beider Seiten, Zahlungsangaben, eine
   elektronische Adresse des Käufers und die Leitweg-ID oder eine andere vom
   Käufer genannte Referenz.
3. Das vorhandene Feld „Kundenreferenz“ heißt bei XRechnung „Leitweg-ID oder
   Referenz“. Sieht der Wert wie eine Leitweg-ID aus und stimmt die Prüfziffer
   nicht, erscheint eine Warnung, kein Fehler.
4. Fehlt etwas, nennt die Meldung das Feld in Alltagssprache und führt dorthin.
   Bei ZUGFeRD kommt keine neue Pflicht hinzu.

## ER-040-XML-01 – XRechnung-Datei erzeugen und prüfen

1. Die Datei entsteht in der schon verwendeten XML-Sprache CII mit der Kennung
   von XRechnung 3.0. Kennung und Version stehen an genau einer Stelle.
2. Berechnung, Rabatte, Zuschläge und Steuerbefreiung gelten unverändert.
3. Die Pflichtregeln der XRechnung (BR-DE und die übernommenen Peppol-Regeln)
   werden vor der Ausgabe geprüft, soweit sie für die erfassbaren Angaben gelten.
4. Die fertige Datei wird erneut gelesen und mit den bestätigten Daten verglichen.
5. Der Prüfbericht nennt nur Prüfungen, die wirklich liefen. Bei einer XML steht
   dort nichts über PDF/A.
6. Eine Datei mit Fehlern wird nicht gespeichert.

## ER-040-XML-02 – Einzelpreis auch in ZUGFeRD ungerundet

**Problem:** ZUGFeRD-Dateien enthielten den Einzelpreis auf zwei Stellen gerundet,
obwohl vier erlaubt sind und genau gerechnet wird. Gefunden beim Bau von XML-01,
nachträglich freigegeben am 25.12.2026.

1. Der Einzelpreis steht mit zwei bis vier Nachkommastellen in der Datei, so wie er
   erfasst wurde.
2. Preise mit höchstens zwei Nachkommastellen und alle Beträge bleiben unverändert.

## ER-040-DET-01 – Leitweg-ID aus der PDF erkennen

1. Übernommen wird nur ein Wert hinter der Beschriftung „Leitweg-ID“ mit gültigem
   Aufbau und richtiger Prüfziffer.
2. Zwei verschiedene Werte, eine falsche Prüfziffer oder eine Nummer ohne
   Beschriftung lassen das Feld leer.
3. Eine erkannte Leitweg-ID schaltet nicht selbst auf XRechnung um. Schritt 2
   weist darauf hin.

## ER-040-MAIL-01 – E-Mail-Entwurf nur mit der XML

1. Der Entwurf enthält bei XRechnung genau einen Anhang: die XML.
2. Es bleibt ein Entwurf. Anmeldung bei der Plattform, Adresse und Versand sind
   Sache des Nutzers; darauf weist die Anwendung hin.

## ER-040-CHK-01 – XRechnung-Datei öffnen und prüfen

**Problem:** Eine XML lässt sich nicht wie eine PDF ansehen. Ohne Anzeige kann der
Nutzer seine fertige Datei kaum kontrollieren.

1. „E-Rechnung prüfen …“ öffnet auch einzelne XML-Dateien in CII und zeigt
   dieselben Kerndaten, Summen und Befunde wie bei einer ZUGFeRD-PDF.
2. Eine XRechnung in der zweiten XML-Sprache UBL wird erkannt und benannt, aber
   nicht ausgewertet.
3. Der Hinweis bleibt, dass dies keine vollständige Prüfung nach der Norm ist.

## ER-040-REL-01 – Version 0.4.0 veröffentlichen

Veröffentlichung am 25.12.2026 vom Auftraggeber beauftragt. Es gelten die Regeln
von ER-035-REL-01.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.4.0-WINDOWS.md`](ACCEPTANCE-0.4.0-WINDOWS.md) und
[`RELEASE-NOTES-0.4.0.md`](RELEASE-NOTES-0.4.0.md).

## Plan (Gate 2)

Jeder Punkt wird ein eigener Commit, rote Tests und Negativfälle zuerst.

1. **FLD-01**, weil alles andere diese Angaben braucht.
2. **XML-01:** Der vorhandene `CiiInvoiceWriter` bekommt ein Profil statt einer
   Kopie. Ein Vergleichstest sichert, dass ZUGFeRD-Dateien bytegleich bleiben.
   Die Zusatzregeln werden eigene Regelklassen.
3. **OUT-01:** `EInvoiceService` überspringt bei XRechnung die PDF-Schritte.
4. **DET-01, MAIL-01, CHK-01**, danach Gesamtprüfung und Windows-Abnahme.

**Nachweis:** Durchstiche für Regelsteuersatz, zwei Steuersätze, Rabatt mit
Versand und Kleinunternehmer. Jede Datei muss im KoSIT-Validator und in Mustang
bestehen; für jede Pflichtregel gibt es eine Datei, die daran scheitert. Dazu alle
bisherigen Tests und die laufende Anwendung.

**Diff-Grenze:** XML-Erzeugung, Prüfregeln, Ablauf der Erzeugung, Schritt 2 und
Ergebnis, Firmenvorlage, Prüffenster, E-Mail-Entwurf, Tests, Dokumente. Keine neue
Abhängigkeit in der Anwendung.

**Risiken:**

- XRechnung 4.0 erscheint voraussichtlich kurz nach 0.4.0. Eine spätere Fassung
  muss sie ergänzen, bevor 3.0 ausläuft.
- Die Annahme durch eine echte Behörde können wir nicht testen. Der
  KoSIT-Validator ist der bestmögliche Ersatz.
- Beim Bau geklärt: Die Leitweg-ID darf als elektronische Adresse des Käufers
  dienen (Kennung 0204). Der KoSIT-Validator nimmt solche Dateien an.

## Nachweis

| Anforderung | Belegt durch |
|---|---|
| OUT-01 | `OutputFormatChoiceTests`, `XRechnungPipelineTests` |
| FLD-01 | `LeitwegIdTests`, `XRechnungRuleTests`, `XRechnungFieldTests`, `SellerContactTemplateTests` |
| XML-01 | `XRechnungWriterTests`, `XRechnungReferenceTests`, Golden Master |
| XML-02 | `XRechnungWriterTests`, Golden Master `06-rundung` |
| DET-01 | `LeitwegIdDetectionTests` |
| MAIL-01 | `EmlDraftServiceTests`, `OutputFormatChoiceTests` |
| CHK-01 | `EInvoiceCheckServiceTests`, `OutputFormatChoiceTests` |

- Rote Tests vor der Umsetzung und 15 Brechproben zu Ablauf, Regeln, Erkennung,
  E-Mail und Prüffenster. Eine blieb zuerst unbemerkt, das fehlende erneute
  Einlesen der XML; dafür gibt es jetzt einen eigenen Test.
- Der KoSIT-Validator nimmt alle zehn Szenarien, Kleinunternehmer und die
  Leitweg-ID als Adresse ohne Befund an. Er lehnt zwölf unvollständige Dateien
  wegen genau der Regel ab, die unsere Meldung nennt.
- Alle bisherigen Beispielrechnungen neu gemessen: gleiches Ergebnis wie in 0.3.5.
- In der laufenden Anwendung geprüft: Hinweis nach erkannter Leitweg-ID, Wechsel
  des Formats, Befund mit „Zum Feld“, fertige Datei (von KoSIT angenommen),
  Prüffenster, signierte PDF als XRechnung und Rückkehr zu ZUGFeRD.
- **Nicht geprüft:** Annahme durch eine echte Behörde und das Öffnen des
  Entwurfs in einem Mailprogramm.
- XML-02 ändert von zehn Golden Mastern genau einen, und darin nur die drei
  Einzelpreise. Mustang beurteilt alle 15 Vergleichsdateien wie erwartet.

## Nicht in 0.4.0

- Versand über Peppol oder Hochladen aus der Anwendung
- XRechnung 4.0, UBL erzeugen oder auswerten
- weitere Dokumente oder die Original-PDF in der XML
- Skonto in der maschinenlesbaren Form der XRechnung
- Gutschriften, Lastschrift und Kartenzahlung als neue Funktionen
- zweizeilige Tabellenköpfe und Kurzformen von Zahlungsbedingungen

## Entschieden am 25.12.2026

1. **Nur reine XML oder zusätzlich eine PDF im Profil XRECHNUNG?**
   Nur XML. Die PDF-Variante nimmt der Bund nicht an.
2. **CHK-01 schon in 0.4.0?** Ja, sonst bleibt die fertige XML für den
   Nutzer unsichtbar.
3. **KoSIT-Validator für unsere Tests herunterladen?** Ja, mit fester
   Version und Prüfsumme, nur für Entwicklung und CI. Er kommt nicht in die
   Anwendung und nicht in den Installer.
