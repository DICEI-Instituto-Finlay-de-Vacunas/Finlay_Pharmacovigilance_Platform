#!/usr/bin/env bash
# Crea .env con claves nuevas y el par de claves de las copias. No pisa nada que ya exista.
source "$(dirname "$0")/comun.sh"
umask 077
[ -e "$ENTORNO" ] && morir "deploy/$ENTORNO ya existe; no se toca. Cambiar sus claves deja datos sin leer (ver docs/infraestructura/custodia-claves.md)"

poner() { sed -i "s|^$1=.*|$1=$2|" "$ENTORNO"; }
cp .env.example "$ENTORNO"
poner MYSQL_ROOT_PASSWORD "$(openssl rand -hex 24)"
poner MYSQL_PASSWORD "$(openssl rand -hex 24)"
poner JWT_SECRET "$(openssl rand -hex 48)"
poner ENCRYPTION_AES_KEY "$(openssl rand -base64 32)"
poner ENCRYPTION_BLIND_KEY "$(openssl rand -base64 32)"

mkdir -p claves certificados
[ -e claves/copias-publica.pem ] || openssl req -x509 -newkey rsa:3072 -nodes -days 3650 -subj "/CN=Copias de Farmacovigilancia" \
  -keyout claves/copias-PRIVADA.pem -out claves/copias-publica.pem 2>/dev/null

cat <<FIN
Hecho. Ahora:
 1. Revise deploy/$ENTORNO: dirección, certificado, correo y copias.
 2. Guarde en dos sitios FUERA de este servidor:
      deploy/$ENTORNO
      deploy/claves/copias-PRIVADA.pem
    Sin ellos no se puede recuperar una copia.
 3. Cuando estén a salvo, quite la clave privada de este servidor. Para hacer copias basta la pública.
 4. Arranque:  docker compose up --build -d
FIN
