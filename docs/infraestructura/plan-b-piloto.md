# Plan B: piloto con datos inventados el 29 de enero

Se activa si el **22 de enero** no hay un servidor adecuado. No se recoge ningún dato real hasta el traslado.

## Dónde

Primero, cualquier máquina del Instituto con esta misma instalación, aunque solo se vea desde dentro. Si no la hay, el
piloto en línea que ya existe, actualizado por quien lo administra.

## Cómo se ve que es un piloto

Un aviso fijo en **todas** las pantallas, también en la hoja de papel:

> **PILOTO · Datos inventados. No escriba datos de personas reales.**

En `deploy/.env`:

```text
AVISO_PILOTO=PILOTO · Datos inventados. No escriba datos de personas reales.
DATOS_INVENTADOS=true
DATOS_INVENTADOS_CLAVE=una contraseña para las cuentas de prueba
```

Después, `docker compose up --build -d`. En el piloto en línea la variable de compilación es `VITE_PILOT_NOTICE`.

## Pasos

| Fecha | Qué |
| --- | --- |
| 22 ene | Se decide. Se avisa a quienes participan de que todo es inventado |
| 25–28 ene | Instalación con el aviso. Se comprueba en un teléfono que se ve en todas las pantallas |
| 29 ene | Empieza el piloto con guiones inventados |
| Al llegar el servidor | Traslado |

## Traslado al servidor definitivo

**Los datos del piloto no se trasladan**: son inventados y se quedan atrás. Se empieza con una base vacía.

1. Instalar en el servidor nuevo con [deploy/README.md](../../deploy/README.md) y **claves nuevas**. `AVISO_PILOTO` vacío y
   `DATOS_INVENTADOS=false`.
2. Crear el administrador, los catálogos reales y los jefes municipales.
3. Hacer una copia, restaurarla en una base de ensayo y comparar recuentos.
4. Enviar un reporte inventado, cerrarlo y anotar su código para que nadie lo cuente como real.
5. Comprobar desde un teléfono con datos móviles.
6. En el piloto, cambiar el aviso por la dirección nueva y mantenerlo 30 días.
7. Apagar el piloto y borrar sus bases y sus claves, tras confirmar que nadie escribió datos reales. **Si alguien los
   escribió**, no se borran sin decidir antes qué hacer con ellos.
