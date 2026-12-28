# Tests

Zwei Testprojekte, klare Aufgabenteilung. Beide laufen auf jedem System, auch
ohne Windows – der Kern ist bewusst plattformneutral.

| Projekt | Tests | Schwerpunkt |
|---|---|---|
| `tests/EInvoiceSender.Core.Tests` | 1357 | Werttypen, Berechnung, Regelwerk, Codelisten, CII-Writer und -Reader, Golden Master, E-Mail-Entwurf, Dateinamen, Eingabeformular, Quelltextregeln der Oberfläche |
| `tests/EInvoiceSender.IntegrationTests` | 111 | Gesamtablauf, PDF/A-3, Einbettung und Rückextraktion, externe Gegenprüfung, sichere XML-Verarbeitung, Prozess-Zeitlimit, atomare Speicherung |
| **Summe** | **1468** | |

## Ebenen

### Unit-Tests

Werttypen mit Selbstprüfung (IBAN nach ISO 7064, Währung, Land, Einheit),
der Berechnungskern (BR-CO-10 bis BR-CO-25, BR-S-08/09, BR-DEC-09…17),
`SafeFileName` gegen Path Traversal und reservierte Windows-Namen sowie das
Regelwerk EN 16931. Alles ohne externe Werkzeuge.

### Golden Master

`Zugferd/GoldenMasterTests.cs` erzeugt für jedes Szenario die CII-XML und
vergleicht sie **byte-genau** mit der abgelegten Sollfassung unter
`tests/EInvoiceSender.Core.Tests/GoldenMasters`. Ein zweiter Test stellt
sicher, dass zwei Läufe desselben Szenarios identische Ausgabe liefern –
Voraussetzung für nachvollziehbare Prüfsummen.

Sollfassungen werden **nur nach bewusster Änderung** neu erzeugt:

```bash
UPDATE_GOLDEN_MASTERS=1 dotnet test --project tests/EInvoiceSender.Core.Tests
```

Danach ist die Gegenprüfung mit dem Schematron zwingend erneut auszuführen.
Ein Golden Master, den nur das Programm selbst akzeptiert, belegt nichts.

### Ende-zu-Ende und Referenzprüfung

Die Integrationstests prüfen den kompletten Weg und lassen das Ergebnis von
den **echten Referenzwerkzeugen** gegenlesen: CEN-Schematron und veraPDF über
die Mustangproject-CLI. Geprüft werden unter anderem Schematron- und
PDF/A-Ergebnis, Rückextraktion der eingebetteten XML mit Byte-Gleichheit,
Anhangname `factur-x.xml`, MIME-Typ, `/AFRelationship`, Profilkennung und XMP.

### XRechnung

`XRechnungReferenceTests` und `XRechnungPipelineTests` legen die erzeugten Dateien
dem amtlichen **KoSIT-Validator** vor. Er muss sie im Szenario für XRechnung
annehmen; das allgemeine EN-16931-Szenario zählt nicht. Für jede eigene
Pflichtregel gibt es eine Datei, die er wegen genau der Regel ablehnt, die unsere
Meldung nennt. Die Golden Master sichern, dass ZUGFeRD-Dateien dabei gleich
bleiben. Einzige gewollte Änderung in 0.4.0 ist der ungerundete Einzelpreis.

### Quelltextregeln der Oberfläche

`Core.Tests/App/` prüft die WPF-Anwendung als **Text**. Das klingt ungewöhnlich
und hat einen konkreten Grund: Die ViewModels liegen im WPF-Projekt, und ein
Testprojekt mit Verweis darauf liefe nur unter Windows. Als Textprüfung
laufen diese Regeln bei **jedem** Lauf.

Drei Regeln, alle drei aus Fehlern entstanden, die im laufenden Programm
auftraten und die kein bestehender Test finden konnte:

1. **Kein `ConfigureAwait(false)` in der Oberfläche.** Sonst läuft die
   Fortsetzung nach dem `await` auf einem Threadpool-Thread und WPF bricht beim
   nächsten Zugriff auf ein gebundenes Bedienelement ab. Ein Laufzeittest kann
   das nicht finden: Ein Testlauf hat keinen Synchronisierungskontext, und ohne
   Kontext verhalten sich `ConfigureAwait(true)` und `ConfigureAwait(false)`
   gleich.
2. **Jede Eigenschaft, die eine Freigabeprüfung liest, benachrichtigt ihren
   Befehl.** Sonst bleibt die Schaltfläche im zuletzt bewerteten Zustand
   hängen. Auch das findet kein gewöhnlicher Test: `CanExecute` wertet die
   Bedingung bei jedem Aufruf frisch aus und liefert deshalb immer die richtige
   Antwort – auch dann, wenn der Knopf auf dem Bildschirm falsch aussieht.
   Geprüft werden muss die Verdrahtung, nicht der Wert.
3. **Die Anzeigevorlage für Befunde passt zum ViewModel.** Fehlt sie, zeigt WPF
   den Klassennamen; ist ein Bindungspfad falsch geschrieben, bleibt das Feld
   leer. Beides meldet WPF nur im Ausgabefenster des Debuggers oder gar nicht.

Beim ersten Lauf hat Regel 2 sofort einen echten Fehler in neu geschriebenem
Code gefunden.

### Datenerkennung

Die Tests der PDF-Datenerkennung prüfen überwiegend, was **nicht** erkannt
werden darf. Das ist Absicht: Ein leeres Feld kostet ein paar Tastenanschläge,
ein falsch gefülltes Feld, das jemand übersieht, kostet eine fehlerhafte
Rechnung.

Ausdrücklich abgedeckte Fehlzuordnungen:

- eine Telefon- oder Kundennummer wird nicht zur Rechnungsnummer,
- eine Postleitzahl wird nicht als Betrag gelesen,
- ein Rabatt- oder Skontoprozentsatz wird nicht zum Steuersatz,
- der Prozentwert aus "Umsatzsteuer 19 % 190,00" wird nicht zum Steuerbetrag,
- eine IBAN mit falscher Prüfsumme wird verworfen, nicht übernommen,
- ein unmögliches Datum wie 32.13.2026 wird verworfen,
- die eigene Firma wird nicht zum Käufer,
- ohne belastbares Signal wird kein Verkäufer geraten,
- unsichere Werte und Positionen füllen das Formular nicht aus,
- eine PDF ohne Text bleibt von Hand erfassbar.

### Rechnungspositionen

Die Erkennung selbst prüft `PositionDetectorTests` isoliert.
`PositionRejectionTests` belegt zu jedem Ablehnungsgrund mindestens einen Fall,
denn die Kennung steht in Meldungen von Anwendern. Der produktive Weg
– von der PDF bis in die CII-Datei – ist getrennt davon belegt:

