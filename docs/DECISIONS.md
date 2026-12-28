# BorstWerk E-Rechnung – Architektur- und Produktentscheidungen

Diese Datei hält neue, nicht offensichtliche oder langfristig wichtige Entscheidungen fest, deren Begründung auch in späteren Entwicklungszyklen erhalten bleiben soll.

Sie ersetzt weder [`ARCHITECTURE.md`](ARCHITECTURE.md) noch die Versionsanforderungen. Bereits vorhandene Begründungen werden nicht rückwirkend aus anderen Dokumenten hierher kopiert. Die bestehende Architektur- und Testdokumentation bleibt für bereits getroffene Entscheidungen maßgeblich.

Ein neuer Eintrag ist vor allem dann sinnvoll, wenn ein späterer Entwickler berechtigterweise fragen könnte:

> Warum wurde das nicht einfacher beziehungsweise anders gelöst?

Nicht jede Implementierungsentscheidung benötigt einen eigenen Eintrag.

## Verwendung

Neue Einträge erhalten eine fortlaufende ID:

```text
DEC-001
DEC-002
...
```

Wenn eine Entscheidung zu einer konkreten Versionsanforderung gehört, wird deren Requirement-ID zusätzlich genannt.

## Vorlage

```markdown
## DEC-001 – Titel

**Status:** gültig
**Bezug:** ER-020-XXX-00

### Kontext

Welches Problem oder welche Wahl bestand?

### Entscheidung

Was wurde entschieden?

### Grund

Warum wurde diese Variante gewählt?

### Konsequenzen

Welche Folgen hat die Entscheidung für spätere Änderungen?
```

## Entscheidungen ab Version 0.2.0

## DEC-001 – Fester ProductCode je veröffentlichter Fassung

**Status:** gültig

**Bezug:** ER-020-INS-01

### Kontext

WiX erzeugt ohne explizite Angabe bei jedem Bau einen neuen ProductCode. Zwei
MSI-Pakete mit derselben ProductVersion, aber verschiedenen ProductCodes gelten
für Windows Installer als verschiedene Produkte. Die Major-Upgrade-Regel
erfasst gleiche Versionen bewusst nicht; dadurch konnte Version 0.1.0 aus zwei
verschiedenen Builds mehrfach installiert werden.

### Entscheidung

Jede veröffentlichte dreiteilige Produktversion erhält genau einen festen
ProductCode. Alle Builds derselben Fassung verwenden diesen Code. Mit einer
neuen Produktversion wird einmalig ein neuer ProductCode vergeben. Der
UpgradeCode bleibt dagegen über alle Fassungen stabil.

Die festgelegten Zuordnungen lauten:

- 0.1.0 → `{723D8A8E-CB3D-4EC0-81D2-3821A56BE91D}`
- 0.2.0 → `{F69B7118-58E7-4BB9-B4FF-411056AA3776}`
- 0.3.0 → `{62DB778C-7E3A-4241-AFF3-6DB002BD29F4}` (ER-030-VER-01)
- 0.3.1 → `{F838E5E4-4298-4D17-8F0D-E6692AE4C7ED}` (ER-031-REL-01)
- 0.3.2 → `{FB65586A-44BE-4B91-BCCD-5E96AC9AEEDB}` (ER-032-REL-01)
- 0.3.3 → `{A4AADCA5-E160-4B56-BEEE-C7F8E3E78646}` (ER-033-REL-01)
- 0.3.4 → `{D805124C-7BC4-4E2A-87FE-0F029B61C53A}` (ER-034-REL-01)
- 0.3.5 → `{F597E01C-0E37-457B-B679-08EF9169AF76}` (ER-035-REL-01)
- 0.4.0 → `{838ADBB1-927C-4E0E-A31D-A140DCAE5F3E}` (ER-040-REL-01)
- 0.4.1 → `{B8EAF354-20CA-4CA0-8EC1-ACEDFF3AF80E}` (ER-041-REL-01)
- 0.5.0 → `{E3DC1FA5-5949-4E4B-A5ED-4C35768E44F3}` (ER-050-REL-01)
- 0.6.0 → `{7CB07BD9-1D78-4B88-B632-5692C59EC39E}` (ER-060-REL-01)
- 0.7.0 → `{B293E2A0-D997-4F81-A9C9-3D58218387AF}` (ER-070-REL-01)
- 0.7.1 → `{C3F09CE6-10BA-48EA-B8D4-36457D76FD6B}` (ER-071-REL-01)
- 0.7.2 → `{3F5AF087-441B-43C5-AE05-4DB0DF729448}` (ER-072-REL-01)

