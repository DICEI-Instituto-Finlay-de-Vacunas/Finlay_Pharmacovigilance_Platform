#!/usr/bin/env bash
# Restaura una copia en una base VACÍA y muestra cuántas filas tiene cada tabla.
#   ./scripts/restaurar.sh copia.sql.gz.cms clave-PRIVADA.pem [base]
# Sin tercer dato usa "farmacovigilancia". Nunca escribe sobre una base con tablas.
[ $# -ge 2 ] || { echo "uso: restaurar.sh copia.sql.gz.cms clave-PRIVADA.pem [base]" >&2; exit 1; }
copia=$(realpath "$1") clave=$(realpath "$2") base=${3:-farmacovigilancia}
source "$(dirname "$0")/comun.sh"
[ -f "$copia" ] && [ -f "$clave" ] || morir "no encuentro la copia o la clave"
[[ "$base" =~ ^[A-Za-z0-9_]+$ ]] || morir "nombre de base no válido"

if [ -f "$copia.sha256" ]; then (cd "$(dirname "$copia")" && sha256sum -c --quiet "$(basename "$copia").sha256"); fi
tablas=$(sql -e "select count(*) from information_schema.tables where table_schema='$base'" </dev/null)
[ "$tablas" = 0 ] || morir "la base \"$base\" ya tiene $tablas tablas. Elija otra o vacíela usted a mano"

sql -e "create database if not exists \`$base\` character set utf8mb4 collate utf8mb4_0900_ai_ci" </dev/null
openssl cms -decrypt -binary -inform DER -in "$copia" -inkey "$clave" | gunzip | sql "$base"
echo "Restaurada en \"$base\". Filas por tabla:"
recuentos "$base"