- `PositionTransportTests` – die gegatete Tabelle erreicht das
  Erkennungsergebnis, und nur sie. Die Musterrechnung ohne Tabellenkopf und
  eine Tabelle mit unbekannter Einheit ergeben null Positionen.
- `PositionPrefillTests` – die Übernahme in den Entwurf geschieht geschlossen
  oder gar nicht. Jeder fachliche Wert wird ausdrücklich gesetzt, insbesondere
  die Einheit: Der Programmstandard `C62` darf nie als erkannte Information
  durchgehen. Die geschriebenen Zahlen lesen die Draft-Parser verlustfrei
  zurück, ohne Tausendertrennzeichen.
- `PrefillNoticeTests` – die Meldung in Schritt 2 unterscheidet Felder,
  übernommene Positionen und Positionen, die wegen bereits erfasster Arbeit
  nicht übernommen wurden. Eine Position zählt nie als mehrere Felder.
- `PrefilledLineEditingTests` – Bearbeiten, Ergänzen, Löschen, Neunummerieren
  und „Neue Rechnung“ verhalten sich bei vorbefüllten Positionen wie bei
  getippten.
- `PositionEndToEndTests` – der ganze Weg an einem Stück, mit vier Einheiten
  (HUR, C62, KGM, MTR), zwei Steuersätzen (7 % und 19 %) und einer
  Fortsetzungszeile als Beschreibung (BT-154). Geprüft wird bis zu den
  gerechneten Summen, dem Regelwerk EN 16931 und der CII-Datei.
- `PositionColumnTests` – die Beschreibung hat eine eigene, bearbeitbare
  Spalte. Ein Wert, der in die E-Rechnung geht, muss vorher sichtbar gewesen
  sein.

Phase C erweitert das um reale Tabellenaufbauten:

- `PositionUnitModelTests` – das Modell kann „keine Einheit angegeben“
  ausdrücken. Diese Aussage darf nie mit „Einheit nicht verstanden“
  zusammenfallen.
- `PositionWithoutUnitColumnTests` – Tabellen ohne Einheitsspalte werden
  erkannt; die Einheit bleibt leer, und das Summen-Gate gilt unverändert.
- `PositionCombinedUnitTests` – `4,00 HUR`, `2,5 Stunden`, `10 m` werden
  verstanden; `4,00 FASS` verwirft die ganze Tabelle.
- `PositionUnitSpellingTests` – jede unterstützte Schreibweise in eigener Spalte
  und hinter der Menge. „m²“ darf nie zu Meter werden, ein unverstandenes
  Zeichen verwirft die Tabelle, und jede erkannte Einheit steht im Formular zur
  Auswahl.
- `PositionMissingUnitPrefillTests` – ohne erkannte Einheit steht im Entwurf
  ausdrücklich `""` und niemals der Programmstandard `C62`. Danach blockiert
  die bestehende Entwurfsprüfung, bis der Anwender ergänzt.
- `PositionDeliveryDateColumnTests` – eine Lieferdatumsspalte stört nicht und
  erzeugt kein Rechnungsfeld; jede andere unbekannte Beschriftung verwirft die
  Tabelle, auch dann, wenn ihre Zellen leer sind.
- `PositionHeaderFamilyTests` – die beobachteten Beschriftungsfamilien, samt
  der Gegenprobe, dass ähnlich klingende Unbekannte nicht erraten werden.
- `PositionFinancialEvidenceTests` – ausgeschriebene Kontrollbeträge je
  Position werden geprüft und verworfen; ein falscher Netto-, Steuer- oder
  Bruttobetrag verwirft die Tabelle.
- `PositionDocumentVatRateTests` – der arithmetisch bestätigte
  Dokumentsteuersatz für Tabellen ohne Steuerspalte, mit allen Fällen, in
  denen die Bestätigung nicht trägt.
- `PositionLayoutFamilyTests` – vier reale Tabellenfamilien über den
  produktiven Weg, plus die Musterstruktur ohne Tabellenkopf als
  Gegenreferenz.
- `OfficeInvoiceDetectionTests` – der Aufbau älterer Lexware-Vorlagen mit
  vorangestellter Menge, Währungszeile, Anrede und bloßem „Datum:“, jeweils
  mit Gegenprobe (Testseite: `OfficeInvoicePdf`).
- `PositionUnitEndToEndTests` – der ganze Weg für beide Phase-C-Fälle,
  einschließlich: fehlende Einheit hält auf, Ergänzung durch den Anwender
  macht den Weg frei.

Die gemeinsamen Testseiten bauen `PositionTablePdf` und `LayoutTablePdf`. Sie
stehen im Support-Ordner und nicht im jeweiligen Test, weil mehrere Phasen
dieselbe Spaltengeometrie brauchen: teils mit von Hand gesetzten Summen, teils
mit Summen, die der `TotalsDetector` selbst aus der Seite liest.
`LayoutTablePdf` macht den Tabellenaufbau selbst zum Parameter – Phase C prüft
mehrere Familien und nicht eine feste Spaltenfolge.

**Zur Geometrie dieser Testseiten:** Der Detektor leitet die Spaltengrenzen aus
dem Tabellenkopf ab, und eine Zelle muss vollständig in ihre Spalte passen. Der
Abstand ist knapp – ein rechtsbündiger Betrag, der einen halben Punkt über die
Grenze ragt, lässt die ganze Tabelle fallen. Wer eine Testseite ergänzt, sollte
die Ankerwerte lieber großzügig wählen als knapp.

Die Testvorgaben entstehen mit `TextPdfBuilder`, der PDF-Dateien mit echtem,
maschinenlesbarem Text erzeugt. Er baut die Datei von Hand mit der
Standardschrift Helvetica – so braucht der Build-Agent keine Schriftausstattung
und es kommt keine Schriftdatei fremder Lizenz ins Repository. Für die
Textextraktion ist eine nicht eingebettete Schrift gleichgültig, und diese
Dateien durchlaufen die PDF/A-Aufwertung nie.

### Typische Kleinunternehmer-Rechnungen

`SmallBusinessInvoiceDetectionTests` bildet die anonymisierte Referenzstruktur
mit synthetisch positionierten Textsegmenten nach. Die echte Kunden-PDF ist
nicht Bestandteil des Repositorys. Geprüft werden gemeinsam die abgesetzte
Rechnungsüberschrift, das nachgestellte Ortsdatum, der Leistungszeitraum, ein
mehrspaltiger Sellerkopf, ein ankerloser Empfängerblock, ein räumlicher
Summenblock sowie eine ungültige IBAN.

