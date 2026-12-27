# 0001 · Qué se guarda en el teléfono y por cuánto tiempo

- **Estado:** en uso desde enero de 2027. Revisada en FV-05: se mantiene, con los dos cambios marcados.

## El problema

La plataforma tiene que funcionar sin conexión y sin luz, así que hay que guardar datos de salud en el teléfono o el
ordenador. Muchos son compartidos: el teléfono de la abuela, el ordenador del policlínico.

## Lo que se decidió

| Qué | Dónde | Hasta cuándo |
| --- | --- | --- |
| Reporte a medias de una familia | Este navegador | Se envía, se borra a mano o pasan 7 días |
| Reporte terminado y sin enviar | Bandeja de salida | El servidor confirma. No caduca solo: borrarlo sería perderlo |
| Reporte enviado | Solo la fecha y el código, sin datos de la persona | 30 días |
| Reportes asignados al médico, para leerlos sin red | Este navegador | El médico sale de su cuenta, **entra otra persona en el mismo equipo** (nuevo) o pasan 7 días |
| Evaluación a medias del médico | Este navegador | La cierra, sale de su cuenta o pasan 7 días |
| Quién está trabajando | Nombre y rol. Ni la contraseña ni el permiso de acceso | Sale o pasan 7 días |

- La familia tiene el botón **Borrar lo guardado en este teléfono** en *Mis reportes*, y el formulario lo recuerda.
- El médico borra todo al pulsar **Salir**. Si tiene algo sin enviar, se le avisa antes.
- **Salir sin conexión** (nuevo) borra en el momento lo guardado y cierra la sesión del servidor en cuanto vuelve la red.
- Lo que un médico escribió y no llegó a enviarse no se borra cuando entra otra persona: sería perder su trabajo. Solo lo
  envía él, y caduca a los 7 días si es un borrador.
- Nunca se dice "enviado" sin la respuesta del servidor. Cada envío lleva una clave que nace con el borrador, y el
  servidor guarda una sola vez cada clave.
- La clave también sirve para añadir datos a un reporte ya enviado. Solo la tiene el teléfono que lo envió.

## Lo que no protege

Los datos no van cifrados en el teléfono: quien lo tenga desbloqueado y abra este navegador puede verlos. Cifrarlos con
una clave guardada en el mismo teléfono no lo evitaría, y pedir una contraseña a una familia va contra el segundo
principio. Se reduce el daño guardando poco y durante poco tiempo.

En una ventana privada, algunos navegadores no dejan guardar nada. La página funciona, pero lo escrito se pierde al cerrar.
