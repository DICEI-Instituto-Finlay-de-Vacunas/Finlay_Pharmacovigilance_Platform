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
| Encargo FV-01 | Ninguno | `git revert` de los commits y volver a publicar |