Die Negativfälle sind ebenso verbindlich: Mehrere gleich plausible
Rechnungsreferenzen, Summen, Ortsdaten, Empfänger- oder Sellerblöcke bleiben im
jeweils betroffenen Feld leer. Explizite Buyeranker haben immer Vorrang vor dem
ankerlosen Fallback. Positions- und Einzelpreiszeilen dürfen nicht zu
Gesamtsummen werden. Kurzzeiträume ohne eindeutig übertragbares gemeinsames
Jahr werden nicht geraten. Ungewöhnliche Trennzeichen werden nur dann zur
Adresszerlegung verwendet, wenn Straße sowie PLZ und Ort jeweils vollständig
validiert werden können.

Heuristische Seller- und ankerlose Buyerkandidaten entstehen unabhängig; eine
vorläufige Empfängerregion darf den konkurrierenden Seller nicht selbst
ausblenden. Seller-spezifische Signale, eine eindeutige Empfängerrolle und
echte Mehrdeutigkeit werden erst danach über feste Regeln aufgelöst. Land,
USt-IdNr. und E-Mail gelten dabei ausdrücklich nicht als rollenentscheidend.
Der begrenzte ankerlose Buyerbereich kann diese Zusatzfelder bis zur
Rechnungsüberschrift übernehmen, schließt aber Liefer- und
Leistungsortbereiche weiterhin aus.

### Rechnungen ohne Umsatzsteuer

`JedeAuswählbareKategorieErgibtVomFormularAusEineGültigeDatei` führt jede
Steuerkategorie, die das Formular anbietet, vom `InvoiceDraft` bis zur fertigen
PDF durch Schematron und veraPDF. Die Liste kommt aus
`CodeValues.SelectableVatCategories`: Eine neu angebotene Kategorie wird
dadurch von selbst geprüft. Die Golden Master leisten das nicht, sie beginnen
erst bei der fertigen `Invoice`.

`ExemptionReasonDraftTests` prüft Entstehen, Verschwinden und Erhalt der
Begründungen sowie die Regeln dazu, `ExemptionReasonFieldTests` die Anbindung in
Schritt 2 und 3.

## Externe Validatoren sind das Freigabegate

**Eine positive oberste Zusammenfassung genügt nie.** Mustang meldet je
Teilprüfung eine eigene `<summary>`. Die oberste kann `valid` lauten, obwohl
die PDF/A-Prüfung im Detail fehlgeschlagen ist – genau dieser Fall ist
während der Entwicklung aufgetreten. Deshalb bewertet `MustangValidator`
**jede** Teilzusammenfassung einzeln, und ein unlesbarer oder leerer Bericht
gilt als Fehler. Andernfalls sähe ein abgestürztes Werkzeug wie eine
bestandene Prüfung aus.

Die eigene Regelprüfung ist ausdrücklich **kein Ersatz**. Sie meldet Fehler
früh und verständlich; die Freigabe erteilen Schematron und veraPDF.

## REQUIRE_EXTERNAL_VALIDATORS

Fehlt die Mustang-JAR unter `tools/mustang/` oder der KoSIT-Validator unter
`tools/kosit/`:

- **Örtlich:** Die betroffenen Tests werden übersprungen, damit ein frisch
  geklontes Repository nicht sofort rot ist.
- **Mit `REQUIRE_EXTERNAL_VALIDATORS=1`** (so läuft die Pipeline): Sie
  **scheitern**. In einer Freigabe darf das Prüfgate nicht stillschweigend
  entfallen.

```bash
./build/fetch-validators.sh
REQUIRE_EXTERNAL_VALIDATORS=1 dotnet test --solution EInvoiceSender.sln -c Release
```

Unter Windows:

```powershell
.\build\Test.ps1 -RequireExternalValidators
.\build\Validate-Reference.ps1
```

## Was nicht automatisiert geprüft ist

- Das Zusammenspiel mit echten Fenstern, Dateidialogen, Drag-and-drop und der
  PDF-Vorschau zur Laufzeit.
- Der Installer zur Laufzeit: Neuinstallation, sichtbare Checkbox,
  Verknüpfungen, Repair, Upgrade und Deinstallation.
- Das Verhalten der `.eml`-Datei im klassischen und im neuen Outlook.
- Der DPAPI-Schutz der IBAN, der nur unter Windows greift.

Diese Punkte brauchen einen echten Windows-Rechner und einen Menschen davor.

## Prüfmodus (read-only)

Der Prüfmodus nimmt auf, was in einer fertigen E-Rechnung steht. Zwei Zusagen
sind dabei belegpflichtig, und beide werden gemessen statt behauptet.

**Die Quelldatei bleibt unberührt.** Der Anwender übergibt eine fertige
Rechnung, oft die einzige Ausfertigung. Geprüft wird deshalb dreifach: Der
gemeldete SHA-256 muss der der Quelldatei entsprechen, die Bytes müssen
vorher und nachher identisch sein, und neben der Quelle darf keine Datei
entstehen. Der Zeitstempel kommt als Zusatzwächter hinzu – er ersetzt den
Bytevergleich ausdrücklich nicht, denn ein Zeitstempel lässt sich
zurücksetzen. Der Nachweis läuft auch für den Fehlerfall: Gerade bei einer
mangelhaften Datei wäre eine stille Reparatur verlockend.

**Kein Befund behauptet mehr, als geprüft wurde.** Eine PDF/A-3B-Angabe im
XMP ist eine Deklaration der Datei über sich selbst; veraPDF ist nicht
gelaufen. Ein Test durchsucht deshalb alle Befundtexte nach „normkonform“,
„gültige E-Rechnung“ und „PDF/A-konform“ und lässt keinen davon durch.

**Beim Ansehen verschwindet nichts (ER-070-LES-01).** `alle-angaben.xml` enthält jede Angabe
der Norm, `alle-angaben.txt` die durchgesehene Anzeige dazu. `InvoicePageTests` ändert jeden
einzelnen Wert und jedes Attribut dieser Datei und verlangt, dass sich die Seite ändert. Die
eigenen Sollfassungen werden gelesen und mit den Ausgangsdaten der Rechnung verglichen.

**CII und UBL zeigen dasselbe (ER-070-LES-02).** `alle-angaben-ubl.xml` und
`alle-angaben-ubl-gutschrift.xml` sind dieselbe Rechnung in UBL. `UblInvoiceViewTests` vergleicht sie
mit derselben `alle-angaben.txt`; die wenigen Unterschiede der Sprachen stehen dort einzeln.

