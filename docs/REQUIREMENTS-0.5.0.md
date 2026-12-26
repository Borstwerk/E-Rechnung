# BorstWerk E-Rechnung – Anforderungen Version 0.5.0

**Entwurf vom 25.12.2026.** Der Auftraggeber hat ihn am selben Tag freigegeben und
vorher eine Prüfung der Vorschriften verlangt. Sie ist unten eingearbeitet und hat
TYP-01 und PAY-01 verändert. Danach wurde die Umsetzung beauftragt, nicht die
Veröffentlichung.

**Stand:** TYP-01, PAY-01, DET-01 und BUY-01 sind umgesetzt. Die Veröffentlichung ist
vorbereitet, aber noch nicht freigegeben.

**Ziel:** Nicht nur gewöhnliche Rechnungen, sondern auch Stornos, Gutschriften und
Schlussrechnungen mit Anzahlung richtig als E-Rechnung ausgeben.

| Anforderung | Nutzen | Aufwand |
|---|---|---|
| ER-050-TYP-01 – Storno, Korrektur und Gutschrift | hoch | mittel |
| ER-050-PAY-01 – Anzahlungen in der Schlussrechnung | hoch | mittel |
| ER-050-DET-01 – Beides aus der PDF erkennen | hoch | mittel |
| ER-050-BUY-01 – „Deutschland“ mit einem Klick eintragen | mittel | klein |
| ER-050-REL-01 – Version 0.5.0 veröffentlichen | Abschluss | klein |

## Warum gerade das

**Mit 0.4.1 an eigenen Beispielen gemessen:**

- **Gutschrift:** Position und Beträge werden gelesen, die Art der Rechnung nicht.
  Trägt der Anwender die Nummer nach, entsteht eine gewöhnliche Rechnung. Aus einer
  Erstattung über 238 € wird so eine Forderung über 238 €, ohne Warnung.
- **Stornorechnung mit Minusbeträgen:** Die Tabelle wird verworfen, und die Beträge
  werden ohne Minus gelesen. Wer das Minus von Hand einträgt, bekommt den Rat, die
  Rechnungsart „Gutschrift“ zu wählen. Diese Auswahl gibt es aber nirgends.
- **Schlussrechnung mit Anzahlung:** Die Tabelle wird verworfen. Für die Anzahlung
  gibt es kein Feld. In der Datei stünden 1.190 € statt der offenen 714 €.
  Schritt 3 weist auf die Abweichung hin, beheben lässt sie sich nicht.

**Schon vorhanden:** Rechenkern, Schreiber und Codelisten können Gutschrift (381),
Korrektur (384) und gezahlten Betrag seit August 2026, auch mit Tests. Die
Oberfläche hat dafür nie eine Auswahl oder ein Feld bekommen, und der Verweis auf die
ursprüngliche Rechnung fehlt. 0.5.0 baut darauf auf.

## Rechtsprüfung vom 25.12.2026

| Frage | Ergebnis | Quelle |
|---|---|---|
| Ab wann Pflicht? | Umsatz 2026 über 800.000 €: für Leistungen ab dem 1.1.2027 im Inland an Unternehmen. Alle anderen: ab 2028. | § 27 Abs. 38 UStG |
| Muss eine Korrektur eine E-Rechnung sein? | Ja, sofern für den Aussteller schon E-Rechnungspflicht besteht. | BMF 15.10.2026, Rn. 20 |
| Welcher Rechnungstyp? | Noch nicht festgelegt. Zulässig ist jede taugliche Art, wenn sich mit der ursprünglichen Rechnung zusammen ein eindeutiges Bild ergibt. | BMF 15.10.2026, Rn. 20 und 21 |
| Muss sie die ursprüngliche Rechnung nennen? | Ja, eindeutig. In der Regel genügt deren Nummer. | § 31 Abs. 5 UStDV, Abschnitt 14.11 UStAE |
| Ist das Wort „Gutschrift“ auf einer Erstattung ein Problem? | Allein noch nicht. | Abschnitt 14c.1 UStAE |
| Wie stehen Anzahlungen in der Schlussrechnung? | Bis zum 30.6.2030 als Summe in BT-113, Einzelheiten in BT-22. Alternativ in einem eingebetteten Anhang mit Hinweis darauf. | BMF 15.10.2026, Rn. 3 und 4 |
| Reicht bei mehreren Anzahlungen die Summe? | Ja, wenn auch die Summe der Steuer genannt ist. | Abschnitt 14.8 Abs. 7 UStAE |
| Was, wenn sie fehlen? | Die Steuer auf die Anzahlungen wird zusätzlich geschuldet. | Abschnitt 14.8 Abs. 10 UStAE |

