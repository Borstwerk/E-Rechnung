# BorstWerk E-Rechnung 0.7.1 – Release Notes

Rechnungen ohne Umsatzsteuer machen ab dieser Version weniger Arbeit: Die Positionen werden jetzt auch
bei 0 % Steuer aus der PDF gelesen.

## Neu gegenüber 0.7.0

- **Positionen mit 0 % Steuer**
  - bei Reverse Charge, Ausfuhren und Lieferungen in andere EU-Staaten müssen Sie die Tabelle nicht
    mehr von Hand eintragen
  - nennt die Rechnung den Grund, zum Beispiel „Steuerschuldnerschaft des Leistungsempfängers“, wird
    die passende Steuerkategorie übernommen; bitte prüfen Sie, ob sie zutrifft
  - steht kein eindeutiger Grund da, wählen Sie die Steuerkategorie selbst. Einmal wählen genügt für
    alle erkannten Positionen mit 0 %, die noch offen sind

- **Mit der Tastatur durch Schritt 2**
  - die Tab-Taste geht jetzt durch die Tabellen und danach zum nächsten Knopf. Bisher übersprang sie
    die Tabellen oder sprang an den Anfang des Formulars

## Grenzen

- Die 0 % oder der Grund müssen ausdrücklich in der Rechnung stehen. „Umsatzsteuerfrei“ allein genügt
  nicht.
- Fremdsprachige Hinweise außer „Reverse Charge“ und andere Steuerbefreiungen erkennt die Anwendung
  nicht als Grund.
- Ob eine Rechnung steuerfrei ist, prüft die Anwendung nicht.
- Geprüft wurde mit nachgebauten Rechnungen. Wird Ihre nicht richtig gelesen, hilft eine
  Meldung über „Problem melden“.

Alle übrigen Grenzen aus 0.7.0 gelten weiter: kein OCR und kein automatischer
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
