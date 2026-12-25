# BorstWerk E-Rechnung 0.3.5 – Release Notes

Version 0.3.5 übernimmt Rabatt und Versandkosten auf die ganze Rechnung. Dazu
kommt ein Knopf, der die Seite der neuesten Version öffnet.

## Neu gegenüber 0.3.4

- **Rabatt und Versandkosten aus der PDF**
  - gelesen werden eindeutig benannte Zeilen zwischen Positionen und
    Nettosumme: Rabatt, Nachlass, Versand, Porto, Fracht und Verpackung
  - übernommen wird nur, wenn die Rechnung auf den Cent aufgeht
  - bisher gingen bei solchen Rechnungen auch die Positionen verloren

- **Rabatt und Versandkosten von Hand**
  - zwei neue Knöpfe unter den Positionen in Schritt 2
  - die Summen und der Vergleich in Schritt 3 zeigen beides an
  - in der E-Rechnung steht jeder Betrag mit seinem Grund

- **Nach neuer Version sehen**
  - der Knopf unter „Über …“ öffnet die Downloadseite im Browser
  - die Anwendung selbst baut weiterhin keine Verbindung ins Internet auf

## Grenzen

- Die neue Erkennung ist mit selbst erstellten Word-Rechnungen geprüft, nicht mit
  Rechnungen aus jedem Programm. Bitte vergleichen Sie die übernommenen Werte mit
  Ihrer Rechnung.
- Enthält eine Rechnung mehrere Steuersätze, werden Rabatt und Versand nicht
  automatisch übernommen. Tragen Sie sie je Steuersatz von Hand ein.
- Skonto, Anzahlungen und Abzüge nach der Steuer gelten nicht als Rabatt.
- Tabellenköpfe über zwei Zeilen werden nicht unterstützt.

Alle übrigen Grenzen aus 0.3.4 gelten weiter: kein OCR, keine Erzeugung von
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