`AllowSameVersionUpgrades` bleibt ausgeschaltet. Dieselbe Fassung wird über den
festen ProductCode als dasselbe Produkt erkannt und gelangt in den normalen
Windows-Installer-Wartungsmodus.

Der Dual-Purpose-Scope bleibt für 0.2.0 bestehen. Ein Wechsel auf ausschließlich
per-user würde bereits per-machine installierte 0.1.0-Fassungen ohne regulären
kontextgleichen Upgradepfad zurücklassen.

### Grund

Die Lösung beseitigt die zweite Produktidentität an ihrer Ursache und nutzt den
nativen MSI-Upgrademechanismus. Sie braucht weder Custom Actions noch eine Suche
nach alten Programmdateien oder Deinstallationsprogrammen.

### Konsequenzen

- ProductCode und dreiteilige Produktversion müssen bei einer neuen Fassung
  gemeinsam geändert werden.
- Ein erneuter Build derselben Fassung darf den ProductCode nicht ändern.
- Per-user- und per-machine-Upgrades müssen getrennt im jeweils gleichen
  Installationskontext geprüft werden; Windows Installer wechselt den Kontext
  bei einem Major Upgrade nicht.
- Eine automatisierte Prüfung liest ProductCode, UpgradeCode, ProductVersion
  und Upgrade-Tabelle aus dem tatsächlich gebauten MSI.

## DEC-002 – Eine aktive Produktversionsquelle

**Status:** gültig

**Bezug:** ER-020-VER-01

### Kontext

Die .NET-Projekte bezogen ihre Version bereits aus `VersionPrefix` in
`Directory.Build.props`. Der Windows-Job der CI übergab dem Installer jedoch
zusätzlich eine fest eingetragene ProductVersion. Bei einer Versionsänderung
konnten Anwendung und MSI dadurch auseinanderlaufen.

### Entscheidung

`VersionPrefix` in `Directory.Build.props` ist die einzige aktive
Produktversionsquelle. Die .NET-Projekte verwenden die Standardableitungen des
SDK für Version, AssemblyVersion, FileVersion und InformationalVersion. WiX
erhält die MSI-ProductVersion unmittelbar aus `VersionPrefix`; lokale und
CI-Buildaufrufe setzen keine eigene ProductVersion.

Die ProductCode-Zuordnungen sind davon getrennte historische
Installeridentitäten: `VersionPrefix` wählt genau einen festen Code aus. Fehlt
eine Zuordnung, bricht der Installerbau verständlich vor WiX ab.

### Grund

Ein Releasewechsel ändert damit nur eine aktive Versionsangabe. Anwendung,
Installer und Buildwege können nicht durch mehrere gepflegte Versionswerte
auseinanderlaufen. Die SDK-Bordmittel reichen aus; ein eigenes
Versionsframework oder eine neue Abhängigkeit ist nicht nötig.

### Konsequenzen

- Für eine neue veröffentlichte dreiteilige Version wird vor der Umschaltung
  einmalig ein neuer ProductCode hinterlegt.
- Unbekannte Produktversionen können kein installierbares Paket erzeugen.
- Die InformationalVersion darf den Commit-Hash als Buildmetadatum tragen; die
  sichtbare Über-Anzeige zeigt den Versionsanteil vor dem Pluszeichen.
- Eine automatisierte Prüfung vergleicht die gebaute Anwendung und das MSI mit
  demselben `VersionPrefix`.

## DEC-003 – Technische Hauptquelle für Drittanbieterhinweise

**Status:** gültig

**Bezug:** ER-020-LIC-01

### Kontext

Die technische Dokumentation, die mit der portablen Fassung ausgelieferte
Markdown-Datei und die RTF-Anzeige des Installers wurden unabhängig gepflegt.
Dadurch nannten die Anwenderdarstellungen entfernte Pakete und ließen direkte,
transitive sowie native Laufzeitbestandteile aus. Eine vollständig generierte
Lizenzdatenbank wäre für das kleine Projekt unverhältnismäßig und könnte eine
fachliche Lizenzprüfung ohnehin nicht ersetzen.

### Entscheidung

`docs/THIRD-PARTY-NOTICES.md` ist die fachlich-technische Hauptquelle. Sie
ordnet direkte Pakete, transitive und native Laufzeitbestandteile,
self-contained Runtimepacks, Entwicklungswerkzeuge sowie externe Prüfwerkzeuge
getrennt zu und nennt die geprüften Primärquellen.

`installer/Drittanbieterhinweise/README.md` und
`installer/EInvoiceSender.Setup/Lizenzhinweise.rtf` bleiben handgeschriebene,
zielgruppengerechte Anwenderdarstellungen. Sie enthalten keine unnötig
duplizierten Paketfassungen. Quelltext- und Artefaktprüfungen gleichen ihre
Pflichtangaben mit der Hauptquelle und dem tatsächlichen `deps.json` ab.

