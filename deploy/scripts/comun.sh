# Lo comparten todos los scripts de esta carpeta.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."
ENTORNO="${ENTORNO:-.env}"

morir() { echo "ERROR: $*" >&2; exit 1; }
leer() { # valor de una variable del fichero .env, sin ejecutarlo
  [ -f "$ENTORNO" ] || morir "falta deploy/$ENTORNO (créelo con ./scripts/preparar.sh)"
  sed -n "s/^$1=//p" "$ENTORNO" | tail -1
}
compose() { docker compose --env-file "$ENTORNO" -f compose.yml "$@"; }
# La clave va por el entorno del contenedor: no aparece en la lista de procesos.
sql() { compose exec -T mysql sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" exec mysql -uroot --default-character-set=utf8mb4 -N "$@"' sh "$@"; }

# Filas de cada tabla de una base, para comparar una copia con el original.
recuentos() {
  local base="$1" tablas
  tablas=$(sql -e "select table_name from information_schema.tables where table_schema='$base' and table_type='BASE TABLE' order by table_name" </dev/null)
  for t in $tablas; do echo "select '$t', count(*) from \`$base\`.\`$t\`;"; done | sql
}
