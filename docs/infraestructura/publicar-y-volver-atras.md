# Publicar una versión y volver atrás

## Qué se mueve al empujar a `main`

| Automatismo | Qué hace hoy |
| --- | --- |
| `.github/workflows/ci.yml` | Compila y prueba. No despliega nada |
| `.github/workflows/security.yml` | Busca paquetes vulnerables y secretos. No despliega nada |
| `.github/workflows/deploy-frontend.yml` | Solo si cambia `frontend/`. Sin los secretos de Cloudflare en este repositorio, se salta el despliegue y termina en verde |
| `render.yaml` | Solo actúa si alguien creó el servicio en Render desde este repositorio. En GitHub no consta ningún despliegue |
| Railway y Cloudflare del piloto | Se conectan desde sus propios paneles. En este repositorio no dejan rastro: hay que mirar allí qué repositorio y qué rama siguen |

Con `Database__AutoMigrate=true` la API cambia el esquema de la base al arrancar. **Antes de publicar una versión con
migraciones nuevas, haga una copia de la base.**

## Versiones

| Versión | Cambios de base de datos | Cómo volver atrás |
| --- | --- | --- |
| FV-08 (taller) | Ninguno. La web cambia: tutorial opcional y listas del personal. La instancia de práctica solo existe si se pide con `Demo__PracticePairs` en una base vacía | `git revert` de los commits y volver a publicar |
| FV-01 (`68ff634`) | Ninguno | `git revert` de los commits y volver a publicar |
| FV-05 | Migración `ProtectedDataAndSessions` y cifrado de los datos personales al primer arranque. Conserva los reportes, el rastro y las sesiones abiertas | Ver [abajo](#volver-a-antes-de-protecteddataandsessions) |
| FV-02, FV-03 y FV-04 | Migración `OptionalDataAndPendingNotices`: datos opcionales, avisos pendientes, constancia de quién aportó cada dato y los 168 municipios. Conserva los reportes existentes | Ver abajo |

### Volver a antes de `ProtectedDataAndSessions`

La versión anterior no sabe leer datos cifrados. Con el servidor parado y una copia hecha:

1. Descifrar. Quita también el candado del rastro:

   ```bash
   cd deploy && docker compose stop api && docker compose run --rm api descifrar-datos
   ```

2. Deshacer la migración, con la variable `ConnectionStrings__AppDbConnectionString` y las claves de `.env`:

   ```bash
   cd backend && dotnet ef database update OptionalDataAndPendingNotices --project Finlay.PharmaVigilance.Infrastructure --startup-project Finlay.PharmaVigilance.API
   ```

3. Publicar la versión anterior. Todos tienen que entrar otra vez; nada más se pierde.

Si se olvida el paso 1, el 2 se detiene **antes de tocar nada** con `Column 'faltan_datos_por_descifrar' cannot be null`.

Probado en MySQL 8.4 con una base de la versión anterior (16 reportes inventados): subir, bajar y abrirla con la versión
anterior. Las 72 consultas comparadas dan lo mismo en los tres momentos. En TiDB se probó subir.

### Volver a antes de `OptionalDataAndPendingNotices`

Antes hay que deshacer la anterior.

La versión anterior no sabe leer un reporte con datos "no informados". Por eso hay dos casos:

1. **Todavía no llegó ningún reporte nuevo.** Se deshace la migración y se publica la versión anterior:

   ```bash
   cd backend && dotnet ef database update InitialCreate --project Finlay.PharmaVigilance.Infrastructure --startup-project Finlay.PharmaVigilance.API
   ```

2. **Ya hay reportes nuevos.** La orden anterior se detiene **antes de tocar nada**, con el mensaje
   `Column 'hay_datos_no_informados' cannot be null`. Es a propósito: seguir obligaría a inventar datos. Lo correcto es
   arreglar la versión nueva. Si no hay más remedio, se guarda una copia con los reportes nuevos y se restaura la de
   antes de publicar en otra base.

Probado en MySQL 8.4 con 12 reportes de la versión anterior: subir, bajar y volver a subir los conserva iguales. En TiDB
(la base del piloto en línea) se probó subir.

### Antes de publicar FV-05 en un servidor que ya funciona

- El servidor **no arranca** con claves que falten, sean débiles o de ejemplo, ni con `Frontend__BaseUrl` en `http://`.
- Las imágenes pasan a .NET 10. Al construir se descargan solas.
- El primer arranque tarda un poco más: cifra lo guardado (unos 1000 datos por segundo).
- Quien use una contraseña de menos de 10 letras puede seguir entrando; la nueva norma vale al cambiarla.

### Variables que cambian

| Antes | Ahora |
| --- | --- |
| `MESSAGING_TRANSPORT`, `RABBITMQ_URL` | Ya no se usan. Los avisos pendientes viven en la base de datos |
| `WhatsApp__*` | Ya no se usa: mandaba mensajes vacíos |
| — | `Email__Smtp__Host`, `Port`, `User`, `Password`, `From`: correo propio. Si está vacío se usa EmailJS, y si tampoco hay, los avisos esperan |
| — | `Abuse__*` y `Limits__*`: [límites](../seguridad/limites.md). `Proxy__Hops` y `Proxy__Networks`: si hay más de un proxy delante |
| Orígenes escritos en el código | `Cors__AllowedOrigins`: **obligatoria** si la web y la API tienen dominios distintos, como en el piloto |
| — | `Email__Smtp__Security`: por defecto exige cifrado (`StartTls`) |
| — | `CUBA_TIME_ZONE`: solo si cambia el horario por decisión nacional |
| — | `VITE_PILOT_NOTICE` (al compilar la web): aviso de piloto en todas las pantallas |