**Anhänge werden nicht auf Verdacht entpackt.** Eine PDF von 67 KB kann einen
Anhang von 64 MiB tragen; wer erst entpackt und danach misst, hat den Speicher
schon verbraucht. `AttachmentMaterialisationTests` belegt beides: Ein
mitschreibender Leser zeigt, dass bei Mehrdeutigkeit und bei einem nicht
unterstützten Format **kein** Inhalt angefordert wird und neben der Rechnung
liegende Fremdanhänge unangetastet bleiben. Und für den Rechnungsanhang selbst
prüft ein Test mit einer echten Entfaltungsbombe, dass die Grenze schon beim
Entpacken greift – belegt am Befundtext, nicht nur an der Kennung, denn
dieselbe Kennung käme auch nach einer zu späten Messung heraus. Die Gegenprobe
mit einem komprimierten Anhang unter der Grenze verhindert, dass die Sperre
einfach alles ablehnt.

**Die Sperre gegen stillschweigendes Ersetzen hält auch bei unlesbaren
Anhängen.** `ExistingInvoiceGateTests` und ein Theorie-Test am echten
Erzeugungsdienst prüfen alle drei Gründe, aus denen ein Rechnungsanhang nicht
ausgewertet werden kann – ungewöhnlich gepackt, zu groß, beschädigt. In jedem
Fall muss `APP-USE-002` greifen und das Profil trotzdem als unbekannt
erscheinen. Die Gegenprobe ohne Rechnungsanhang verhindert, dass die Sperre
einfach immer zuschlägt.

Weiter abgedeckt: die Kerndaten gegen das Szenario statt gegen sich selbst,
fehlender Rechnungsanhang, beschädigte XML, XRechnung und Order-X als
erkannt-aber-nicht-unterstützt, mehrere Rechnungsanhänge ohne willkürliche
Auswahl, eine gewöhnliche Beilage neben der Rechnung, DTD samt externer
Entität, übergroße XML, beschädigte PDF und die digitale Signatur, die für
sich genommen kein Mangel ist.

**Die Oberfläche bleibt ein eigener read-only Ablauf.**
`EInvoiceCheckUiTests` prüft plattformneutral am Quell- und XAML-Bestand:

- eigener transienter Dialog und eigenes ViewModel statt eines Sonderzustands
  im Fünf-Schritt-Wizard,
- Zusammensetzung des vorhandenen `IEInvoiceCheckService` aus den bereits
  registrierten PDF- und CII-Instanzen,
- Bindungen für Dateiangaben, SHA-256, technische Dokumentinformationen,
  CII-Kerndaten und die vorhandene Befunddarstellung,
- sichtbarer Hinweis, dass weder vollständige EN-16931- noch
  PDF/A-Konformität geprüft wurde,
- kein Anschluss des ViewModels an Erzeugung, Dateiausgabe, Einstellungen,
  Mail, Java-Validatoren oder Netzwerk.

`EInvoiceCheckDisplayFormattingTests` führt die reine Präsentationshilfe
tatsächlich aus. Unter einer absichtlich auf `en-US` gesetzten
`CurrentCulture` muss BT-2 als `dd.MM.yyyy` ohne Uhrzeit erscheinen. Beträge
werden mit zwei deutschen Nachkommastellen und der jeweils gelesenen Währung
formatiert; ein USD-Fall verhindert eine fest eingebaute EUR-Annahme.
Normbefunde behalten interne und belegte Normkennung in einer verständlich
beschrifteten Detailzeile. Ein rein interner `APP-CHK-*`-Befund darf dagegen
keinen erfundenen EN-16931-Bezug erhalten. Die fachlichen Meldungen und
Schweregrade im Core bleiben unverändert.

Die allgemeinen ViewModel-Wächter laufen auch für den neuen Zustand: jedes
`await` kehrt mit `ConfigureAwait(true)` auf den WPF-Thread zurück, und das
Diagnoselog erhält bei einem unerwarteten Lesefehler nur die schon durch
ER-020-LOG-01 abgesicherte Exceptiondarstellung. Dateipfad und Rechnungsdaten
werden nicht als Loggerparameter übergeben.

Auf Windows bleibt zusätzlich manuell zu prüfen, dass Auswahl, Abbruch,
Wiederholung, Fokusreihenfolge und Mindestfenstergröße verständlich sind, ein
begonnener Erzeugungsvorgang erhalten bleibt und die Quelle auch durch den
vollständigen UI-Ablauf bytegleich bleibt. Zusätzlich werden der unveränderte
blockierende Verkäuferbefund `APP-SEL-004`/`BR-CO-26`, seine nachrangigen
technischen Details sowie Rechnungsdatum und Summen in deutscher Darstellung
geprüft. Die Fälle stehen in
`RELEASE-CHECKLIST.md`.

## Installer-Buildwächter

`build/test-installer-build-guard.sh` belegt, dass sich das WiX-Projekt nicht
direkt bauen lässt – mit echten Buildversuchen, nicht mit einer
Quelltextsuche. Geprüft werden:

- ein direkter `dotnet build` des Installerprojekts scheitert, verweist auf
  `Build-Installer.ps1` und `Build-Release.ps1` und hinterlässt kein MSI,
- der Wächter greift, **bevor** die WiX-Werkzeugkette anläuft; ein Abbruch
  erst an einer späteren Prüfung wäre nur Zufall,
- ein autorisierter Build ohne `PublishDir` bricht ebenfalls ab, damit kein
  Standardordner allein durch sein Dasein zur Installerquelle wird,
- der autorisierte Weg mit `PublishDir` kommt durch den Wächter – ein zu
  breiter Wächter wäre so schädlich wie gar keiner.

Der Wächter ist reine MSBuild-Logik und deshalb plattformneutral prüfbar; das
Skript läuft in beiden CI-Jobs. Eine vermeintliche `EInvoiceSender.exe` im
Testordner umgeht die Sperre ausdrücklich nicht: Der gefährliche Fall ist
gerade der, in dem eine Datei dieses Namens vorhanden, aber veraltet ist.

Dass `Build-Installer.ps1` bei jedem Aufruf frisch veröffentlicht und
`Build-Release.ps1` keinen zweiten Publish erzeugt, sichern Quelltextprüfungen
in `InstallerProjectTests` und `ReleasePackagingTests` ab. Beide Skripte
laufen nur unter Windows mit PowerShell; diese Prüfungen laufen überall.

## Installer-Metadaten

Der Windows-Bau führt nach dem Erzeugen des MSI automatisch
`build/Test-InstallerMetadata.ps1` aus. Das Skript öffnet die MSI-Datenbank
ausschließlich lesend und vergleicht das gebaute Paket mit den verbindlichen
Projektangaben. Zuvor prüft es an der veröffentlichten EXE und der verwalteten
Anwendungsassembly, dass ProductVersion, FileVersion und AssemblyVersion von
demselben zentralen `VersionPrefix` stammen. Geprüft werden insbesondere:

