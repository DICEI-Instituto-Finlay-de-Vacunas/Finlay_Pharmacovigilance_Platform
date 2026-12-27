---
salida: 1-para-quien-facilita/0-Preparar-la-practica.pdf
titulo: Preparar la práctica
subtitulo: Para quien instala. Hace falta internet una sola vez.
clase: guia
paginas: 2
---
La instancia de práctica es la misma aplicación, con **su propia base de datos, sus propias claves y su propia dirección**. No comparte nada con la plataforma real. Todas sus pantallas llevan arriba: «{{ practica.rotulo }}».

Este material se hizo con la versión **{{ version.commit }}** de la plataforma ({{ version.fecha }}).

## En un portátil (opciones B y C)

Necesita Docker y una copia del repositorio. Desde su carpeta:

```
docker compose -f compose.practica.yml up --build -d --wait
```

Abra **{{ practica.direccion }}**. Vienen preparadas {{ practica.parejas }} parejas; para otro número, ponga antes `PAREJAS=20` (máximo 40).

| Para… | Orden |
|---|---|
| **Empezar de cero**, antes de cada sesión | `docker compose -f compose.practica.yml down -v` y otra vez la primera |
| **Cortar la conexión** a toda la sala | `docker compose -f compose.practica.yml stop web` |
| **Volver a conectar** | `docker compose -f compose.practica.yml start web` |
| **Apagarla y borrar sus datos** al terminar | `docker compose -f compose.practica.yml down -v` |

`down -v` borra solo la base de la práctica. Fíjese en que la orden diga **compose.practica.yml**.

### Llevarla a otro portátil sin internet

En el que ya la tiene, y con una memoria USB de más de 1 GB:

```
docker save -o practica.tar farmacovigilancia-practica-api farmacovigilancia-practica-web mysql:8.4
```

En el otro, con Docker instalado y la carpeta del repositorio copiada:

```
docker load -i practica.tar
```

```
docker compose -f compose.practica.yml up -d --wait
```

## Que entren otros ordenadores por la red de la sala (opción C)

Los navegadores solo dejan trabajar sin conexión en direcciones «https». Para la práctica, abra Chrome o Edge en cada ordenador con esta orden, y con el número del portátil que la tiene en lugar de `192.168.1.10`:

```
chrome --user-data-dir=practica --unsafely-treat-insecure-origin-as-secure=http://192.168.1.10:8090 http://192.168.1.10:8090
```

Abre una ventana aparte, que no toca la configuración normal del navegador. **Úsela solo para la práctica** y ciérrela al terminar. En Windows, `chrome` se escribe con su ruta completa, entre comillas.

Sin esa orden, el autorreporte sale en blanco. No es un fallo de la práctica: le falta el «https».

## En un servidor de la institución (opción A)

Es la única que sirve para los teléfonos. Pida a Informática **una máquina distinta de la real**, con su dirección y su certificado, por ejemplo `practica.ejemplo.cu`. Se instala con `deploy/README.md`, y en `deploy/.env` se cambian estas líneas:

```
AVISO_PILOTO={{ practica.rotulo }}
DATOS_INVENTADOS=true
DATOS_INVENTADOS_CLAVE=una contraseña para el taller
PRACTICA_PAREJAS={{ practica.parejas }}
```

Después, en `taller.yaml`, escriba la dirección y la contraseña en «practica» y vuelva a generar las tarjetas: `python ../plantilla/generar.py . documentos`.

!!! ojo "Antes de la sesión, compruebe"
    El rótulo se ve en la portada. Con «medico1» hay {{ cifras.por_revisar }} reportes; con «jefe1», {{ cifras.sin_asignar }} sin asignar, {{ cifras.atrasados }} atrasado y {{ cifras.repetidos }} posible repetido. Al cortar la conexión, la página se vuelve a abrir.

## Qué necesita conexión

| Qué | ¿Internet? | ¿Red de la sala? |
|---|---|---|
| Preparar la práctica por primera vez | Sí | — |
| Los cinco ejercicios, opción B | No | No |
| Los cinco ejercicios, opciones A y C | No, si el servidor está en la misma red | Sí |
| Presentación, práctica interactiva y vídeos | No | No |