Die BMF-Schreiben sowie UStG und UStDV wurden im amtlichen Text gelesen, der
Anwendungserlass (UStAE) nur in einer zusammengefassten Fassung bei NWB.

**Technisch geprüft** mit KoSIT-Validator 1.6.3 und Mustang 2.24.0, je als XRechnung
und ZUGFeRD: Storno mit Minus, ersetzende Korrektur mit Plus, Verweis nur mit
Nummer, Gutschrift, Anzahlung mit Einzelheiten im Freitext. Alles ohne Befund. Ohne
Verweis meldet KoSIT beim Code 384 die Warnung BR-DE-26, beim Code 386 die Warnung
BR-DE-17.

## ER-050-TYP-01 – Storno, Korrektur und Gutschrift

1. Schritt 2 bekommt die Auswahl „Art der Rechnung“:

   | Auswahl | Code | Beträge |
   |---|---|---|
   | Rechnung (vorausgewählt) | 380 | wie bisher |
   | Storno oder Teilkorrektur | 384 | Minus bedeutet Erstattung |
   | Korrigierte Rechnung, ersetzt die alte | 384 | neuer voller Betrag, Plus |
   | Gutschrift an den Kunden | 381 | Plus bedeutet Erstattung |

   Abschlags- und Schlussrechnungen bleiben „Rechnung“.
2. Bei allen Arten außer „Rechnung“ erscheinen Nummer und Datum der ursprünglichen
   Rechnung (BT-25, BT-26). Bei Storno und Korrektur ist die Nummer Pflicht, das
   Datum freiwillig. Bei der Gutschrift, etwa einem Jahresbonus, gibt es ohne Nummer
   einen Hinweis.
3. Minus steht nur an der Menge, nie am Einzelpreis. Eine Gutschrift mit
   Minusbeträgen wird angehalten, weil sich beides aufheben würde. Eine ersetzende
   Rechnung mit negativem Endbetrag ebenso.
4. Bei „Storno oder Teilkorrektur“ mit positivem Endbetrag fragt die Anwendung nach:
   Bekommt der Kunde Geld zurück, passt „Gutschrift“ mit Verweis auf die alte
   Rechnung. Fordert die Korrektur etwas nach, bestätigt der Anwender das.
5. Schritt 3 sagt in Worten, wer zahlt: „Der Kunde zahlt 238,00 €“, „Der Kunde
   bekommt 238,00 € zurück“ oder „Ersetzt Rechnung RE-1, neuer Betrag 238,00 €“.
6. Der Verweis steht zusätzlich als Satz im Freitext (BT-22), etwa „Korrektur zu
   Rechnung RE-1 vom 01.12.2026“. Das Wort „Storno“ steht dort nicht, weil dieselbe
   Auswahl auch für Teilkorrekturen gilt.
7. Prüfbericht, Prüffenster und E-Mail-Entwurf nennen die Art der Rechnung.
8. „Neue Rechnung“ und eine andere PDF stellen auf „Rechnung“ zurück.
9. Gilt für ZUGFeRD und XRechnung.

**Nicht gemeint** ist die Gutschrift im Sinne des Umsatzsteuerrechts, bei der der
Kunde die Abrechnung schreibt (389). Die Auswahl erklärt das in einem Satz.

## ER-050-PAY-01 – Anzahlungen in der Schlussrechnung

1. Unter den Summen lassen sich Anzahlungen eintragen: Nettobetrag, Steuersatz sowie
   Rechnungsnummer und Datum. Nummer und Datum sind freiwillig; mehrere Anzahlungen
   dürfen als eine Summe je Steuersatz eingetragen werden. Steuer und Bruttobetrag
   rechnet die Anwendung aus; die Steuer lässt sich an die gedruckte Rechnung
   anpassen.
2. Die Bruttosumme steht als gezahlter Betrag in der Datei (BT-113), der Zahlbetrag
   ist der Rest.
3. Jede Zeile steht mit Netto, Steuer und Brutto im Freitext der E-Rechnung (BT-22),
   Nummer und Datum, wenn vorhanden. Der Anwender sieht den Text vorher.
4. Summe und Zahlbetrag erscheinen in Schritt 2, Schritt 3 und im Prüfbericht.
5. Sind die Anzahlungen höher als die Rechnung, gibt es wie bisher eine Warnung.
6. Schritt 2 weist darauf hin, dass nur bereits **erhaltene** Zahlungen hierher
   gehören, über die eine Rechnung mit Steuer geschrieben wurde. Nur gestellte, noch
   offene Abschlagsrechnungen gehören nicht dazu.

**Restrechnung:** Wer nur den offenen Rest berechnet, braucht nichts davon und trägt
sie wie heute als gewöhnliche Rechnung ein.