- ProductVersion und der für diese Fassung fest zugeordnete ProductCode,
- der fassungsübergreifend stabile UpgradeCode,
- ein gültiger PackageCode,
- die Dual-Purpose-Eigenschaften `ALLUSERS=2` und `MSIINSTALLPERUSER=1`,
- Upgrade- und Downgradezeilen ohne Same-Version-Major-Upgrade,
- die getrennten Features für Hauptfunktion und Desktopverknüpfung mit
  Installationslevel 1,
- die standardmäßig aktivierte native Checkbox und ihre ausschließliche
  Zuordnung zum Desktopfeature über `AddLocal` und `Remove`,
- die Dialogpfade, die die Desktopoption nur bei
  `NOT Installed AND NOT WIX_UPGRADE_DETECTED` erreichen,
- die unveränderten Shortcutziele, Symbole und HKCU-KeyPaths,
- das Migrationsbit für den vorhandenen Featurezustand,
- die Reihenfolge von `FindRelatedProducts`, `MigrateFeatureStates`,
  `RemoveExistingProducts` und `InstallInitialize`,
- den Paketbestand des gebauten `EInvoiceSender.deps.json` gegen die
  Runtimetabelle in `docs/THIRD-PARTY-NOTICES.md`,
- die beiden self-contained Runtimepacks und ihre Fassungen,
- `Drittanbieterhinweise.md` sowie die vorgesehenen vollständigen Lizenz- und
  Notice-Texte in der MSI-Dateitabelle,
- den tatsächlichen RTF-Inhalt des Installer-Lizenzdialogs einschließlich
  Produktname und Pflichtkomponenten.

Das belegt die Paketmetadaten, ersetzt aber nicht die Windows-Abnahme eines
echten Upgrades. Installationskontext, Apps-&-Features-Einträge, Verknüpfungen
und erhaltene Benutzerdaten werden weiterhin praktisch geprüft.

Plattformneutrale Quelltextprüfungen sichern zusätzlich ab, dass
`Directory.Build.props` die einzige aktive Produktversionsquelle bleibt, CI
und Buildskripte keinen ProductVersion-Override einführen, jede veröffentlichte
Version genau einen gültigen ProductCode besitzt und die Über-Anzeige ihre
Fassung aus der gebauten Assembly liest. Die Strukturprüfung der
Desktopoption besitzt Negativfälle für einen falschen Installationslevel,
fehlenden Default, Kopplung des Startmenüs, fehlende Upgradebedingung,
abweichende Feature-ControlEvents und eine unzulässige Custom Action.

### Versions- und Releasevorbereitung 0.3.0

ER-030-VER-01 verwendet unverändert die vorhandene App-/MSI-Artefaktprüfung.
`VersioningTests.DieFreigegebeneProduktversionIst030` sichert zusätzlich die
freigegebene zentrale Version; der bestehende ProductCode-Test schützt jetzt
alle drei festen Zuordnungen einschließlich unveränderter 0.1.0-/0.2.0-Codes.
Sein vorhandener Helfer verwirft weiterhin ungültige, doppelte oder mehreren
Versionen zugeordnete Codes.

Am 29.09.2026 waren beide gezielten Tests vor der Konfigurationsänderung aus
dem erwarteten Grund rot und anschließend die 51 fokussierten Versions-,
Installer-, Lizenz- und Paketierungstests grün. Brechproben gegen einen
Versionsrückfall und wiederverwendeten ProductCode wurden erkannt und
zurückgenommen. Echte Aufrufe von `ValidateProductIdentity` wiesen eine
unbekannte Version und einen fehlenden 0.3.0-ProductCode verständlich ab.

Der vollständige Vorbereitungsstand bestand 1.214 Core- und 99
Integrationstests ohne Skips mit `REQUIRE_EXTERNAL_VALIDATORS=1`. Die separate
Golden-Master-Gegenprüfung mit der unveränderten Mustang-CLI 2.24.0 prüfte 15
Dateien ohne Abweichung; die eingecheckten Sollfassungen blieben unverändert.

ER-030-REL-02 trennt diese automatisierten Nachweise von der noch offenen
Windows-Abnahme des endgültigen CI-Artefaktsatzes. Konkrete lokale
Paketprüfungen, Negativproben und offene Freigaben stehen in
[`ACCEPTANCE-0.3.0-WINDOWS.md`](ACCEPTANCE-0.3.0-WINDOWS.md). Ein lokaler grüner
Build aus einem uncommitteten Stand ist keine Veröffentlichungsfreigabe.

### Versions- und Releasevorbereitung 0.3.1

ER-031-REL-01 verwendet dieselben Prüfungen. Der Versionstest hieß dort
`DieFreigegebeneProduktversionIst031`; der ProductCode-Test schützte alle vier
festen Zuordnungen. Ergebnisse, Brechproben und die Windows-Abnahme
stehen in [`ACCEPTANCE-0.3.1-WINDOWS.md`](ACCEPTANCE-0.3.1-WINDOWS.md).

### Erkennung und Bedienung 0.3.3

- `ProgramLayoutTests` (ER-033-DET-02) bildet die gemessenen Tabellen- und
  Summenaufbauten nach. Jede neue Beschriftung hat einen Gegenfall.
- `SmallBusinessPositionTests` (ER-033-DET-01) prüft Schreibweisen von § 19 UStG,
  Ausschlüsse, Widersprüche, die Summenprobe und den Aufbau einer älteren
  IHK-Musterrechnung.
- `InvoiceHeaderFieldTests` (ER-033-DET-03) prüft Belegnummer, gleichgesetztes
  Datum und Leistungsmonat.
- `NewInvoiceResetTests` (ER-033-UI-01, ER-033-UI-02) prüft nur die Verdrahtung.
  Ob Schritt 2 oben steht und mit einer anderen PDF neu gefüllt ist, zeigt erst
  die laufende Anwendung.
- `EndToEndConformanceTests` führt je eine erkannte Rechnung zu DET-01 und DET-02
  bis zur fertigen Datei und prüft sie mit Schematron und veraPDF.

Die Seiten entstehen synthetisch mit `LayoutTablePdf.CreateInvoice`. Fremde
Musterrechnungen liegen nicht im Repository.

### Erkennung und Bedienung 0.3.4

- `PdfTextExtractorTests` (ER-034-DET-01) prüft, dass kleine Höhenunterschiede
  eine Zeile nicht zerreißen und echte Nachbarzeilen getrennt bleiben.
