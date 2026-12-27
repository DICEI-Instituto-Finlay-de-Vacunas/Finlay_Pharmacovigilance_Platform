# Custodia de claves

Ningún valor está en el repositorio. Los crea `deploy/scripts/preparar.sh` en el servidor.

| Clave | Para qué sirve | Si se pierde | Si alguien la roba | Cómo se cambia |
| --- | --- | --- | --- | --- |
| `ENCRYPTION_AES_KEY` | Cifra el carné de quien notifica | **Esos carnés no se leen nunca más** | Puede leerlos si además tiene la base | Hay que volver a cifrar los datos. Hoy no hay herramienta: **no la cambie** sin prepararla |
| `ENCRYPTION_BLIND_KEY` | Busca un carné sin descifrarlo | Dejan de encontrarse los anteriores | Puede comprobar si un carné está | Igual que la anterior |
| Clave privada de las copias | Abre las copias | **Ninguna copia sirve** | Lee toda la base de cualquier copia | Se crea otro par. Las copias viejas siguen necesitando la vieja |
| `JWT_SECRET` | Firma las sesiones | Se crea otra; todos entran de nuevo | Puede hacerse pasar por cualquiera: **cambiarla ya** | Otro valor en `.env` y `docker compose up -d` |
| `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD` | Base de datos, sin acceso desde fuera | Se ponen otras desde el servidor | Lee la base si ya está dentro del servidor | `ALTER USER` en MySQL y después `.env` |
| `SMTP_PASSWORD` | Enviar avisos | Se pide otra a Informática | Envía correos en nuestro nombre | Informática y `.env` |
| `CAPTCHA_API_KEY` | Comprobar el captcha | Se crea otra | Poco daño | En el panel del servicio y `.env` |
| Certificado HTTPS | Dominio seguro | Se pide otro | Puede suplantar la página | Informática. Apuntar la fecha en que caduca |
| Contraseña del administrador | Gestiona cuentas y catálogos | La recupera quien tenga el servidor | Ve todos los reportes | Crear otro administrador y borrar el anterior |

## Quién y dónde

| | Persona | Dónde la guarda |
| --- | --- | --- |
| Custodio 1 | 【nombre】 | Sobre cerrado en 【caja fuerte o armario con llave】 |
| Custodio 2 | 【nombre, de otro local】 | Gestor de contraseñas o memoria cifrada |
| En el servidor | `deploy/.env`, solo lo lee su dueño (permiso 600) | Sin la clave privada de las copias |

Se guardan siempre juntos: el fichero `.env` y `copias-PRIVADA.pem`. Uno sin el otro no basta para recuperarse.

## Reglas

1. Nunca por correo, WhatsApp ni en una captura. En persona o por un gestor de contraseñas.
2. Cuando alguien deja el equipo: cambiar `JWT_SECRET`, su acceso SSH y su cuenta.
3. Cada vez que se cambia una, se actualizan los dos sitios el mismo día.
4. Cada tres meses, en el ensayo de restauración, se comprueba que los custodios las encuentran.
