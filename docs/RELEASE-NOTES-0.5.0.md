# BorstWerk E-Rechnung 0.5.0 – Release Notes

Mit Version 0.5.0 lassen sich auch Stornos, Gutschriften und Schlussrechnungen mit
Anzahlung als E-Rechnung ausgeben, als ZUGFeRD und als XRechnung.

## Neu gegenüber 0.4.1

- **Art der Rechnung**
  - Schritt 2 bietet Rechnung, Storno oder Teilkorrektur, korrigierte Rechnung und
    Gutschrift an den Kunden an
  - bei Storno und Korrektur gehört die Nummer der alten Rechnung dazu
  - Schritt 3 sagt in Worten, wer zahlt, etwa „Der Kunde bekommt 238,00 EUR zurück.“

- **Anzahlungen in der Schlussrechnung**
  - bereits erhaltene Anzahlungen werden vom Rechnungsbetrag abgezogen
  - Netto, Steuer und Brutto jeder Anzahlung stehen als Text in der E-Rechnung

- **Erkennung aus der PDF**
  - Storno, Gutschrift, Nummer und Datum der alten Rechnung, Minusbeträge und
    Anzahlungen werden gelesen
  - passen Überschrift und Beträge nicht zusammen, wählen Sie die Art selbst; vorher
    geht es nicht weiter

- **Kleinere Verbesserungen**
  - ein Klick auf „Deutschland“ trägt das Land des Käufers ein
  - Vorleseprogramme erhalten in Auswahllisten den angezeigten Text

**Wichtig bei älteren Versionen:** Bis 0.4.1 wurde aus einer Gutschrift eine gewöhnliche
Rechnung, also eine Forderung statt einer Erstattung. Haben Sie eine Gutschrift so
ausgegeben, prüfen Sie sie bitte.

## Grenzen

- Ein Storno kann nur eine alte Rechnung nennen.
- Das Gutschriftverfahren, bei dem der Kunde die Abrechnung schreibt, wird nicht
  unterstützt.
- Sicherheitseinbehalt und Aufmaß bei Baurechnungen werden nicht abgebildet.
- Geprüft wurde mit nachgebauten Belegen. Wird Ihr Storno oder Ihre Schlussrechnung
  nicht richtig gelesen, hilft eine Meldung über „Problem melden“.
- Ob die Rechnung steuerlich stimmt, prüft die Anwendung nicht.

Alle übrigen Grenzen aus 0.4.1 gelten weiter: kein OCR und kein automatischer
E-Mail-Versand. Die Original-PDF wird nur gelesen und nie verändert. Einzelheiten
stehen in
[`KNOWN-LIMITATIONS.md`](https://github.com/Borstwerk/E-Rechnung/blob/main/docs/KNOWN-LIMITATIONS.md).

## Installation

- **`BorstWerk-E-Rechnung-Setup.msi`** – empfohlen. Aktualisiert eine
  vorhandene Version; Firmendaten und Einstellungen bleiben erhalten.
- **`BorstWerk-E-Rechnung-portable-win-x64.zip`** – ohne Installation verwendbar.
- **`SHA256SUMS.txt`** – Prüfsummen der beiden Dateien.

Für Windows 10 und Windows 11 (64 Bit). .NET oder Java müssen nicht installiert
sein. Die Anwendung ist nicht mit einem Code-Signing-Zertifikat signiert.
Windows kann deshalb beim Download oder ersten Start auf einen unbekannten
Herausgeber hinweisen.
