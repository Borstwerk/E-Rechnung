# BorstWerk E-Rechnung – Anforderungen Version 0.5.0

**Entwurf vom 25.12.2026, noch nicht freigegeben.** Es gibt noch keinen Code.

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

**Rechtlicher Rahmen:**

- Wer 2026 mehr als 800.000 € umgesetzt hat, muss für Leistungen ab dem 1.1.2027 im
  Inland an andere Unternehmen E-Rechnungen ausstellen (BMF 15.10.2024, Rn. 63 und
  64; DIHK 16.12.2026).
- Die Berichtigung einer E-Rechnung muss selbst eine E-Rechnung mit der passenden
  Rechnungsart sein (BMF 15.10.2024, Rn. 49).
- In einer Schlussrechnung dürfen Anzahlungen bis zum 30.6.2030 als Summe im Feld
  „gezahlter Betrag“ (BT-113) stehen. Die Einzelheiten samt Steuer gehören in den
  Freitext (BT-22). Das regelt laut Haufe (22.12.2026) und ETL das BMF-Schreiben vom
  15.10.2026. **Das Original war nicht abrufbar und wird vor dem Bau gelesen.**

## ER-050-TYP-01 – Storno, Korrektur und Gutschrift

1. Schritt 2 bekommt die Auswahl „Art der Rechnung“:

   | Auswahl | Code | Beträge |
   |---|---|---|
   | Rechnung (vorausgewählt) | 380 | wie bisher |
   | Storno oder Rechnungskorrektur | 384 | Minus bedeutet Erstattung |
   | Gutschrift an den Kunden | 381 | Plus bedeutet Erstattung |

   Abschlags- und Schlussrechnungen bleiben „Rechnung“.
2. Bei Storno und Gutschrift erscheinen zwei Felder: Nummer und Datum der
   ursprünglichen Rechnung (BT-25, BT-26). Beim Storno ist die Nummer Pflicht, bei
   der Gutschrift gibt es ohne sie einen Hinweis.
3. Minus steht nur an der Menge, nie am Einzelpreis. Eine Gutschrift mit
   Minusbeträgen wird angehalten, weil sich beides aufheben würde.
4. Schritt 3 sagt in Worten, wer zahlt: „Der Kunde zahlt 238,00 €“ oder „Der Kunde
   bekommt 238,00 € zurück“.
5. Prüfbericht, Prüffenster und E-Mail-Entwurf nennen die Art der Rechnung.
6. „Neue Rechnung“ und eine andere PDF stellen auf „Rechnung“ zurück.
7. Gilt für ZUGFeRD und XRechnung.

**Nicht gemeint** ist die Gutschrift im Sinne des Umsatzsteuerrechts, bei der der
Kunde die Abrechnung schreibt (389). Die Auswahl erklärt das in einem Satz.

## ER-050-PAY-01 – Anzahlungen in der Schlussrechnung

1. Unter den Summen lassen sich Anzahlungen eintragen: Rechnungsnummer, Datum,
   Nettobetrag, Steuersatz. Steuer und Bruttobetrag rechnet die Anwendung aus; die
   Steuer lässt sich an die gedruckte Rechnung anpassen.
2. Die Bruttosumme steht als gezahlter Betrag in der Datei, der Zahlbetrag ist der
   Rest.
3. Jede Anzahlung steht mit Nummer, Datum, Netto, Steuer und Brutto im Freitext der
   E-Rechnung. Der Anwender sieht den Text vorher.
4. Summe und Zahlbetrag erscheinen in Schritt 2, Schritt 3 und im Prüfbericht.
5. Sind die Anzahlungen höher als die Rechnung, gibt es wie bisher eine Warnung.
6. Schritt 2 weist darauf hin, dass nur bereits **gezahlte** und mit Steuer
   abgerechnete Beträge hierher gehören.

**Restrechnung:** Wer nur den offenen Rest berechnet, braucht nichts davon und trägt
sie wie heute als gewöhnliche Rechnung ein.

## ER-050-DET-01 – Beides aus der PDF erkennen

