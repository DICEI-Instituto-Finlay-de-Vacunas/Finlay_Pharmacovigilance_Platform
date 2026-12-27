# Publicar una versión y volver atrás

## Qué se mueve al empujar a `main`

| Automatismo | Qué hace hoy |
| --- | --- |
| `.github/workflows/ci.yml` | Compila y prueba. No despliega nada |
| `.github/workflows/deploy-frontend.yml` | Solo si cambia `frontend/`. Sin los secretos de Cloudflare en este repositorio, se salta el despliegue y termina en verde |
| `render.yaml` | Solo actúa si alguien creó el servicio en Render desde este repositorio. En GitHub no consta ningún despliegue |
| Railway y Cloudflare del piloto | Se conectan desde sus propios paneles. En este repositorio no dejan rastro: hay que mirar allí qué repositorio y qué rama siguen |

Con `Database__AutoMigrate=true` la API cambia el esquema de la base al arrancar. **Antes de publicar una versión con
migraciones nuevas, haga una copia de la base.**

## Versiones

| Versión | Cambios de base de datos | Cómo volver atrás |
| --- | --- | --- |
| FV-01 (`68ff634`) | Ninguno | `git revert` de los commits y volver a publicar |
| FV-02, FV-03 y FV-04 | Migración `OptionalDataAndPendingNotices`: datos opcionales, avisos pendientes, constancia de quién aportó cada dato y los 168 municipios. Conserva los reportes existentes | Ver abajo |

### Volver a antes de `OptionalDataAndPendingNotices`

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

### Variables que cambian

| Antes | Ahora |
| --- | --- |
| `MESSAGING_TRANSPORT`, `RABBITMQ_URL` | Ya no se usan. Los avisos pendientes viven en la base de datos |
| `WhatsApp__*` | Ya no se usa: mandaba mensajes vacíos |
| — | `Email__Smtp__Host`, `Port`, `User`, `Password`, `From`: correo propio. Si está vacío se usa EmailJS, y si tampoco hay, los avisos esperan |
| — | `Abuse__*`: límites cuando no hay captcha. `CUBA_TIME_ZONE`: solo si cambia el horario por decisión nacional |
| — | `VITE_PILOT_NOTICE` (al compilar la web): aviso de piloto en todas las pantallas |