## ER-050-DET-01 – Beides aus der PDF erkennen

1. Die Art wird nur aus einer Überschrift oder Nummernbeschriftung gelesen, etwa
   „Stornorechnung“, „Rechnungskorrektur“, „Gutschrift Nr.“. Ein Satz im Fließtext
   wie „Gutschrift auf Ihr Konto“ zählt nicht.
2. Eine erkannte Art wird mit „bitte prüfen“ vorausgewählt:

   | Überschrift | Beträge | Vorschlag |
   |---|---|---|
   | Storno oder Korrektur | Minus | Storno oder Teilkorrektur |
   | Gutschrift | Plus | Gutschrift |
   | alles andere, etwa Storno oder Korrektur mit Plusbeträgen | | kein Vorschlag, der Anwender muss wählen |

   Im letzten Fall geht es erst nach der Auswahl weiter. So entsteht aus einer
   Erstattung nie unbemerkt eine Forderung.
3. Nummer und Datum der ursprünglichen Rechnung werden aus Angaben wie „Storno zu
   Rechnung RE-1 vom 01.12.2026“ gelesen und nie mit der eigenen Nummer verwechselt.
   „Gutschrift Nr.“ und „Storno-Nr.“ gelten als eigene Nummer.
4. Minusbeträge in Mengen, Zeilen und Summen werden mit Vorzeichen gelesen, aber nur
   bei erkannter oder unklarer Storno-Rechnung.
5. Anzahlungen unter dem Bruttobetrag verwerfen die Tabelle nicht mehr, wenn Brutto
   minus Anzahlungen genau den Zahlbetrag ergibt. Der Bruttobetrag, die Nummer und
   das Datum werden übernommen. Netto und Steuer nur, wenn sie dastehen oder die
   Rechnung nur einen Steuersatz hat, dann mit „bitte prüfen“.

**Negativfälle:** Skonto, Rabatt vor der Steuer, „Betrag bereits per PayPal bezahlt“
ohne Anzahlungsrechnung, Anzahlung vor der Steuer abgezogen (Nettomethode), falsche
Rechenprobe, Verweis auf Auftrag oder Lieferschein, Gutschrift nur als Position,
Widerruf oder Storno in den Geschäftsbedingungen.

## ER-050-BUY-01 – „Deutschland“ mit einem Klick eintragen

**Problem:** Auf Inlandsrechnungen fehlt das Land des Käufers fast immer. Es ist
aber Pflicht und wird heute bei jeder Rechnung aus der langen Liste gewählt.

1. Ist das Land des Käufers leer, steht neben dem Feld der Knopf „Deutschland“. Er
   trägt den Wert als eigene Eingabe ein.
2. Von selbst wird weiterhin nichts eingetragen (DEC-008 bleibt gültig).

## ER-050-REL-01 – Version 0.5.0 veröffentlichen

Es gelten die Regeln von ER-041-REL-01. Die Vorbereitung wurde am 25.12.2026 vom
Auftraggeber beauftragt. Die Veröffentlichung braucht eine eigene Freigabe.

**Nachweis:** `VersioningTests`, `InstallerScopeTests`,
[`ACCEPTANCE-0.5.0-WINDOWS.md`](ACCEPTANCE-0.5.0-WINDOWS.md) und
[`RELEASE-NOTES-0.5.0.md`](RELEASE-NOTES-0.5.0.md).

## Plan (Gate 2)

Jeder Punkt wird ein eigener Commit, rote Tests und Negativfälle zuerst.

1. **TYP-01:** `InvoiceDraft.TypeCode` gibt es schon, nur keine Auswahl. Neu sind
   der Verweis im Modell, `InvoiceReferencedDocument` im `CiiInvoiceWriter`, die
   Regeln und das Auslesen im `CiiInvoiceReader`.
2. **PAY-01:** `PaidAmount` wird schon gerechnet und geschrieben, hat aber kein
   Feld. Der Betrag entsteht künftig aus der Liste der Anzahlungen.
3. **DET-01:** Eigene Detektoren für Art, Verweis und Anzahlungen. Der
   `PositionDetector` bekommt nur die Freigabe für Minusbeträge.
4. **BUY-01**, danach Gesamtprüfung und Dokumente.

**Nachweis:** Durchstiche von der PDF zur gültigen Datei für jede Art in beiden
Formaten, Messung aller bisherigen Beispielrechnungen, Brechproben, laufende
Anwendung. Dateien gewöhnlicher Rechnungen bleiben bytegleich.

**Diff-Grenze:** Rechnungsmodell und Entwurf, Prüfregeln, XML schreiben und lesen,
Erkennung, Schritt 2 und 3, Berichte, Tests, Dokumente. Keine neue Abhängigkeit.