Vollständige Lizenz- und Notice-Texte werden unverändert unter
`installer/Drittanbieterhinweise/Lizenzen` abgelegt. Das MSI bezieht Übersicht
und Texte unmittelbar aus diesem Verzeichnis; der gemeinsame Releasebau
kopiert dieselben Dateien in die portable Fassung. Die RTF bleibt eine kurze
Zusammenfassung und wird nicht als vollständiger Lizenztext bezeichnet.

### Grund

Diese Aufteilung hält fachliche Zuordnung, tatsächlich ausgelieferte Dateien
und lesbare Anwenderinformation auseinander, ohne eine Generatorarchitektur
einzuführen. Gleichzeitig machen die Prüfungen jede neue oder entfernte
Runtimeabhängigkeit sichtbar, bevor ein Artefakt freigegeben wird.

### Konsequenzen

- Änderungen produktiver Pakete erfordern eine bewusste Aktualisierung der
  technischen Hauptquelle.
- Änderungen transitiver Pakete werden spätestens am frischen Publish rot.
- Lizenzangaben werden an Paketdateien oder Primärquellen geprüft und nicht aus
  Paketnamen abgeleitet.
- Das MSI muss `Drittanbieterhinweise.md` und die vorgesehenen Lizenztexte als
  installierte Dateien enthalten.
- Der gemeinsame lokale/CI-Releaseweg kopiert dieselben Quellen in die
  portable Fassung und prüft deren vollständigen Inhalt.

## DEC-004 – Ein maßgeblicher Releasepaketierungsweg

**Status:** gültig

**Bezug:** ER-020-REL-01

### Kontext

Der örtliche Installerbau und die Windows-CI formulierten Publish,
Drittanbieterhinweise, ZIP, Releaseordner und Prüfsummen getrennt. Der lokale
Weg ließ die Hinweise im portablen ZIP aus und übernahm vorhandene Dateien aus
`artifacts/release` in die Prüfsummendatei.

### Entscheidung

`build/Build-Release.ps1` ist der einzige maßgebliche Paketierungsweg für
lokale Releasebauten und GitHub Actions. `Build-Installer.ps1` bleibt auf
Installerbau und die bestehende MSI-/Publish-Prüfung begrenzt. Checkout,
Werkzeuge, Tests und Artifact-Upload bleiben Aufgaben der CI.

Der Releaseweg entfernt einen vorhandenen finalen Releasebestand, arbeitet
anschließend in einem separaten Staging und veröffentlicht diesen erst nach
vollständiger ZIP-, Dateisatz- und Prüfsummenprüfung. Kann kein sauberer
Ausgangszustand hergestellt werden oder schlägt ein Schritt fehl, wird kein
fertiger Releasebestand gemeldet.

Der reguläre Satz besteht genau aus MSI, portabler ZIP und
`SHA256SUMS.txt`. Die portable Fassung behält Dateien direkt an ihrer
ZIP-Wurzel und übernimmt Übersicht und Lizenzordner aus den durch DEC-003
festgelegten Quellen. Die Prüfsummendatei nennt ausschließlich MSI und ZIP in
fester Reihenfolge und wird nach ihrer Erstellung erneut verifiziert.

### Grund

Ein gemeinsamer, kleiner Repositoryweg verhindert Drift zwischen lokalem und
CI-Bau. Staging und exakte Dateisätze verhindern, dass Altdateien oder
unvollständige Ergebnisse als Release erscheinen. Wiederverwendete
PowerShell-Funktionen erlauben Positiv- und Negativtests ohne ein zusätzliches
Buildframework.

### Konsequenzen

- Änderungen an ZIP-Inhalt, Artefaktnamen oder Prüfsummen erfolgen nur im
  gemeinsamen Releaseweg.
- Die CI darf keine parallele MSI-Auswahl, Lizenzkopie, ZIP- oder SHA-Logik
  enthalten.
- Reproduzierbarkeit bezeichnet gleiche Struktur, Quellen und Prüfungen;
  MSI-PackageCode, Zeitstempel und Binärhashes dürfen zwischen Bauten
  abweichen.
- Code Signing kann später vor ZIP und Prüfsummenerzeugung ergänzt werden,
  gehört aber nicht zu dieser Entscheidung.

## DEC-005 – Desktopverknüpfung als natives optionales MSI-Feature

**Status:** gültig

**Bezug:** ER-020-INS-02

### Kontext