- `DiscountPositionTests` (ER-034-LIN-01), `GroupedPositionTests`
  (ER-034-DET-02) und `MultiPagePositionTests` (ER-034-DET-03) enthalten zu
  jeder Regel Gegenfälle, etwa falsche Zwischensumme, falscher Übertrag,
  verschobener Kopf oder Lücke in den Nummern.
- `InvoiceHeaderFieldTests` und `PositionColumnTests` (ER-034-UI-01) prüfen
  Bestellnummer, Rabattspalte und die beiden neuen Felder.
- `EndToEndConformanceTests` führt eine Rechnung mit Rabatt und eine über zwei
  Seiten mit Gruppen bis zur geprüften Datei.

### Erinnerung an neue Versionen 0.6.0

- `UpdateReminderTests` (ER-060-UPD-01) prüft mit fester Uhr die Grenze von
  90 Tagen, „Später“, das Abschalten und falsch gestellte Uhren. Die Anbindung
  im Fenster wird im Quelltext geprüft.

### Spalten zuordnen 0.6.0

- `TableAssignmentTests` (ER-060-TAB-01) führt synthetische PDFs durch Erkennung, Zuordnung und
  gemerkten Aufbau. Gegenfälle: vertauschte Spalten, übergangener Zuschlag, falsche Summe, eine
  andere oder zusätzliche Überschrift, zwei passende Aufbauten.
- `TableLayoutStoreTests` vergleicht die gespeicherte Datei vollständig. Kommt je ein Feld dazu,
  schlägt er fehl. Dazu beschädigte Dateien, Obergrenze, Ersetzen und Löschen.
- `TableAssignmentWindowTests` prüft Fenster und Einstellungen im Quelltext, vor allem Namen für
  Vorleseprogramme.

### Tabellenkopf über drei Zeilen 0.6.0

- `TwoLineHeaderTests` (ER-060-DET-01) prüft Köpfe über drei Zeilen und mittig stehende
  Überschriften. Gegenfälle: unbekanntes Wort, vier Zeilen, zu großer Abstand, Seitenwechsel
  und eine Zeile über einem schon vollständigen Kopf.

### Briefpapier 0.6.0

- `LetterheadDetectionTests` (ER-060-DET-02) prüft doppelt gedruckten und senkrechten Text, den
  Absender über der Anschrift und die Überschrift ohne Nummer. Gegenfälle sichern, dass im
  Zweifel ein Feld leer bleibt.

### Innergemeinschaftliche Lieferung 0.7.0

- `IntraCommunitySupplyTests` (ER-070-TAX-01) prüft jede Pflichtangabe, die Hinweise zu unpassenden
  Ländern und das Feld „Lieferung nach“. `XRechnungReferenceTests` belegt mit denselben Fällen, dass
  der KoSIT-Validator jede fehlende Angabe mit derselben Regel ablehnt.
- Die Soll-Datei `16-innergemeinschaftlich.xml` ist neu, die übrigen sind unverändert.

### Positionen mit 0 % Steuer und Tab-Reihenfolge 0.7.1

- `ZeroRatePositionTests` (ER-071-DET-01) prüft Schreibweisen und Ausschlüsse je Grund, die
  ausdrückliche 0, die Summenprobe und die einmalige Auswahl der Steuerkategorie.
  `DetectedInvoiceConformanceTests` führt dieselben Rechnungen bis zur Datei, geprüft mit Mustang
  und KoSIT.
- `InvoiceDataTabOrderTests` (ER-071-UI-01) prüft nur die Einstellung an den drei Tabellen. Ob Tab
  wirklich hindurchgeht, zeigt erst ein Durchlauf mit echten Tasten.

### Käufer merken 0.7.0

- `BuyerMemoryTests` (ER-070-KAE-01) prüft Ausfüllen, Vorrang der PDF, Zurücknehmen und Merken am
  echten Formular. `RememberedBuyerStoreTests` vergleicht den gespeicherten Inhalt vollständig;
  kommt je ein Feld dazu, schlägt er fehl. Statt DPAPI steht dort ein Ersatz, denn die Tests laufen
  auch ohne Windows.
- `BuyerMemoryViewTests` prüft Kästchen, Einstellungen und Ablauf im Quelltext.

### Kontaktspalte neben der Tabelle 0.7.0

- `MarginColumnTests` (ER-070-DET-01) prüft Kontaktdaten rechts und links der Tabelle. Zu jeder
  Bedingung gibt es einen Gegenfall, in dem die Tabelle verworfen bleibt.

### Mehrere PDFs nacheinander 0.6.0

- `InvoiceBatchTests` und `PdfDropTests` (ER-060-BAT-01) prüfen die Liste im
  Kern: alle Zustandswechsel, doppelte Dateien, Ordner und andere Dateitypen.
- `InvoiceBatchFlowTests` prüft die Anbindung im Quelltext. Ein neues Feld in
  einem der fünf Schritte, das `Reset` nicht zurücksetzt, lässt ihn scheitern.

### Rabatt, Versand und neue Version 0.3.5

- `UpdateLinkTests` (ER-035-UPD-01) sichert die feste Adresse und dass der
  Quelltext keine Netzwerkfunktion enthält.
- `DocumentAllowanceDraftTests`, `DocumentAllowanceChargeRuleTests` und
  `DocumentAllowanceFormTests` (ER-035-TOT-01) prüfen Eingabe, Regeln und
  Formular, auch eindeutige Zugriffstasten.
- `DocumentAllowanceDetectionTests` (ER-035-DET-01) enthält überwiegend
  Gegenfälle: Skonto, Anzahlung, Abzug nach der Steuer, bloße Hinweise,
  widersprüchliche Vorzeichen, falscher Prozentsatz und mehrere Steuersätze.
- `EndToEndConformanceTests` führt Rabatt, Versand, beides und eine
  Kleinunternehmerrechnung von der PDF bis zur geprüften Datei, dazu einen von
  Hand auf zwei Steuersätze verteilten Rabatt.

### Erkennung und Fehlermeldung 0.4.1

- `PrecisePriceDetectionTests`, `TwoLineHeaderTests` und `PaymentTermDetectionTests`
  prüfen genaue Einzelpreise, Köpfe über zwei Zeilen und Zahlungsziele in Tagen,
  jeweils mit den Fällen, die leer bleiben müssen.
- `DetectedInvoiceConformanceTests` führt eine Rechnung mit allen drei
  Besonderheiten von der PDF bis zur Datei, die Mustang und KoSIT annehmen.
- `ProblemReportTests` vergleicht den Meldetext zweier Rechnungen mit gleichem
  Aufbau und anderem Inhalt. Beide Texte müssen gleich sein; so fällt auch ein Wert
  auf, an den niemand gedacht hat.