## Nachweis

- Alle Tests bestanden: 2211 im Kern, 157 zur Integration, auch mit Mustang 2.24.0 und
  KoSIT 1.6.3. Vier erkannte Belege laufen in beiden Formaten von der PDF bis zur
  gültigen Datei. Die Dateien gewöhnlicher Rechnungen sind bytegleich.
- Gegen 0.4.1 an 73 Beispiel-PDFs gemessen: Nur Gutschrift, Storno und Schlussrechnung
  werden anders gelesen, alle übrigen gleich.
- 21 Brechproben: Drei blieben zuerst unbemerkt. Dafür kamen Tests hinzu, seither
  werden alle bemerkt.
- Laufende Anwendung: Storno bis zur fertigen Datei, Schlussrechnung bis Schritt 3,
  Sperre bei unklarer Art, Knopf „Deutschland“. Dabei fielen ein abgeschnittenes Datum
  bei den Anzahlungen und technische Namen für Vorleseprogramme auf, beides behoben.
- Installation und Update: siehe [`ACCEPTANCE-0.5.0-WINDOWS.md`](ACCEPTANCE-0.5.0-WINDOWS.md).
- **Nicht geprüft:** echte Belege aus anderen Programmen,
  ein Vorleseprogramm selbst.

## Risiken

- **Vertauschte Richtung:** Erstattung und Forderung zu verwechseln wäre der
  schwerste Fehler. Dagegen stehen der klare Satz in Schritt 3, die Pflicht zur
  Auswahl bei unklaren Fällen und die Sperre für Gutschriften mit Minus.
- **Steuer doppelt ausgewiesen:** In einer Schlussrechnung ohne Angaben zu den
  Anzahlungen kann die Steuer doppelt geschuldet sein (§ 14c UStG). Darum gehören
  die Einzelheiten in den Freitext. Ob die Rechnung steuerlich stimmt, prüft die
  Anwendung nicht.
- Echte Stornos und Schlussrechnungen aus anderen Programmen liegen nicht vor.

## Nicht in 0.5.0

- Baurechnungen mit eigenem Code (875 bis 877), Sicherheitseinbehalt, Aufmaß
- eigener Code für Anzahlungsrechnungen: KoSIT und FeRD empfehlen 386, der
  KoSIT-Validator warnt bei XRechnung aber genau davor. Sie bleiben „Rechnung“ (380).
- eigenes Feld für das Datum eines Zahlungseingangs vor der Rechnung (BT-7)
- mehrere ursprüngliche Rechnungen in einem Storno
- Gutschriftverfahren (389)
- Skonto in maschinenlesbarer Form, weitere Anlagen in der E-Rechnung
- mehrere PDFs in einem Durchgang
- XRechnung 4.0; die endgültige Fassung wird im Frühjahr 2027 erwartet

## Entschieden am 25.12.2026

1. Alle Punkte kommen zusammen, keine Zwischenversion mit bloßer Warnung.
2. Die Nummer der ursprünglichen Rechnung ist bei Storno und Korrektur Pflicht. Die
   Rechtsprüfung bestätigt das.

## Quellen

- BMF-Schreiben vom 15.10.2026, III C 5 - S 7287-a/00019/021/017, Rn. 3, 4, 20 und 21,
  gelesen in der [Kopie des ZDH](https://www.zdh.de/fileadmin/Oeffentlich/Steuern_und_Finanzen/Themen/E-Rechnung/20261015_BMF-Schreiben_E-Rechnung_final.pdf)
- [BMF-Schreiben vom 15.10.2024](https://lstn.niedersachsen.de/download/214737),
  Rn. 47 bis 51, 63 und 64
- [§ 14](https://www.gesetze-im-internet.de/ustg_1980/__14.html),
  [§ 14c](https://www.gesetze-im-internet.de/ustg_1980/__14c.html) und
  [§ 27 UStG](https://www.gesetze-im-internet.de/ustg_1980/__27.html),
  [§ 31 UStDV](https://www.gesetze-im-internet.de/ustdv_1980/__31.html)
- UStAE bei NWB: Abschnitte [14.8](https://datenbank.nwb.de/Dokument/378652_14___8/),
  [14.11](https://datenbank.nwb.de/Dokument/378652_14___11/) und
  [14c.1](https://datenbank.nwb.de/Dokument/378652_14c___1/)
- [Zuordnungstabelle von KoSIT und FeRD](https://xeinkauf.de/xrechnung/ustg), Stand
  25.07.2025, vom BMF empfohlen
- [FAQ der Bundesverwaltung zur E-Rechnung](https://e-rechnung-bund.de/faq/)
