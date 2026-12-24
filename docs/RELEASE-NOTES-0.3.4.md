# BorstWerk E-Rechnung 0.3.4 – Release Notes

Version 0.3.4 liest Rechnungen mit Rabatt, Gruppen und mehreren Seiten. Dazu
kommen Felder für Bestellnummer und Kundenreferenz.

## Neu gegenüber 0.3.3

- **Rabatt je Position**
  - wird aus Spalten wie „Rabatt“, „Rabatt %“ oder „Nachlass“ gelesen, in Prozent
    oder Euro
  - lässt sich in der neuen Spalte „Rabatt €“ auch von Hand eintragen
  - steht als eigene Angabe in der E-Rechnung; der Einzelpreis bleibt wie in der
    PDF

- **Gruppen und Zwischensummen**
  - Überschriften und Zwischensummen stören nicht mehr, wenn jede Zwischensumme
    zu den Positionen ihrer Gruppe passt

- **Tabellen über mehrere Seiten**
  - werden gelesen, wenn jede Seite den Tabellenkopf an derselben Stelle
    wiederholt
  - ein Übertrag muss zur bisherigen Summe passen

- **Bestellnummer und Kundenreferenz**
  - zwei freiwillige Felder in Schritt 2; beide stehen in der E-Rechnung
  - eine eindeutig beschriftete Bestellnummer wird aus der PDF übernommen

## Behoben

- Wörter, die in der PDF nur leicht versetzt stehen, landen nicht mehr in
  getrennten Zeilen. Dadurch gingen Einheiten und Spaltentitel verloren.

## Grenzen

- Die neue Erkennung ist mit selbst erstellten Word-Rechnungen und öffentlichen
  Mustern geprüft, nicht mit Rechnungen aus jedem Programm. Bitte vergleichen Sie
  die übernommenen Positionen mit Ihrer Rechnung.
- Passt eine Zwischensumme, ein Übertrag oder ein Rabatt nicht zu den Positionen,
  wird die ganze Tabelle nicht übernommen. Sie ist dann von Hand zu erfassen.
- Ein Rabatt auf die ganze Rechnung und Tabellenköpfe über zwei Zeilen werden
  nicht unterstützt.
- Die Kundenreferenz wird nicht aus der PDF gelesen.

Alle übrigen Grenzen aus 0.3.3 gelten weiter: kein OCR, keine Erzeugung von
XRechnung, kein automatischer E-Mail-Versand. Die Original-PDF wird nur gelesen
und nie verändert. Einzelheiten stehen in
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
