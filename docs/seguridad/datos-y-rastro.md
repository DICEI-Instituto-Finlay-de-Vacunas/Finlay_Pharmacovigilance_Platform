# Dónde están los datos, cómo se protegen y quién los vio

## En el camino

- Del teléfono al servidor, HTTPS. Fuera de desarrollo, el servidor **no arranca** si `Frontend__BaseUrl` empieza por
  `http://`, salvo en el propio equipo.
- A la base, si está en otra máquina, siempre cifrado. En `deploy/` está en la misma y no se ve desde fuera.
- El correo solo sale por una conexión cifrada: lleva los enlaces de las cuentas.

## En la base

Quien consiga una copia de la base, sin las claves, ve que hubo un reporte, no de quién.

| Cifrado (AES-256-GCM) | Sin cifrar, y por qué |
| --- | --- |
| Nombre, carné, dirección, teléfono y correo de la persona | Edad, sexo, municipio y fechas: hacen falta para los paneles |
| Nombre, carné, teléfono, correo y registro de quien avisa | Vacuna, lote y síntoma: son los que se cuentan |
| El relato, las descripciones, los antecedentes, las alergias y los medicamentos | El código del reporte |
| Resultados de laboratorio y los datos añadidos después | Nombre de usuario y correo del personal: hacen falta para entrar |
| Carné de los médicos y los valores de antes y después del rastro | |

- **Buscar sigue igual.** Por nombre o teléfono se compara dentro de los reportes de ese médico o ese municipio. Con 4800
  reportes tarda 0,2 segundos.
- Lo que ya estaba guardado se cifra solo la primera vez que arranca esta versión.
- Las contraseñas no se guardan, solo su huella. Las sesiones, igual.
- Las claves están en `.env`, fuera de la base y de las copias: [custodia de claves](../infraestructura/custodia-claves.md).
- Las copias van además cifradas enteras: [copias y recuperación](../infraestructura/copias-y-recuperacion.md).

## En el teléfono y en el ordenador

Qué se guarda, cuánto tiempo y cómo se borra: [decisión 0001](../decisiones/0001-datos-en-el-telefono.md).

## En los registros del servidor

Dicen qué pasó y con qué código de reporte. **Nunca** nombres, teléfonos, síntomas, contraseñas ni sesiones: de un error se
escribe el tipo y el lugar, no su texto, y de una dirección se quita lo que se buscaba. Hay una prueba automática que lo
comprueba.

## El rastro

Queda anotado **quién, qué y cuándo**:

- Abrir un reporte (también cuando el equipo del médico lo guarda para leerlo sin conexión). Varias veces en diez minutos
  cuentan como una.
- Añadir, cambiar o borrar cualquier dato, asignar, evaluar y cerrar.
- Entrar, salir, fallar la contraseña, cambiarla, pedir un enlace para otra persona y borrar una cuenta.

Mirar una lista no se anota. El administrador lo ve al final de cada reporte: *Quién vio o cambió este reporte*. Dice qué
dato cambió, no su valor.

**No se puede cambiar desde la plataforma.** El programa lo rechaza y la propia base también, con un candado. Quien
administra el servidor sí podría quitar ese candado: por eso importan las copias en otro sitio. TiDB, la base del piloto en
línea, no admite el candado; allí solo lo impide el programa.
