---
salida: 3-guias-de-una-pagina/3-Guia-para-el-jefe-municipal.pdf
titulo: Guía rápida para el jefe municipal
subtitulo: Asignar y dar seguimiento
sobretitulo: Farmacovigilancia
clase: guia
paginas: 1
pie: Lo marcado con (*) está por validar por los médicos del Instituto
---
## De un vistazo

En «**{{ menu.reportes }}**», tres pestañas llevan un número. Si están a cero, su municipio está al día.

| Pestaña | Qué hago |
|---|---|
| **{{ pestanas.sin_asignar }}** | Elijo un médico y pulso «{{ botones.asignar }}». Primero, los que tienen «{{ letreros.alarma }}» |
| **{{ pestanas.atrasados }}** | Llamo al médico. Si no puede, elijo a otro y pulso «{{ botones.reasignar }}» |
| **{{ pestanas.repetidos }}** | Leo los dos reportes y decido |
| **{{ pestanas.en_revision }}** y **{{ pestanas.cerrados }}** | Miro quién tiene cada uno, y consulto lo terminado |

## Antes de reasignar, llame

El médico puede tener la evaluación hecha y guardada en su equipo, sin enviar. Si el reporte cambia de manos, **ya no podrá enviarla**.

## ¿Es el mismo caso?

| Veo | Decido |
|---|---|
| Misma persona, misma vacuna y cuentan lo mismo | «**{{ botones.mismo }}**». El segundo se cierra. No se borra |
| Misma persona, pero otra vacuna u otra cosa | «**{{ botones.dos }}**» |
| No estoy seguro | «**{{ botones.dos }}**». Es peor perder un caso que revisarlo dos veces |

## Cuándo está atrasado (*)

| | Con señales de alarma | Los demás |
|---|---|---|
| Sin asignar | {{ cifras.horas_grave }} horas | 3 días |
| En manos de un médico | {{ cifras.horas_grave }} horas | {{ cifras.dias_normal }} días |

## Sin conexión

Asignar y decidir necesitan conexión. Si se corta, la pantalla lo dice y **no cambia nada**: repita cuando vuelva. Los médicos sí pueden seguir revisando sin ella.

## Mi semana

| Qué miro | Qué días | Quién lo mira si falto |
|---|---|---|
| {{ pestanas.sin_asignar }} | | |
| {{ pestanas.atrasados }} | | |
| {{ pestanas.repetidos }} | | |

**Añadir un médico:** «{{ menu.medicos }}». Le da un enlace y él pone su contraseña. No la escriba usted ni la apunte.
