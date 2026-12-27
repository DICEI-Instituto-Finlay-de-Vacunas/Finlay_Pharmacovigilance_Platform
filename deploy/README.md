# Instalar en un servidor

Una máquina con Docker, `git` y `openssl`. Todo queda en un solo dominio: la web, la API y la base de datos.

## Primera vez

```bash
git clone https://github.com/DICEI-Instituto-Finlay-de-Vacunas/Finlay_Pharmacovigilance_Platform.git /opt/farmacovigilancia && cd /opt/farmacovigilancia/deploy
```

```bash
./scripts/preparar.sh
```

Crea `.env` con claves nuevas y dice qué guardar **fuera** del servidor. Antes de seguir, edite en `.env`:

- `SITIO` y `URL_PUBLICA`: el dominio. Sin HTTPS la plataforma no funciona sin conexión, salvo en `localhost`.
- `CERTIFICADO`: si la institución da los ficheros, póngalos en `certificados/` y quite el comentario de esa línea.
- `SMTP_*`: el correo. Exige conexión cifrada. `COPIAS_FUERA`: el segundo sitio de las copias.

```bash
docker compose up --build -d --wait
```

```bash
./scripts/crear-administrador.sh
```

Faltan los catálogos y los jefes municipales, desde la web, y el temporizador de
[copias](../docs/infraestructura/copias-y-recuperacion.md).

## Después de un apagón

Nada. Docker levanta todo solo si está activado al arrancar (`sudo systemctl enable docker`).

## Actualizar

```bash
./scripts/copia.sh && git pull && docker compose up --build -d --wait
```

La API cambia el esquema de la base al arrancar. Cómo volver atrás:
[publicar-y-volver-atras.md](../docs/infraestructura/publicar-y-volver-atras.md).

Cuba puede cambiar el horario por decisión nacional. La hora sale de los datos de zona horaria de la imagen: se ponen al
día con `docker compose build --pull`. Si la decisión llega antes, use `CUBA_TIME_ZONE` (por ejemplo `Etc/GMT+4`).

## Servidor sin internet

Construya en otro equipo y lleve las imágenes en una memoria:

```bash
docker compose build && docker save farmacovigilancia-api:local farmacovigilancia-web:local mysql:8.4 | gzip > fv-imagenes.tar.gz
```

```bash
docker load < fv-imagenes.tar.gz && docker compose up -d --no-build --wait
```

## Ver qué pasa

```bash
docker compose ps
```

```bash
docker compose logs --tail 100 api
```

Si la API no arranca, ahí dice qué variable de `.env` hay que corregir. Los registros no llevan datos de personas.

## Probar un apagón

Solo en una instalación de prueba con `DATOS_INVENTADOS=true` y los límites `LIMITE_REPORTES_HORA`, `LIMITE_REPORTES_HORA_TOTAL` y `LIMITE_PETICIONES_MINUTO` altos:

```bash
python3 pruebas/apagon.py http://localhost .env
```
