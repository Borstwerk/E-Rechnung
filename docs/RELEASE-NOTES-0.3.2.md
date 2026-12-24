# BorstWerk E-Rechnung 0.3.2 – Release Notes

Version 0.3.2 erzeugt jetzt auch Rechnungen ohne Umsatzsteuer, zum Beispiel für
Kleinunternehmer. Außerdem behebt sie einen Fehler bei „m²“ und „m³“ und erkennt
mehr Mengeneinheiten.

## Neu gegenüber 0.3.1

- **Rechnungen ohne Umsatzsteuer**
  - für Kleinunternehmer (§ 19 UStG), steuerbefreite Leistungen, Reverse Charge
    und Ausfuhrlieferungen
  - in Schritt 2 erscheint dazu ein Feld für die Begründung, die in der
    E-Rechnung stehen muss; Schritt 3 zeigt sie noch einmal an
  - bei Reverse Charge und Ausfuhr ist ein Text vorbelegt, für Kleinunternehmer
    gibt es einen Vorschlag; alle Texte lassen sich ändern
  - bisher standen diese Steuerkategorien zur Auswahl, das Feld fehlte aber, und
    die Rechnung ließ sich nicht erzeugen

- **„m²“ und „m³“ werden richtig gelesen**
  - bisher wurde daraus „Meter“, wenn die Einheit in einer eigenen Spalte stand

- **Mehr Mengeneinheiten**
  - neu erkannt werden Minute, Tag, Woche, Monat, Kilometer, Quadratmeter,
    Kubikmeter, Liter, Tonne und Pauschale
  - bisher musste eine Tabelle mit einer dieser Einheiten von Hand erfasst werden

## Gut zu wissen

Haben Sie mit einer früheren Version eine Rechnung mit „m²“ oder „m³“ erzeugt,
sehen Sie sich bitte die Einheit der Positionen an. Das geht mit dem Programm,
mit dem Sie E-Rechnungen anzeigen. Beträge und Summen waren nicht betroffen.

„Innergemeinschaftliche Lieferung“ und „nicht steuerbar“ stehen nicht mehr zur
Auswahl. Beide führten bisher nie zu einer fertigen Rechnung.

## Grenzen

- Ob eine Steuerbefreiung zutrifft, prüft die Anwendung nicht.
- Positionen ohne 7 % oder 19 % Umsatzsteuer werden nicht aus der PDF gelesen.
  Sie sind von Hand zu erfassen.
- Ragt eine lange Einheit wie „Pauschale“ über eine schmale Spalte hinaus, wird
  die Tabelle nicht übernommen.

Alle übrigen Grenzen aus 0.3.1 gelten weiter: kein OCR, keine über Seiten
fortgesetzten Positionstabellen, keine Erzeugung von XRechnung, kein
automatischer E-Mail-Versand. Die Original-PDF wird nur gelesen und nie
verändert. Einzelheiten stehen in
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