### Rechnungsarten und Anzahlungen 0.5.0

- `InvoiceKindDetectionTests` und `PrepaymentDetectionTests` prüfen Überschriften,
  Vorzeichen, Verweise und Abzüge, vor allem die Fälle, die leer bleiben müssen.
- `DetectedInvoiceConformanceTests` führt Storno, Gutschrift, Schlussrechnung und
  stornierte Schlussrechnung in beiden Formaten von der PDF bis zur Datei, die Mustang
  und KoSIT annehmen.
- Die Golden Master 11 bis 15 halten die neuen Arten fest. 01 bis 10 sind unverändert.

### Versions- und Releasevorbereitung 0.3.2

ER-032-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst032` und fünf festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.3.2-WINDOWS.md`](ACCEPTANCE-0.3.2-WINDOWS.md).

### Versions- und Releasevorbereitung 0.3.3

ER-033-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst033` und sechs festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.3.3-WINDOWS.md`](ACCEPTANCE-0.3.3-WINDOWS.md).

### Versions- und Releasevorbereitung 0.3.4

ER-034-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst034` und sieben festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.3.4-WINDOWS.md`](ACCEPTANCE-0.3.4-WINDOWS.md).

### Versions- und Releasevorbereitung 0.3.5

ER-035-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst035` und acht festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.3.5-WINDOWS.md`](ACCEPTANCE-0.3.5-WINDOWS.md).

### Versions- und Releasevorbereitung 0.4.0

ER-040-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst040` und neun festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.4.0-WINDOWS.md`](ACCEPTANCE-0.4.0-WINDOWS.md).

### Versions- und Releasevorbereitung 0.4.1

ER-041-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst041` und zehn festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.4.1-WINDOWS.md`](ACCEPTANCE-0.4.1-WINDOWS.md).

### Versions- und Releasevorbereitung 0.7.2

ER-072-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst072` und fünfzehn festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.7.2-WINDOWS.md`](ACCEPTANCE-0.7.2-WINDOWS.md).

### Versions- und Releasevorbereitung 0.7.1

ER-071-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst071` und vierzehn festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.7.1-WINDOWS.md`](ACCEPTANCE-0.7.1-WINDOWS.md).

### Versions- und Releasevorbereitung 0.7.0

ER-070-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst070` und dreizehn festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.7.0-WINDOWS.md`](ACCEPTANCE-0.7.0-WINDOWS.md).

### Versions- und Releasevorbereitung 0.6.0

ER-060-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst060` und zwölf festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.6.0-WINDOWS.md`](ACCEPTANCE-0.6.0-WINDOWS.md).

### Versions- und Releasevorbereitung 0.5.0

ER-050-REL-01 verwendet dieselben Prüfungen mit
`DieFreigegebeneProduktversionIst050` und elf festen Zuordnungen. Ergebnisse
stehen in [`ACCEPTANCE-0.5.0-WINDOWS.md`](ACCEPTANCE-0.5.0-WINDOWS.md).

## Drittanbieterhinweise

`ThirdPartyNoticeTests` sichert die dokumentarische Seite auch auf Linux ab:

- jedes direkte produktive Paket steht mit der zentralen Fassung in der
  technischen Hauptquelle,
- die Anwender-Markdown-Datei und die RTF enthalten die vorgesehenen
  Runtimefamilien,
- veraltete Laufzeitangaben werden abgewiesen,
- der sichtbare Produktname lautet `BorstWerk E-Rechnung`,
- `Files.wxs` nimmt die Anwenderübersicht und die Lizenztexte unabhängig vom
  Publish-Verzeichnis in das MSI auf,
- die CI legt dem portablen Publish dieselben Texte bei.

Die Prüfregeln besitzen eigene Negativtests: Ein neues undokumentiertes Paket,
ein entferntes, aber weiter behauptetes Paket, fehlendes PdfPig und eine erneut
eingetragene veraltete Runtimeangabe müssen jeweils einen Fehler erzeugen. Die
Prüfung erzeugt keine Lizenzzuordnung aus NuGet-Metadaten. Die fachliche
Zuordnung bleibt in `docs/THIRD-PARTY-NOTICES.md`; der Test verhindert nur,
dass sie unbemerkt vom technischen Bestand oder den Anwenderdarstellungen
abweicht.

## Releasepaketierung

`build/Test-ReleasePackaging.ps1` prüft die von lokalem Releasebau und CI
gemeinsam verwendeten PowerShell-Funktionen mit temporären Dateien. Abgedeckt
sind insbesondere:

- vollständige Bereinigung eines schmutzigen Releaseordners,
- Abbruch bei einer gesperrten Datei unter Windows,
- fehlendes MSI und fehlendes ZIP,
- unerwartete zusätzliche Release-Datei,
- vollständige Übernahme der Drittanbieterhinweise und Lizenztexte,
- fehlender Lizenztext,
- exakte ZIP-Struktur ohne zusätzlichen obersten Ordner,
- Abweisung eines fremden Veröffentlichungsverzeichnisses, belegt an einer
  Sentinel-Datei, die den Aufruf überleben muss – eine Prüfung im Quelltext
  allein sagt nicht, dass tatsächlich nichts gelöscht wurde,
- Abweisung auch dann, wenn der Pfad erst über `..` aus dem Repository
  herausführt,
- exakt zwei Prüfsummenzeilen in fester Reihenfolge,
- manipuliertes MSI und manipuliertes ZIP.

`ReleasePackagingTests` verhindert plattformneutral, dass die CI erneut eine
eigene ZIP-, Lizenzkopier-, MSI-Auswahl- oder SHA-Logik erhält. Der reale
`Build-Release.ps1` prüft das portable ZIP bytegenau gegen den vorbereiteten
Publish, den finalen Drei-Dateien-Satz und alle Prüfsummen vor und nach der
Promotion nach `artifacts/release`.

Reproduzierbarkeit bedeutet für Releaseartefakte gleiche Schritte,
Dateiauswahl, Struktur, Namen und Validierungen. Byteidentische MSI- oder
ZIP-Dateien werden nicht verlangt; insbesondere darf WiX pro Bau einen neuen
PackageCode erzeugen.

## Lokales Diagnoselog

`LocalFileLoggerTests` prüft das tatsächliche UTF-8-Dateiformat, das
Ein-MiB-Limit, die Begrenzung abgeschlossener Sitzungen, gesperrte aktive Logs,
parallele Provider sowie nicht beschreibbare Verzeichnisse und einen absichtlich
fehlschlagenden Writer. Kein Fehler des Providers darf beim Aufrufer ankommen.

