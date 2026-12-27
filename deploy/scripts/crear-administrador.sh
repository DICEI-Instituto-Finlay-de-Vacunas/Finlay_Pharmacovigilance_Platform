#!/usr/bin/env bash
# Crea el primer administrador sin abrir el registro al público: lo hace una segunda API que solo
# escucha en este servidor y que se quita al terminar.
source "$(dirname "$0")/comun.sh"
read -rp "Usuario (sin espacios): " usuario
read -rp "Correo: " correo
read -rp "Teléfono: " telefono
read -rsp "Contraseña (mínimo 10, con mayúscula, minúscula, número y signo): " clave; echo
for dato in "$usuario" "$correo" "$telefono" "$clave"; do
  [ -n "$dato" ] || morir "no puede quedar nada vacío"
  [[ "$dato" != *[\"\\]* ]] || morir 'no use comillas dobles ni barras invertidas'
done

trap 'docker stop -t 2 fv-alta-administrador >/dev/null 2>&1 || true' EXIT
compose run --rm -d --name fv-alta-administrador --publish 127.0.0.1:5199:5137 -e Setup__AllowAdminRegistration=true api >/dev/null
for _ in $(seq 60); do curl -sf http://127.0.0.1:5199/health >/dev/null && break; sleep 1; done
respuesta=$(printf '{"userName":"%s","email":"%s","phoneNumber":"%s","password":"%s"}' "$usuario" "$correo" "$telefono" "$clave" \
  | curl -s -w '\n%{http_code}' -H 'Content-Type: application/json' --data-binary @- http://127.0.0.1:5199/api/Authentication/register/admins)
[ "${respuesta##*$'\n'}" = 200 ] || morir "${respuesta%$'\n'*}"
echo "Administrador creado."
