# Dependencias y secretos

## Vigilancia

`.github/workflows/security.yml` corre en cada cambio y **todos los lunes**, aunque nadie toque nada. Falla si hay:

- un paquete del servidor o de la web con una vulnerabilidad **crítica o alta**;
- un secreto en el código o en un commit nuevo.

Lo mismo, a mano:

```bash
dotnet list backend/Finlay.PharmaVigilance.sln package --vulnerable --include-transitive
```

```bash
cd frontend && npm audit --audit-level=high
```

```bash
docker run --rm -v "$PWD:/repo:ro" ghcr.io/gitleaks/gitleaks:v8.30.1 dir /repo --redact
```

**Si falla por un paquete:** actualizarlo, pasar las pruebas y publicar. Si no hay versión corregida, se anota abajo con
fecha de revisión.

**Si falla por un secreto:** darlo por perdido y cambiarlo **ya** donde se use. Después, quitarlo del código. Borrarlo de la
historia no sirve: el repositorio es público y alguien pudo copiarlo.

Las imágenes (.NET, Caddy, MySQL) se ponen al día al construir. Al menos una vez al mes, en el servidor:

```bash
cd deploy && docker compose build --pull && docker compose pull mysql && docker compose up -d --wait
```

## Estado al 27 de diciembre de 2026

| | Antes | Ahora |
| --- | --- | --- |
| Servidor: críticas y altas | 31 avisos (el mismo paquete cuenta en cada proyecto) | 0, tampoco medias |
| Web: críticas / altas | 3 / 11 | 0 / 0 |
| .NET | 8, sin soporte desde el 10 de noviembre de 2026 | 10, con soporte hasta noviembre de 2028 |
| Paquetes de la web sin usar | 37 | 0 |

## Lo que queda, con fecha

Se revisa el **31 de marzo de 2027**, o antes si aparece una corrección.

| Qué | Por qué se queda | Riesgo |
| --- | --- | --- |
| 4 avisos medios en `workbox-build` | Solo se usa al construir la web, no llega al servidor ni al teléfono. La versión corregida rompe el modo sin conexión | Bajo |
| Entity Framework Core 9 | El conector de MySQL (Pomelo) todavía no tiene versión para el 10. Sin avisos conocidos, pero Microsoft ya no la corrige | Medio: vigilarlo |
| Herramientas dentro de la imagen de MySQL y una biblioteca de Caddy | Vienen en la imagen oficial. La plataforma no las usa y la base no se ve desde fuera | Bajo |

## Claves de ejemplo

Fuera de desarrollo el servidor no arranca con claves que falten, sean cortas o hayan salido alguna vez en este
repositorio. El mensaje dice qué variable corregir, nunca su valor. Una cuenta con una contraseña publicada tampoco puede
entrar: tiene que poner otra.
