#!/usr/bin/env bash
#
# Beschafft die externen Prüfwerkzeuge für die Gegenprüfung.
#
# Die Anwendung selbst braucht diese Werkzeuge nicht, um zu laufen – sie führt
# ihre eigenen Prüfungen immer durch (siehe docs/TESTING.md).
# In der CI ist die Gegenprüfung dagegen verpflichtend, weil nur sie belegt,
# dass die eigene Regelimplementierung mit der Norm übereinstimmt.
#
# Alles wird gepinnt und mit Prüfsumme verifiziert. Es wird nichts ungeprüft
# ausgeführt.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
TOOLS_DIR="${ROOT_DIR}/tools"

# --- Gepinnte Versionen und Prüfsummen -------------------------------------
# Mustangproject CLI: Apache-2.0. Enthält das CEN-Schematron für EN 16931
# und veraPDF für die PDF/A-Prüfung. Bezug über Maven Central.
MUSTANG_VERSION="2.24.0"
MUSTANG_URL="https://repo1.maven.org/maven2/org/mustangproject/Mustang-CLI/${MUSTANG_VERSION}/Mustang-CLI-${MUSTANG_VERSION}.jar"
MUSTANG_SHA256="e4904ffa0afdce3f5836dceb927c440a05ed5d60386fdd37e17a4b2f7652edbf"
MUSTANG_JAR="${TOOLS_DIR}/mustang/Mustang-CLI-${MUSTANG_VERSION}.jar"

# KoSIT-Validator: Apache-2.0. Offizielles Prüfwerkzeug der Herausgeberin der
# XRechnung, dazu die Prüfregeln der gültigen Fassung 3.0 (ER-040-XML-01).
# Nur für Entwicklung und CI; nichts davon wird ausgeliefert.
KOSIT_VERSION="1.6.3"
KOSIT_URL="https://github.com/itplr-kosit/validator/releases/download/v${KOSIT_VERSION}/validator-${KOSIT_VERSION}-standalone.jar"
KOSIT_SHA256="799e64befca97d4080e03608c80b85dd5a5ecc5f4ae4f35d1116ec2855b9a7c9"
KOSIT_JAR="${TOOLS_DIR}/kosit/validator-${KOSIT_VERSION}-standalone.jar"
KOSIT_CONFIG_VERSION="2026-08-31"
KOSIT_CONFIG_NAME="xrechnung-3.0.2-validator-configuration-${KOSIT_CONFIG_VERSION}"
KOSIT_CONFIG_URL="https://github.com/itplr-kosit/validator-configuration-xrechnung/releases/download/v${KOSIT_CONFIG_VERSION}/${KOSIT_CONFIG_NAME}.zip"
KOSIT_CONFIG_SHA256="2530cd107c414511c5d0462ec10f886910395abfca820db82e83d70bf01221a8"
KOSIT_CONFIG_ZIP="${TOOLS_DIR}/kosit/${KOSIT_CONFIG_NAME}.zip"
KOSIT_CONFIG_DIR="${TOOLS_DIR}/kosit/${KOSIT_CONFIG_NAME}"

log() { printf '  %s\n' "$*"; }

verify_sha256() {
    local file="$1" expected="$2" actual
    actual="$(sha256sum "${file}" | cut -d' ' -f1)"
    if [[ "${actual}" != "${expected}" ]]; then
        echo "FEHLER: Prüfsumme von ${file} stimmt nicht." >&2
        echo "  erwartet: ${expected}" >&2
        echo "  erhalten: ${actual}" >&2
        rm -f "${file}"
        exit 1
    fi
    log "Prüfsumme bestätigt."
}