1. Die Art wird nur aus einer Überschrift oder Nummernbeschriftung gelesen, etwa
   „Stornorechnung“, „Rechnungskorrektur“, „Gutschrift Nr.“. Ein Satz im Fließtext
   wie „Gutschrift auf Ihr Konto“ zählt nicht.
2. Eine erkannte Art wird mit „bitte prüfen“ vorausgewählt:

   | Überschrift | Beträge | Vorschlag |
   |---|---|---|
   | Storno oder Korrektur | Minus | Storno |
   | Gutschrift | Plus | Gutschrift |
   | alles andere, etwa Storno mit Plusbeträgen | | kein Vorschlag, der Anwender muss wählen |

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

Es gelten die Regeln von ER-041-REL-01. Die Veröffentlichung braucht eine eigene
Freigabe.

## Plan (Gate 2)

Jeder Punkt wird ein eigener Commit, rote Tests und Negativfälle zuerst.

1. **BMF-Schreiben vom 15.10.2026** im Original lesen. Weicht es von PAY-01 ab, wird
   zuerst dieser Entwurf angepasst und neu vorgelegt.
2. **TYP-01:** `InvoiceDraft.TypeCode` gibt es schon, nur keine Auswahl. Neu sind
   der Verweis im Modell, `InvoiceReferencedDocument` im `CiiInvoiceWriter`, die
   Regeln und das Auslesen im `CiiInvoiceReader`.
3. **PAY-01:** `PaidAmount` wird schon gerechnet und geschrieben, hat aber kein
   Feld. Der Betrag entsteht künftig aus der Liste der Anzahlungen.
4. **DET-01:** Eigene Detektoren für Art, Verweis und Anzahlungen. Der
   `PositionDetector` bekommt nur die Freigabe für Minusbeträge.
5. **BUY-01**, danach Gesamtprüfung und Dokumente.

**Machbarkeit:** Von Hand angepasste Dateien für Storno mit Minusbeträgen,
Gutschrift und Anzahlung nehmen der KoSIT-Validator und Mustang ohne Befund an. Ohne
Verweis meldet KoSIT beim Storno die Warnung BR-DE-26.

**Nachweis:** Durchstiche von der PDF zur gültigen Datei für jede Art in beiden
Formaten, Messung aller bisherigen Beispielrechnungen, Brechproben, laufende
Anwendung. Dateien gewöhnlicher Rechnungen bleiben bytegleich.

**Diff-Grenze:** Rechnungsmodell und Entwurf, Prüfregeln, XML schreiben und lesen,
Erkennung, Schritt 2 und 3, Berichte, Tests, Dokumente. Keine neue Abhängigkeit.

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
- mehrere ursprüngliche Rechnungen in einem Storno
- Gutschriftverfahren (389)
- Skonto in maschinenlesbarer Form, weitere Anlagen in der E-Rechnung
- mehrere PDFs in einem Durchgang
- XRechnung 4.0; die endgültige Fassung wird im Frühjahr 2027 erwartet

## Zu entscheiden

1. **Alles zusammen oder zuerst nur eine Warnung?** Vorschlag: alles zusammen. Die
   Warnung allein wäre schneller fertig, der Anwender käme damit aber nicht zu einer
   richtigen Datei.
2. **Muss die Nummer der ursprünglichen Rechnung beim Storno Pflicht sein?**
   Vorschlag: ja. Das amtliche Portal verlangt sie, der KoSIT-Validator warnt nur.

## Quellen

- [BMF-Schreiben vom 15.10.2024](https://lstn.niedersachsen.de/download/214737),
  Rn. 47 bis 51, 63 und 64
- [FAQ der Bundesverwaltung zur E-Rechnung](https://e-rechnung-bund.de/faq/),
  Gutschriften, Korrekturen und gezahlte Beträge
- DIHK, „E-Rechnung: 2027 endet für größere Betriebe die allgemeine
  Übergangsfrist“, 16.12.2026 (dihk.de)
- [Haufe zu Schlussrechnungen](https://www.haufe.de/steuern/steuerwissen-tipps/schlussrechnung-und-e-rechnung-korrekt-erstellen_170_705676.html)
  und [ETL zu besonderen Rechnungsfällen](https://www.etl.de/e-rechnung/besondere-rechnungsfaelle/)
