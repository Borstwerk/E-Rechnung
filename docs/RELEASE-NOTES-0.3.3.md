# BorstWerk E-Rechnung 0.3.3 – Release Notes

Version 0.3.3 liest Rechnungen aus mehr Programmen und übernimmt erstmals auch
die Positionen von Kleinunternehmern. Außerdem behebt sie einen Fehler beim
Wechsel der PDF.

## Neu gegenüber 0.3.2

- **Mehr Tabellen werden erkannt**
  - weitere Beschriftungen, zum Beispiel „Artikelbezeichnung“, „Stundensatz“,
    „Einzelpreis (EUR)“, „Summe“ oder „Endsumme“
  - eine Artikelnummer darf auch zwischen Einheit und Bezeichnung stehen
  - lange Positionstexte dürfen bis zur nächsten Spalte reichen

- **Positionen von Kleinunternehmern**
  - steht § 19 UStG ausdrücklich in der Rechnung, werden die Positionen
    steuerbefreit übernommen, und die Begründung ist vorbelegt
  - Schritt 2 bittet Sie, das zu prüfen
  - ein fehlender Steuersatz allein genügt nicht

- **Weitere Angaben aus dem Rechnungskopf**
  - „Beleg-Nr.“, „Leistungsmonat: Dezember 2026“ und der Satz „Das
    Rechnungsdatum entspricht dem Leistungsdatum“

## Behoben

- **Andere PDF gewählt, alte Angaben im Formular.** Wer aus Schritt 2 zurückging
  und eine andere PDF wählte, sah weiter die Angaben der ersten. Jetzt wird das
  Formular für die neue PDF neu ausgefüllt. Von Hand eingetragene Werte zur
  vorigen PDF werden dabei verworfen.
- **Skonto.** Ein Betrag nach Abzug von Skonto in derselben Zeile gilt nicht mehr
  als Zahlbetrag.
- Schritt 2 beginnt bei einer neuen PDF wieder oben.

## Gut zu wissen

Haben Sie mit einer früheren Version nach dem Zurückgehen eine andere PDF
gewählt, ohne „Neue Rechnung“ zu benutzen, vergleichen Sie bitte die Angaben der
E-Rechnung mit der sichtbaren Rechnung.

## Grenzen

- Ob die Kleinunternehmerregelung zutrifft, prüft die Anwendung nicht.
- Tabellen mit Rabattspalte, Zwischensummen oder einem Kopf über zwei Zeilen
  werden nicht übernommen. Sie sind von Hand zu erfassen.
- Bei anderen Steuerbefreiungen sind Positionen und Begründung weiterhin von Hand
  zu erfassen.

Alle übrigen Grenzen aus 0.3.2 gelten weiter: kein OCR, keine über Seiten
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