Die Desktopverknüpfung war bereits ein eigenes WiX-Feature, stand aber auf
Installationslevel 2 und war im verwendeten `WixUI_InstallDir`-Dialogsatz
nicht sichtbar. Eine normale Installation wählte sie deshalb weder aus noch
bot sie verständlich an. Ein generischer Featurebaum wäre für die einzige
Anwenderoption unnötig technisch gewesen.

### Entscheidung

Das vorhandene Feature für die Desktopverknüpfung bleibt getrennt von der
`Hauptfunktion` und steht wie diese auf Level 1. Dadurch ist es auch bei einer
stillen Erstinstallation standardmäßig ausgewählt. Eine native MSI-Checkbox
„Desktop-Verknüpfung erstellen“ kann ausschließlich dieses Feature über die
Windows-Installer-ControlEvents `AddLocal` und `Remove` ab- oder anwählen.

Der zusätzliche Dialog ist Teil einer eigenen vollständigen, an
`WixUI_InstallDir` aus WiX 5.0.2 angelehnten UI-Sequenz. Er erscheint nur bei
`NOT Installed AND NOT WIX_UPGRADE_DETECTED`. Repair und Major Upgrade zeigen
die Option nicht erneut; dort bleibt der vorhandene beziehungsweise über
`MigrateFeatureStates` übernommene Featurezustand maßgeblich.

### Grund

Die Lösung bietet Nicht-IT-Anwendern genau die eine verständliche Auswahl,
ohne Bootstrapper, Custom Action oder Shortcutverwaltung in der Anwendung.
Der unabhängige Startmenüeintrag und die vorhandenen MSI-Komponenten bleiben
unverändert. Eine vollständige eigene Sequenz vermeidet konkurrierende
Publish-Ereignisse am eingebauten WiX-Dialogsatz.

### Konsequenzen

- Feature-, Component-, Shortcut- und Registry-Identitäten bleiben stabil.
- Änderungen an der WiX-Version erfordern einen Abgleich der eigenen Sequenz
  mit dem dann aktuellen `WixUI_InstallDir`-Ablauf.
- Ein Upgrade übernimmt den bisherigen Desktop-Featurezustand und erzwingt
  nicht den neuen Erstinstallationsdefault.
- Per-user- und per-machine-Verhalten der profilbezogenen Verknüpfungen bleibt
  unverändert.
- Quelltests und die Prüfung der gebauten MSI-Tabellen sichern Featurezustand,
  Dialogpfade und native ControlEvents ab.

## DEC-006 – Lokales Diagnoselog ohne Nutzdaten

**Status:** gültig

**Bezug:** ER-020-LOG-01

### Kontext

Die Anwendung verwendete bereits `Microsoft.Extensions.Logging` und
quellgenerierte Logevents, hatte aber keinen persistierenden Provider. Einige
dieser Ereignisse enthielten Rechnungsnummern, Dokumenthashes, Datei- oder
Werkzeugpfade. Eine unveränderte Dateipersistenz hätte damit genau die Daten
gesammelt, die das Diagnoselog ausschließen soll.

### Entscheidung

Ein kleiner eigener `ILoggerProvider` schreibt ausschließlich lokale
Sitzungslogs nach `%LOCALAPPDATA%\EInvoiceSender\Diagnose`. Eine zufällige
Session-ID gilt nur für den jeweiligen Programmlauf. Es gibt keine dauerhafte
Benutzer-, Rechner- oder Installationskennung und keine Netzwerkfunktion.

Vor der Provideraktivierung wurden alle bestehenden Logevents geprüft.
Nutzdaten werden nicht nachträglich geschwärzt, sondern gar nicht erst an den
Logger übergeben. Dateipfade und -namen werden weggelassen oder durch feste
technische Kategorien ersetzt. Persistierte Exceptions bestehen nur aus der
Typkette und höchstens 40 Methodennamen; Message, Data, Argumentwerte,
Quelldateien und Zeilennummern werden nicht gelesen.

Jeder Programmlauf erhält eine eigene UTF-8-Datei. Eine Datei ist auf ein MiB
begrenzt, zehn abgeschlossene Dateien werden aufbewahrt. Aktive oder gesperrte
Dateien werden bei der Rotation übersprungen. Jeder Initialisierungs-, Schreib-,
Rotations- oder Dispose-Fehler schaltet höchstens das Logging ab und läuft nie
in den Anwendungspfad zurück.

### Grund

Die bestehende Logging-Abstraktion genügt; eine weitere Bibliothek und deren
Lizenz-/Runtimepflege wären für Dateiausgabe und einfache Rotation unnötig.
Sitzungsdateien trennen einzelne Fehlerläufe verständlich. Harte Mengen- und
Größengrenzen verhindern unbegrenztes Wachstum. Datenminimierung an der Quelle
ist belastbarer als eine unvollständige Liste regulärer Ausdrücke.

