---
salida: 6-en-papel/El-taller-en-papel.pdf
titulo: El taller en papel
subtitulo: Para seguir si se va la luz. Un juego por pareja.
clase: guia
paginas: 2
---
**Cómo se usa.** Los mismos ejercicios y los mismos tiempos. Lo que harían en la pantalla, háganlo en estas hojas. Quien hace de familia usa los papeles de las tarjetas.

## Ejercicio 1. Reportar sin conexión

Una persona es la familia y la otra apunta. Rellene la **hoja de papel** en blanco (al dorso de la guía de la familia) con esto:

> {{ ejercicios[0].caso }}

**¿Qué diría la pantalla sin conexión, y qué hace la familia para que se envíe?** <span class="linea"></span>

## Ejercicio 2. Revisar con datos que faltan

{% macro reporte(c) %}
| Lo que contó la familia | |
|---|---|
| **Persona** | {{ c.person }}, {{ (c.ageMonths // 12) ~ ' años' if c.ageMonths >= 24 else c.ageMonths ~ ' meses' }}, {{ 'mujer' if c.gender == 'Female' else 'hombre' }} |
| **Qué le pasa** | {{ (c.get('warningSigns', []) + c.events) | join(', ') }} |
| **Con sus palabras** | «{{ c.narrative }}» |
| **Vacuna** | {{ c.get('vaccine', 'No sabe cuál') }}, {{ 'puesta hace ' ~ c.vaccinatedDaysAgo ~ (' día' if c.vaccinatedDaysAgo == 1 else ' días') if c.get('vaccinatedDaysAgo') else 'hace unos días' }} |
{% endmacro %}
{{ reporte(casos.cases[0]) }}

Pregunte a la madre y complete **solo lo que ella sabe**. Donde no lo sepa, escriba «{{ letreros.no_informado }}».

| Dato | Lo que averigüé | Dato | Lo que averigüé |
|---|---|---|---|
| Vacuna | | Dosis | |
| Lote | | Lugar del cuerpo | |
| Fecha | | Alergias | |
| Carné de identidad | | Cómo está ahora | |

**Su evaluación** (es su criterio, no hay una respuesta correcta): <span class="linea"></span>

## Ejercicio 3. Un caso grave y un posible repetido

Tiene en su lista el reporte de {{ casos.cases[0].person }} y este. **¿Cuál atiende primero, y por qué?** <span class="linea"></span>

{{ reporte(casos.cases[1]) }}

**¿Qué hace antes de escribir nada?** Hágalo con su pareja. <span class="linea"></span>

| Dato | Lo que averigüé |
|---|---|
| Fue a urgencias | |
| Ingresado | |

Ahora, como jefe municipal. ¿Cuentan lo mismo de la misma persona?

| | Primero | Segundo |
|---|---|---|
| **Persona** | {{ casos.cases[2].person }}, {{ casos.cases[2].ageMonths }} meses | {{ casos.cases[3].person }}, {{ casos.cases[3].ageMonths }} meses |
| **Vacuna** | {{ casos.cases[2].vaccine }} | {{ casos.cases[3].vaccine }} |
| **Teléfono** | El mismo en los dos | El mismo en los dos |
| **Qué contaron** | «{{ casos.cases[2].narrative }}» | «{{ casos.cases[3].narrative }}» |

**Decido:** ☐ {{ botones.mismo }}   ☐ {{ botones.dos }}   **Porque:** <span class="linea"></span>

## Ejercicio 4. Pasar una hoja de papel

Con la hoja de {{ fichas.rosa.persona }} delante, dicte a su pareja lo que escribiría en cada pantalla. **¿Qué dejan en blanco?** <span class="linea"></span>

## Ejercicio 5. Reasignar un reporte atrasado

{{ reporte(casos.cases[4]) }}

Lo tiene «colega» desde hace unos once días. **¿A quién llama primero, y qué le pregunta?** <span class="linea"></span>

**¿Qué hace si no contesta?** <span class="linea"></span>
