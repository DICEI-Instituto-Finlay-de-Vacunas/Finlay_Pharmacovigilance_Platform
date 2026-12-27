# Informe de seguridad · enero de 2027

Una página. Qué se revisó antes de guardar datos de salud y qué riesgos quedan. Revisado el 27 de diciembre de 2026 en una
instalación propia con datos inventados.

| Qué | Cómo está | Cómo se comprobó |
| --- | --- | --- |
| [Accesos](accesos.md) | Las 64 acciones, con su rol y su límite | Una prueba recorre la tabla entera: sin sesión, con cada rol, con pases caducados o falsos y con datos ajenos |
| [Dependencias](dependencias-y-secretos.md) | Ninguna crítica ni alta | Análisis en cada cambio y cada lunes |
| [Secretos](dependencias-y-secretos.md) | Ninguno en el código. No arranca con claves de ejemplo | Búsqueda automática y prueba de arranque |
| [Sesiones y cuentas](accesos.md#sesiones-y-cuentas) | Espera tras 10 fallos, sesiones que se cortan en el momento, recuperar la contraseña | Pruebas del servidor y en navegador |
| [Límites](limites.md) | Pensados para muchas familias con la misma dirección | Pruebas; el teléfono espera y no pierde nada |
| Entradas y salidas | Tamaño máximo, errores sin detalles, solo carga lo suyo | 3816 peticiones absurdas: ninguna enseñó detalles internos; las 2 que daban error 500 se corrigieron |
| [Datos y registros](datos-y-rastro.md) | Datos personales cifrados en la base; registros sin datos | Una prueba lee toda la base y todo el registro buscándolos |
| [Rastro](datos-y-rastro.md#el-rastro) | Quién vio, cambió o cerró cada reporte. No se puede cambiar | Pruebas, también intentando cambiarlo en la base |
| [Restauración](../infraestructura/copias-y-recuperacion.md) | Copia de 71 504 filas restaurada en 2,6 segundos | Mismos recuentos y mismo contenido en las 31 tablas |

Todo lo que garantizaban FV-03 y FV-04 sigue pasando sus pruebas: el autorreporte sin conexión, en tres pantallas.
Las familias no tienen ningún paso nuevo.

## Riesgos que quedan

| Riesgo | Qué se propone | Quién | Cuándo |
| --- | --- | --- | --- |
| Claves usadas durante el desarrollo | Cambiarlas todas al instalar el servidor definitivo | Richard | Antes de FV-06 |
| Los datos del teléfono no van cifrados | Asumirlo: guardar poco y poco tiempo. [Por qué](../decisiones/0001-datos-en-el-telefono.md) | Richard | Decidir |
| Las claves viven en el mismo servidor que los datos | Disco cifrado, sabiendo que tras un apagón alguien tendría que escribir la clave | Informática | Con el servidor |
| El administrador entra solo con contraseña y lo ve todo | Segundo paso para esa cuenta | Equipo | FV-07 |
| Quien administra el servidor podría alterar el rastro | Copia diaria fuera de su alcance | Informática | Con el servidor |
| No se ha decidido cuánto tiempo se guardan los reportes y el rastro | Fijarlo con la norma cubana | Institución | Antes de datos reales |
| El captcha no se ha probado con claves reales | Probarlo en la instalación definitiva | Equipo | FV-06 |
| Nadie ajeno al equipo ha intentado entrar | Pedir una revisión externa | Institución | Antes de abrir al público |
| Excepciones de dependencias | [Lista con fecha](dependencias-y-secretos.md#lo-que-queda-con-fecha) | Equipo | 31 de marzo de 2027 |