### Konsequenzen

- Neue Logevents dürfen nur kontrollierte technische Werte erhalten.
- Exceptionobjekte werden ausschließlich vom sicheren Formatter des Providers
  ausgewertet.
- Der vollständige Privacy-Test durchsucht tatsächlich erzeugte Logs nach
  markanten Rechnungs-, Kunden-, Bank-, Mail-, PDF-, XML- und Pfadwerten.
- „Diagnoseordner öffnen“ zeigt nur den zentral berechneten lokalen Ordner; es
  gibt keinen Upload, Versand oder Freigabemechanismus.
- Die Anwendung bleibt bei jedem Fehler des Loggings uneingeschränkt nutzbar.

## DEC-007 – Unternehmensvorlage nur aus ausdrücklich bestätigten Angaben

**Status:** gültig

**Bezug:** ER-020-SET-01, ER-020-DET-01

### Kontext

Ohne gespeicherte Firmenvorlage kann die Anwendung einen Rechnungsteller aus
einer typischen Rechnung konservativ erkennen, wenn feste Mindestkombinationen,
räumlicher Ausschluss der Käufer-/Lieferblöcke und Eindeutigkeit zusammenkommen.
Der aktuelle Formularinhalt kann zugleich beliebige erkannte Verkäufer-, Bank-,
Käufer- und Rechnungsdaten enthalten und darf deshalb trotzdem niemals pauschal
zur Unternehmensvorlage werden.

### Entscheidung

Eine ausdrückliche Aktion „Als eigene Unternehmensdaten speichern“ plant die
Speicherung über eine feste Allowlist aus Verkäufer- und Bankfeldern. Neu
übernommen werden Felder mit Herkunft `Manual` sowie unveränderte Werte aus dem
konkreten aktuellen `DetectedOwnCompanyProposal`. Dieses Proposal enthält nur
den eindeutig zusammengehörigen Seller und nachgelagert eine eindeutige
Bankverbindung samt Wert, Confidence und Evidenz. Es ist die kontrollierte
Brücke, keine neue `FieldOrigin`-Stufe. Das sichtbare Programmstandardland `DE`
bleibt die einzige Ausnahme außerhalb dieser beiden Quellen, solange es nicht
aus einer PDF-Erkennung stammt. Käufer- und Rechnungsfelder kommen in der
Allowlist nicht vor.

Der Klick auf „Als meine Unternehmensdaten speichern“ bestätigt den erkannten
Seller und führt unmittelbar in denselben SET-01-Speicherweg. Es gibt keinen
vorgelagerten Bestätigungsschritt und kein Umkennzeichnen erkannter Werte zu
`Manual`. „Nicht als eigene Daten speichern“ schließt nur das flüchtige Angebot;
Draftwerte und PDF-Herkünfte bleiben bestehen, der Store wird nicht aufgerufen.

Vor jedem Plan wird `firmenvorlage.json` frisch gelesen. Die Existenz der Datei
gilt nicht als Unternehmensvorlage: Maßgeblich sind inhaltliche Verkäufer- oder
Bankdaten. Beim Merge bleiben nicht manuell geänderte Unternehmensfelder,
Komfortvorgaben und das letzte Ausgabeverzeichnis unverändert. Eine vorhandene
inhaltliche Vorlage verlangt eine Inline-Bestätigung; Abbruch und identische
Kandidaten schreiben nichts.

Nach erfolgreichem Speichern synchronisiert die Ablaufsteuerung nur ihren
Vorlagen-Snapshot. Der laufende Rechnungsentwurf und seine Feldherkünfte werden
nicht erneut befüllt oder verändert. Die regulären Einstellungen bleiben der
zentrale Ort für spätere Bearbeitung.

### Grund

Die bestehende Herkunftsverfolgung und der exakte Wertabgleich mit dem
flüchtigen Proposal liefern gemeinsam die technische Grenze. Ein anderer oder
inzwischen veränderter erkannter Wert passt nicht und wird nicht übernommen;
eine normale manuelle Bearbeitung bleibt weiterhin `Manual`. Eine kleine reine
Planerfunktion ist einfacher zu prüfen als eine allgemeine Objektkopie oder
automatisches Lernen und benötigt weder Datenbank noch neue
Synchronisationsinfrastruktur.

### Konsequenzen

- Neue Unternehmensfelder müssen bewusst in Modell, Allowlist, Merge und Tests
  aufgenommen werden; unbeabsichtigt werden sie nicht mitgespeichert.
- Die Speicheraktion darf ausschließlich an den sichtbaren Benutzerbefehl und
  seine Bestätigung gebunden sein.
