{% import 'documentos/_macros.md' as m %}
{% set e = ejercicios[4] %}
---
salida: 1-para-quien-facilita/2-Guion-sesion-de-jefes.pdf
titulo: Guion de la sesión de jefes municipales
subtitulo: {{ sesiones.jefes.minutos }} minutos más, después de la sesión de médicos
clase: guia
paginas: 2
---
## Objetivos

Al terminar, cada jefe municipal sabe:

1. **Ver de un vistazo** qué está sin asignar, qué está atrasado y qué parece repetido.
2. **Reasignar** el reporte de un médico que no puede atenderlo.
3. **Organizar** su seguimiento de cada semana.

{{ m.horario(sesiones.jefes) }}

Use los mismos equipos y las mismas parejas. Cada pareja entra con su cuenta de jefe.

{{ m.bloque(sesiones.jefes, 'j_inicio') }}

**En pantalla:** el recorrido «Lo que ve el jefe municipal».

!!! decir "Qué decir"
    «Tres pestañas llevan un número. Si los tres están a cero, su municipio está al día.»

| Pestaña | Qué hay | Qué se hace |
|---|---|---|
| **{{ pestanas.sin_asignar }}** | Lo que acaba de llegar | Elegir un médico y pulsar «{{ botones.asignar }}» |
| **{{ pestanas.atrasados }}** | Lo que pasó de {{ cifras.dias_normal }} días, o de {{ cifras.horas_grave }} horas con señales de alarma. También lo que lleva varios días sin asignar | Llamar al médico y, si no puede, «{{ botones.reasignar }}» |
| **{{ pestanas.en_revision }}** | Lo que ya tiene médico | Mirar quién lo tiene |
| **{{ pestanas.cerrados }}** | Lo terminado | Consultar |
| **{{ pestanas.repetidos }}** | Parejas de reportes que se parecen | Leer los dos y decidir |

{{ m.bloque(sesiones.jefes, 'ej5') }}

**Objetivo:** {{ e.objetivo }}

**El corte:** {{ e.corte }} **Tiempo:** {{ e.minutos }} minutos de trabajo.

!!! decir "Qué decir"
    «El médico no es descuidado: está sin luz. Antes de quitarle un reporte, llámenlo.»

**Errores frecuentes**

- *Reasignan sin llamar.* El médico puede tener la evaluación guardada en su equipo, y ya no podrá enviarla.
- *Creen que el aviso de «no hay conexión» rompió algo.* No cambió nada. Se repite.
- *Dan todo al mismo médico.* Que miren en «{{ pestanas.en_revision }}» cuántos tiene cada uno.

**Resultado esperado:** {{ e.resultado }}

{{ m.bloque(sesiones.jefes, 'j_seguimiento') }}

Que cada pareja escriba en la guía del jefe qué día de la semana va a mirar cada pestaña. Propuesta para discutir:

| Cuándo | Qué mirar |
|---|---|
| Cada día | «{{ pestanas.sin_asignar }}», primero los que tienen «{{ letreros.alarma }}» |
| Cada día | «{{ pestanas.atrasados }}» |
| Dos veces por semana | «{{ pestanas.repetidos }}» |
| Después de un apagón largo | Llamar a los médicos afectados antes de reasignar |

**Pregunta para la sala:** «Si ustedes se quedan sin luz tres días, ¿quién mira la lista?» La plataforma no lo resuelve por ellos: que acuerden un sustituto.

{{ m.bloque(sesiones.jefes, 'j_cierre') }}

**Preguntas esperables**

| Preguntan | Responda |
|---|---|
| ¿Cómo añado a un médico? | En «{{ menu.medicos }}». Se le da un enlace para que él ponga su contraseña. |
| Un reporte es de otro municipio, ¿qué hago? | De momento, atenderlo igual: todavía no se puede pasar de un municipio a otro. Está apuntado. |
| ¿Puedo ver lo que escribió la familia? | Sí, y queda registrado que lo abrió. |
| ¿Puedo sacar una lista para una reunión? | Todavía no. Está apuntado para más adelante. |

Reparta la hoja de opinión. **Si se va la luz**, el ejercicio 5 está en «El taller en papel»; lo demás se hace hablando, con la guía del jefe en la mano.
