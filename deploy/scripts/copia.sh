#!/usr/bin/env bash
# Copia diaria: comprimida, cifrada con la clave pública y llevada fuera del servidor.
source "$(dirname "$0")/comun.sh"
umask 077
carpeta=$(leer COPIAS_CARPETA); dias=$(leer COPIAS_DIAS); meses=$(leer COPIAS_MESES); fuera=$(leer COPIAS_FUERA)
[[ "$carpeta" == /?* ]] || morir "COPIAS_CARPETA tiene que ser una ruta completa"
[[ "$dias" =~ ^[1-9][0-9]*$ && "$meses" =~ ^[0-9]+$ ]] || morir "revise COPIAS_DIAS y COPIAS_MESES"
[ -f claves/copias-publica.pem ] || morir "falta deploy/claves/copias-publica.pem"
mkdir -p "$carpeta"

# Una sola copia a la vez.
exec 9>"$carpeta/.en-curso"; flock -n 9 || morir "ya hay otra copia en marcha"

copia="$carpeta/fv-$(date +%Y%m%d-%H%M%S).sql.gz.cms"
trap 'rm -f "${copia:?}.parcial"' EXIT

compose exec -T mysql sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" exec mysqldump -uroot --single-transaction --quick --routines --set-gtid-purged=OFF --default-character-set=utf8mb4 farmacovigilancia' </dev/null \
  | gzip | openssl cms -encrypt -binary -stream -aes-256-cbc -outform DER -out "$copia.parcial" claves/copias-publica.pem
[ "$(stat -c %s "$copia.parcial")" -gt 2000 ] || morir "la copia salió vacía"
mv "$copia.parcial" "$copia"
(cd "$carpeta" && sha256sum "$(basename "$copia")" > "$(basename "$copia").sha256")
sync

# Se conservan los últimos días y la primera copia de cada mes. Solo se tocan ficheros con
# nuestro nombre, y si faltara algún dato el script se detiene en vez de borrar.
corte_dias=$(date -d "-$dias days" +%Y%m%d); corte_meses=$(date -d "-$meses months" +%Y%m)
declare -A visto=()
for f in $(ls "$carpeta" | grep -E '^fv-[0-9]{8}-[0-9]{6}\.sql\.gz\.cms$' | sort); do
  dia=${f:3:8}; mes=${dia:0:6}
  if [ -z "${visto[$mes]:-}" ]; then visto[$mes]=1; [ "$mes" -ge "$corte_meses" ] && continue; fi
  [ "$dia" -ge "$corte_dias" ] || rm -f "${carpeta:?}/${f:?}" "${carpeta:?}/${f:?}.sha256"
done

if [ -n "$fuera" ]; then
  if [[ "$fuera" == *:* ]]; then
    rsync -a --timeout=120 "$copia" "$copia.sha256" "$fuera/"
    # Se comprueba allí, no aquí: lo que importa es que se pueda leer en el otro sitio.
    ssh -o BatchMode=yes "${fuera%%:*}" "cd '${fuera#*:}' && sha256sum -c --quiet '$(basename "$copia").sha256'"
  else
    [ -d "$fuera" ] || morir "la carpeta de fuera ($fuera) no está montada; la copia local sí se hizo"
    cp "$copia" "$copia.sha256" "$fuera/" && (cd "$fuera" && sha256sum -c --quiet "$(basename "$copia").sha256")
  fi
else
  echo "AVISO: COPIAS_FUERA está vacío. Si se pierde este servidor, se pierden también las copias." >&2
fi

date -Iseconds > "$carpeta/ultima-copia-correcta"
echo "Copia correcta: $copia ($(du -h "$copia" | cut -f1))"