- Ein erkannter Wert darf nur über das konkrete aktuelle Seller-Proposal und
  die ausdrückliche Speicheraktion als eigene Unternehmensangabe gelten.
- Bankdaten dürfen den Seller nie identifizieren und werden bei mehreren
  gültigen IBANs nicht in das Proposal aufgenommen.
- Eine beschädigte oder fehlende Vorlagendatei bleibt ein kontrollierter leerer
  Ausgangszustand und kann durch die ausdrückliche Aktion neu angelegt werden.

## DEC-008 – Buyer-Zusatzfelder nur aus eindeutiger Empfängerregion

**Status:** gültig

**Bezug:** ER-020-BUY-01, ER-020-BUY-02, ER-020-BUY-03

### Kontext

Käuferland, Käufer-USt-IdNr. und Käufer-E-Mail sind im Entwurfs-, Domänen- und
CII-Modell bereits vorhanden. Die bisherige PDF-Erkennung las jedoch nur die
ersten fünf Zeilen nach dem ersten Empfängerschlüssel und behandelte eine
Lieferanschrift wie einen Rechnungsempfänger. Globale Steuer- oder Mailfunde
wären wegen der Sellerangaben in Kopf und Fuß keine sichere Ergänzung.

### Entscheidung

Buyer- und Lieferanker erzeugen getrennte räumliche Regionen aus Seite, oberer
Position und linker Spalte. Nur eine Buyer-Region mit Name und Anschrift oder
Ort ist ein Kandidat. Mehrere unterschiedliche plausible Buyer-Identitäten
führen zu keinem Ergebnis; es gewinnt nicht die erste Fundstelle.

Land, USt-IdNr. und E-Mail werden ausschließlich innerhalb des eindeutigen
Buyer-Bereichs gelesen. Der Bereich endet an einem folgenden Empfängeranker,
der bestehenden Höhengrenze oder einer fachlichen Rechnungsmetadaten-Grenze.
Mehrdeutigkeit wird je Zusatzfeld behandelt: Zwei unterschiedliche Länder,
USt-IdNrn. oder Mailadressen leeren nur dieses Feld. Lieferregionen, andere
Spalten sowie Seller-Kopf und -Fuß sind keine Quellen.

Länder werden nur als ISO-3166-1-alpha-2-Code oder exakter deutscher Name aus
der bestehenden `CountryCodeList` aufgelöst; es gibt kein Standardland und
keine zusätzliche Übersetzungstabelle. Die Buyer-USt-ID verwendet die
bisherige allgemeine Formprüfung plus ein getrenntes bekanntes Länderpräfix;
`EL` ist ausdrücklich zugelassen. Das Präfix muss nicht dem Buyerland
entsprechen. Die bestehende Seller-Prüfung bleibt unverändert.

### Grund

Die vorhandenen PDF-Segmente liefern bereits die notwendige Geometrie. Eine
zweite Layoutarchitektur oder globale Suche würde mehr Fehlzuordnungen als
Nutzen erzeugen. Feldweise Eindeutigkeit erhält sichere Angaben, ohne aus einem
einzigen unklaren Zusatzwert einen vollständig leeren Empfänger zu machen.

### Konsequenzen

- Käuferland bleibt ohne eindeutige PDF-Angabe leer; `DE` wird nie geraten.
- Bei Reverse Charge und innergemeinschaftlicher Lieferung ist die
  Buyer-USt-ID eine verständlich gemeldete Pflichtangabe.
- BuyerEmail bleibt der vorhandene Empfänger des lokalen `.eml`-Entwurfs; es
  gibt weder automatischen Versand noch Kundenstammspeicherung.
- `FieldOrigin`, CompanyTemplate, Seller-Proposal, CII-Writer und EML-Service
  benötigen keine neue Sonderlogik.
- Änderungen an Schlüsselwörtern oder Regionsgrenzen brauchen Positiv- und
  Vertauschungs-Negativtests für ein- und zweispaltige Rechnungen.

## DEC-009 – Deterministische Erkennung typischer Kleinunternehmer-Rechnungen

**Status:** gültig

**Bezug:** ER-020-DET-02, ER-031-DET-01

### Kontext

Typische Rechnungen kleiner Unternehmen verwenden nicht immer die klassischen
Schlüssel-Wert-Zeilen. Rechnungsreferenzen können direkt in einer Überschrift
stehen, das Rechnungsdatum nach einer Grußformel folgen, Sellerkontakte über
mehrere Kopfspalten verteilt sein und Empfänger ohne ausdrücklichen Buyeranker
erscheinen. Eine erste Fundstelle oder die bloße Summe schwacher Signale würde
Seller, Buyer und Beträge leicht vertauschen.

### Entscheidung