# Lädt eine Datei, falls sie fehlt, und prüft sie in jedem Fall.
fetch() {
    local name="$1" url="$2" target="$3" expected="$4"

    if [[ -f "${target}" ]]; then
        log "${name} liegt bereits vor."
    else
        log "Lade ${name} ..."
        # Absagen wie 429 und abgerissene Verbindungen wiederholt curl mit
        # wachsender Pause, zusammen gut zwei Minuten lang.
        curl --fail --silent --show-error --location --max-time 600 \
            --retry 7 --retry-all-errors \
            --output "${target}.part" "${url}"
        mv "${target}.part" "${target}"
    fi

    verify_sha256 "${target}" "${expected}"
}

echo "Externe Prüfwerkzeuge beschaffen"

if ! command -v java >/dev/null 2>&1; then
    echo "FEHLER: Keine Java-Laufzeit gefunden. Mustang benötigt Java 11 oder neuer." >&2
    exit 1
fi
log "Java gefunden: $(java -version 2>&1 | head -n1)"

mkdir -p "${TOOLS_DIR}/mustang" "${TOOLS_DIR}/kosit"

fetch "Mustang ${MUSTANG_VERSION}" "${MUSTANG_URL}" "${MUSTANG_JAR}" "${MUSTANG_SHA256}"
fetch "KoSIT-Validator ${KOSIT_VERSION}" "${KOSIT_URL}" "${KOSIT_JAR}" "${KOSIT_SHA256}"
fetch "XRechnung-Prüfregeln ${KOSIT_CONFIG_VERSION}" \
    "${KOSIT_CONFIG_URL}" "${KOSIT_CONFIG_ZIP}" "${KOSIT_CONFIG_SHA256}"

# Immer frisch aus dem geprüften Archiv, damit keine veränderten Regeln
# liegen bleiben.
rm -rf "${KOSIT_CONFIG_DIR}"
mkdir -p "${KOSIT_CONFIG_DIR}"
if command -v unzip >/dev/null 2>&1; then
    unzip -q "${KOSIT_CONFIG_ZIP}" -d "${KOSIT_CONFIG_DIR}"
elif [[ -n "${SYSTEMROOT:-}" ]]; then
    # Der Windows-Agent der CI hat kein unzip. Das mit Windows gelieferte tar
    # liest ZIP; das tar aus der Git Bash kann das nicht, daher der volle Pfad.
    "$(cygpath -u "${SYSTEMROOT}")/System32/tar.exe" \
        -xf "$(cygpath -m "${KOSIT_CONFIG_ZIP}")" -C "$(cygpath -m "${KOSIT_CONFIG_DIR}")"
else
    echo "FEHLER: unzip fehlt; die XRechnung-Prüfregeln lassen sich nicht entpacken." >&2
    exit 1
fi

if [[ ! -f "${KOSIT_CONFIG_DIR}/scenarios.xml" ]]; then
    echo "FEHLER: Die XRechnung-Prüfregeln enthalten keine scenarios.xml." >&2
    exit 1
fi

# Kurzer Funktionsnachweis: Ein Werkzeug, das sich nicht starten lässt, ist
# für die Gegenprüfung wertlos – das soll hier auffallen und nicht erst im Test.
if ! java -jar "${MUSTANG_JAR}" --help >/dev/null 2>&1; then
    echo "FEHLER: Mustang lässt sich nicht ausführen." >&2
    exit 1
fi
log "Mustang ist einsatzbereit."

if ! java -jar "${KOSIT_JAR}" --help >/dev/null 2>&1; then
    echo "FEHLER: Der KoSIT-Validator lässt sich nicht ausführen." >&2
    exit 1
fi
log "KoSIT-Validator ist einsatzbereit."

cat > "${TOOLS_DIR}/versions.env" <<EOF
# Automatisch erzeugt von build/fetch-validators.sh – nicht von Hand ändern.
MUSTANG_VERSION=${MUSTANG_VERSION}
MUSTANG_JAR=${MUSTANG_JAR}
KOSIT_VERSION=${KOSIT_VERSION}
KOSIT_CONFIG_VERSION=${KOSIT_CONFIG_VERSION}
EOF

echo "Fertig. Versionen in tools/versions.env."