Der Exception-Test baut Message, Data, InnerException und einen Pfad mit
markanten Geheimwerten. Im Log müssen Exception-Typkette und Methodenstack
stehen; Geheimwerte, Quelldateiname und Zeilennummer dürfen nicht vorkommen.

Der maßgebliche Privacy-Test fährt den echten Erzeugungs- und E-Mail-Weg mit
markanten Werten für Namen, Rechnungsnummer, Anschrift, E-Mail, IBAN/BIC,
USt-ID, Steuernummer, Rechnungsposition, PDF-/XML-Inhalt sowie Ein- und
Ausgabedateinamen. Anschließend liest er sämtliche erzeugten Sitzungslogs und
weist nach, dass keines dieser Merkmale vorkommt. Positive Zusicherungen auf
die Events von Preflight, Speichern, Erzeugung und E-Mail verhindern, dass ein
leeres Log versehentlich als Datenschutzbeleg gilt.

`DiagnosticLoggingSourceTests` ist eine zusätzliche, bewusst nachgeordnete
Schutzschicht: verdächtige Platzhalternamen, rohe Exceptiontexte,
Quelldatei-Stacks, abweichende Pfad-/Grenzdefinitionen und Netzwerk- oder
Uploadbausteine werden abgewiesen. Diese Quellregeln ersetzen den Test der
tatsächlich persistierten Dateien nicht.

## Unternehmensvorlage aus bestätigten Angaben

`CompanyTemplateSavePlannerTests` prüft die feste Allowlist und den Merge gegen
markante Daten. Manuell geänderte Verkäufer- und Bankfelder werden übernommen;
zuverlässig oder unsicher erkannte Werte werden ohne ein exakt passendes
`DetectedOwnCompanyProposal` verworfen. Mit Proposal werden ausschließlich
dessen unveränderte Allowlist-Werte übernommen. Markante Käufer-, Rechnungs-,
Zahlungs- und Positionswerte dürfen weder im Kandidaten noch in der
gespeicherten JSON-Datei erscheinen.

Gemischte Zustände sind ausdrücklich abgedeckt: Bei vorhandener Vorlage und
genau einem manuell geänderten Feld bleibt jedes andere Unternehmensfeld
erhalten. Währung, Zahlungsziel, Zahlungsbedingungen, E-Mail-Vorgaben und
`LastOutputDirectory` werden wertgleich weitergeführt. `Template` und
`TemplateDefault` zählen nicht als Benutzereingabe. Das unberührte
Programmstandardland `DE` wird nur mit Herkunft `Default` zugelassen, nie mit
einer Erkennungsherkunft.

`JsonSettingsStoreRecoveryTests` prüft fehlende und beschädigte
`firmenvorlage.json` sowie den anschließenden ausdrücklichen Schreib- und
Ladevorgang. `CompanyTemplateSaveFlowTests` sichert die WPF-Verdrahtung:
Property-Changes, Reset, Navigation, Erzeugung und Abbruch rufen den neuen
Schreibweg nicht auf. Eine vorhandene Vorlage wird inline bestätigt, ein
identischer Kandidat wird nicht geschrieben und `MainViewModel` synchronisiert
nach Erfolg ausschließlich seinen Vorlagen-Snapshot.

`SellerDetectionTests` bildet die konservativen Mindestkombinationen als echte
PDFs nach. Abgedeckt sind der manuell gefundene Erstnutzerfall, ein
Einzelunternehmer ohne Rechtsform, ein zweispaltiges Layout mit Käufer oben und
links, eine Lieferanschrift, getrennte Seller-/Buyer-USt-IdNrn. sowie ein
ausdrücklicher Seller-Block. Eine bloße erste Adresse, zwei gleich starke Firmen
und mehrere gültige IBANs sind Negativfälle: Seller beziehungsweise eigene
Bankverbindung bleiben dann leer. Proposal-Tests sichern konkrete Werte,
Confidence, Evidenz und unveränderte PDF-Herkünfte.

## Buyer-Land, -USt-ID und -E-Mail

`BuyerDetectionTests` erzeugt echte ein- und zweispaltige Text-PDFs. Geprüft
werden ISO-Land und exakter deutscher Ländername, sechs Zeilen im Buyerblock,
unterschiedliche Seller-/Buyer-Steuer- und Mailangaben, ein vorgelagerter
Lieferblock sowie globale Kopf-/Fußangaben. Zwei plausible Buyerblöcke liefern
keine erfundene Zuordnung. Zwei unterschiedliche Werte desselben Zusatzfelds
leeren nur dieses Feld und lassen die übrige eindeutige Buyeranschrift stehen.

Die Validierungstests sichern bekannte VAT-Länderpräfixe einschließlich `EL`,
ein vom Buyerland abweichendes Präfix und die Pflichtangabe bei `AE` und `K`.
Die bisherige Seller-Formprüfung wird dabei ausdrücklich regressionsgesichert.
Quelltests für Schritt 2, Schritt 3 und den bestehenden `.eml`-Empfängerweg
ergänzen DraftPrefiller-, CII-Golden-Master-, E-Mail- und externe
Mustang-/veraPDF-Prüfungen. Die SET-Allowlist bleibt frei von Buyerfeldern.

## Abgeleitetes Fälligkeitsdatum

`DueDateDerivationTests` sichert ER-020-DUE-01 gegen den ursprünglichen
Lebenszyklusfehler ab: Aus `20.08.2026` und 14 Tagen entsteht zunächst
`03.09.2026`; übernimmt der DraftPrefiller danach das erkannte Rechnungsdatum
`09.06.2026`, muss die automatische Fälligkeit auf `23.06.2026` wechseln und
weiterhin die Herkunft `TemplateDefault` tragen.

Weitere Regressionen prüfen manuelle Rechnungsdatumsänderungen, erkannte und
manuelle Fälligkeiten, ein manuell geleertes Fälligkeitsfeld, das Löschen und
erneute Setzen des Rechnungsdatums, nicht positive Zahlungstage sowie Reset.
Der Zahlungsbedingungstext bleibt dabei unverändert. Origin-Matrixtests weisen
zusätzlich nach, dass `TemplateDefault` nur `Default` oder sich selbst ersetzen
darf und gegenüber erkannten oder manuellen Werten verliert.

Die Bereichsgrenzen werden ohne Clamping geprüft: `31.12.9999` plus 14 Tage
und ein normales Rechnungsdatum mit `int.MaxValue` Zahlungstagen ergeben kein
automatisches DueDate und keine Ausnahme. Ein gezielter Draft→Invoice→CII-Test
öffnet anschließend die erzeugte XML und bestätigt BT-9 `20260623` mit dem
Datumsformat `102`; der Writer bleibt unverändert.