Die bestehenden klassischen Erkennungswege bleiben erhalten. Ergänzende Wege
sammeln je Feld plausible Kandidaten, deduplizieren sie und übernehmen nur ein
eindeutiges Ergebnis. Gleich starke widersprüchliche Kandidaten leeren nur das
betroffene Feld. Bei Summen haben ausdrückliche Gesamtbegriffe Vorrang;
räumliche Nähe und arithmetische Kohärenz dürfen Gleichstände stützen, sind
aber allein kein Nachweis.

Ein ankerloser Buyer ist ausschließlich Fallback, wenn überhaupt kein
ausdrücklicher Buyeranker vorhanden ist. Er benötigt einen eindeutigen,
vollständigen und räumlich plausiblen Empfängerblock außerhalb von Sellerkopf
und Lieferregion. Ein vorhandener mehrdeutiger Buyeranker wird nicht durch den
Fallback ersetzt.

Heuristische ankerlose Buyer- und unbeschriftete Sellerkandidaten werden ohne
gegenseitigen Vorabausschluss ermittelt. Erst danach wird ein räumlich und
inhaltlich identischer Block aufgelöst: Ein ausdrücklicher Selleranker oder
eine Steuernummer ist Seller-spezifisch. Land, USt-ID und E-Mail sind dagegen
generische Kontaktdaten und beweisen weder die Seller- noch die Buyerrolle.
Fehlt ein wirklich rollenspezifisches Signal, bleiben bei derselben plausiblen
Identität Seller und Buyer leer. Leistungsortbereiche sind unabhängig von
ihrer Geometrie vom ankerlosen Buyer ausgeschlossen.

Mehrspaltige Sellerköpfe verwenden weiterhin die DET-01-Mindestkombinationen.
Ein Namenspräfix vor einem Semikolon gilt nur im oberen Briefkopf und nur bei
genau einem zugehörigen vollständigen Kontaktblock. Kombinierte Adresszeilen
werden unabhängig vom konkreten Trennzeichen ausschließlich zerlegt, wenn
Straße sowie PLZ und Ort eindeutig validiert werden.

Ein ausdrücklich beschriftetes Rechnungsdatum bleibt hoch sicher. Das
Fallbackmuster `Ort, dd.MM.yyyy` bleibt mittlere Sicherheit und wird nur bei
genau einer nicht fachfremd beschrifteten Fundstelle übernommen. Seit
ER-031-DET-01 gilt dasselbe für ein alleinstehendes `Datum:`; widersprechen
sich beide Wege, bleibt das Feld leer. Ein
ausdrücklich benannter Leistungszeitraum wird in die bereits vorhandenen
Felder `BillingPeriodStart` und `BillingPeriodEnd` geführt. Eine Kurzform darf
das am Ende angegebene Jahr nur innerhalb desselben gültigen, nicht
rückwärtslaufenden Zeitraums auf beide Grenzen übertragen.

### Grund

Die vorhandenen Seiten-, Zeilen-, Segment- und Spalteninformationen reichen
für die konkreten Rechnungsstrukturen aus. Feldweise Kandidatenauswahl hält die
Erkennung konservativ, ohne eine allgemeine Layoutengine, Positionsübernahme,
OCR oder KI einzuführen. Sichere Felder bleiben erhalten, wenn nur ein anderes
Feld mehrdeutig ist.

### Konsequenzen

- Die anonymisierte Referenzstruktur bleibt als synthetische positionierbare
  Gesamtfixture ohne Kunden-PDF im Repository.
- Neue Heuristiken benötigen Positivfälle und gleich starke Negativfälle.
- Buyer-/Liefertrennung, DET-01-Seller-Proposal, `FieldOrigin`,
  CompanyTemplate und SET-01-Speichergrenzen bleiben unverändert.
- Eine ungültige IBAN wird weiterhin verworfen; eine BIC ohne eindeutig
  zugehörige gültige IBAN gelangt nicht in das OwnCompanyProposal.
- Leistungszeiträume werden nicht in ein Lieferdatum umgedeutet.

## DEC-010 – Unbekannte Tabellen werden zugeordnet und gemerkt, nicht geraten

**Status:** gültig

**Bezug:** ER-060-TAB-01

### Kontext

Kennt die Anwendung eine Überschrift nicht, verwirft sie die ganze Tabelle, und der Anwender
tippt jede Position ab. Ähnliche Wörter oder die Art der Werte könnten eine Zuordnung nahelegen.
Eine falsch geratene Spalte ergibt aber eine E-Rechnung, die stimmig aussieht: Menge und
Einzelpreis lassen sich vertauschen, ohne dass sich eine Summe ändert.

### Entscheidung

