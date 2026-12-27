# Copias y recuperación

## Cuánto se puede perder y cuánto se tarda en volver

| Qué pasa | Qué se pierde | Cuánto se tarda en volver |
| --- | --- | --- |
| Apagón o reinicio | **Nada** de lo confirmado | Unos 10 segundos desde que arranca Docker (medido), sin tocar nada |
| Se va internet | Nada: cada teléfono guarda lo suyo | Al volver la conexión |
| Se rompe el disco o se borra la base | Hasta **24 horas** de reportes y revisiones | 1 o 2 horas con otra máquina a mano (estimado) |
| Se pierde el edificio | Hasta 24 horas, **solo si la copia de fuera está puesta** | Lo que se tarde en tener otra máquina |
| Se pierden las claves | Ninguna copia se puede abrir | No se vuelve. Ver [custodia de claves](custodia-claves.md) |

## Cómo funciona

- `deploy/scripts/copia.sh` hace cada noche una copia de toda la base, la comprime y la cifra con una clave **pública**.
  Quien entre en el servidor no puede abrir las copias: la clave privada no está allí.
- Se conservan 14 días y la primera copia de cada mes durante 12 meses.
- Cada copia se lleva a un segundo sitio (`COPIAS_FUERA`) y se comprueba **allí** que llegó entera.
- Si a las 2:40 no había luz, la copia se hace cuando vuelve.

Instalarla:

```bash
sudo cp deploy/systemd/fv-copia.* /etc/systemd/system/ && sudo systemctl enable --now fv-copia.timer
```

## Cada semana, un minuto

`ultima-copia-correcta`, en la carpeta de copias, dice cuándo fue la última. Si tiene más de dos días, algo falla.

## Restaurar

En una máquina con Docker, el repositorio, el fichero `.env` guardado y la clave privada:

```bash
cd deploy && docker compose up -d --wait mysql
```

```bash
./scripts/restaurar.sh /ruta/fv-AAAAMMDD-HHMMSS.sql.gz.cms /ruta/copias-PRIVADA.pem
```

```bash
docker compose up --build -d
```

El script no escribe nunca sobre una base que ya tenga tablas. Al terminar muestra las filas de cada tabla; con
`./scripts/recuentos.sh` se comparan con las de otra base.

**Ensáyelo cada tres meses** en una base aparte, añadiendo un nombre al final:
`./scripts/restaurar.sh copia clave ensayo`.

## Lo que se probó (27 de diciembre de 2026, datos inventados)

| Prueba | Resultado |
| --- | --- |
| 400 reportes a la vez y dos cortes que matan de golpe todos los contenedores (`deploy/pruebas/apagon.py`) | 400 guardados, 0 perdidos, 0 repetidos, 400 avisos |
| Matar la API y MySQL con 328 avisos por enviar | 400 correos recibidos, ninguno perdido ni repetido |
| Matar Docker entero y arrancarlo sin ninguna otra orden | En pie a los 8 segundos, con los 400 reportes |
| Copia cifrada y restauración en una base vacía | 31 tablas con los mismos recuentos |
| Copia en otro **equipo** por SSH, y temporizador de systemd | **No probado**: aquí solo había una máquina. Sí se probó el segundo sitio como carpeta |