Bei unbekanntem Tabellenkopf sagt der Anwender einmal, was unter welcher Überschrift steht. Auf
seinen Wunsch merkt sich die Anwendung diesen Aufbau und liest die nächste Rechnung mit genau
denselben Überschriften ohne Rückfrage.

- **Eine Zuordnung sagt nur, wo etwas steht.** Zeilenrechnung und Rechnungssumme prüft derselbe
  Code wie sonst. Fenster und gemerkter Aufbau nehmen denselben Weg (`AssignedTable`).
- **Die eingebaute Erkennung hat Vorrang.** Ein gemerkter Aufbau kommt nur nach
  `PositionRejection.NoHeader` zum Zug.
- **Verglichen wird genau.** Alle Wörter in derselben Reihenfolge, nur Groß- und Kleinschreibung
  und Satzzeichen zählen nicht. Passen zwei Aufbauten, wird keiner verwendet.
- **Gespeichert werden nur Überschriften, Zuordnung und Datum**, in einer eigenen Datei. Die Lage
  der Spalten kommt immer aus der aktuellen PDF.
- Die Regel für die Reihenfolge der Spalten gilt auch hier. Gelockert wird sie erst mit einem
  Test, der zeigt, dass eine falsche Zuordnung trotzdem auffällt.

### Verworfen

- **Ähnlichkeit und Raten nach Inhalt:** Der Fehler fiele erst beim Empfänger auf.
- **Lage der Spalten merken:** Dasselbe Programm verschiebt Spalten schon bei längeren Texten.
- **Aufbau je Rechnungssteller merken:** Dafür müsste ein Name gespeichert werden. Die
  Überschriften genügen.
- **Beim 21. Eintrag den ältesten löschen:** Der Anwender verlöre ohne Hinweis einen Aufbau, den
  er noch braucht. Er entscheidet selbst.

### Konsequenzen

- Die Namen in `ColumnRole` stehen in der Datei des Anwenders und dürfen sich nicht ändern.
- Vertauschte Menge und Einzelpreis fallen nur beim Vergleich mit der PDF auf. Das Fenster sagt
  das neben der Vorschau.
- Für Tabellen ohne Überschriften oder ohne sicher erkannte Rechnungssumme ändert sich nichts.

## DEC-011 – Angaben zum Käufer dürfen gemerkt werden

**Status:** gültig, umgesetzt für 0.7.0

**Bezug:** ER-070-KAE-01

### Kontext

Bisher galt ohne Ausnahme: Die Anwendung verwaltet keine Kunden. Land, Lieferantennummer oder
Leitweg-ID stehen aber oft nicht in der PDF, und der Anwender trägt sie bei jeder Rechnung an
denselben Käufer neu ein. Der Auftraggeber hat am 26.12.2026 entschieden, die Regel dafür zu
lockern. Ein Rechnungsprogramm soll die Anwendung weiterhin nicht ersetzen.

### Entscheidung

Auf Wunsch des Anwenders merkt sich die Anwendung wenige Zusatzangaben je Käufer und füllt damit
beim nächsten Mal leere Felder.

- **Merken ist eine Schreibhilfe, keine Verwaltung.** Einträge entstehen nur aus einer erzeugten
  E-Rechnung. In den Einstellungen lassen sie sich löschen, nicht anlegen oder ändern.
- **Die PDF hat Vorrang.** Gemerktes ersetzt nie eine gelesene oder eingetippte Angabe.
- **Wiedererkannt wird genau**, über Name und Postleitzahl. Ändert sich einer davon, verschwinden
  die gemerkten Angaben wieder aus dem Formular.
- **Alles bleibt auf dem Rechner** und ist mit dem Windows-Konto geschützt.

### Verworfen

- **Kundenliste zum Pflegen:** Das wäre der Anfang eines Rechnungsprogramms.
- **Ähnliche Namen zuordnen:** Eine Lieferantennummer beim falschen Käufer sähe richtig aus und
  wäre falsch.
- **Käuferreferenz immer merken:** Sie gehört oft zu einer einzelnen Bestellung. Nur eine gültige
  Leitweg-ID bezeichnet den Käufer selbst.
- **Ungefragt merken:** Dann entstünde eine Kundenliste, von der niemand weiß.

### Konsequenzen

- Lieferantennummern werden damit erstmals gespeichert, aber nur zusammen mit ihrem Käufer. In der
  Firmenvorlage stehen sie weiterhin nicht.
- Kundennummern, Umsätze, Suche und Rechnungsverlauf bleiben ausgeschlossen.

Entscheidungen werden erst ergänzt, wenn sie im Rahmen der Planung oder Umsetzung tatsächlich getroffen und freigegeben wurden.
