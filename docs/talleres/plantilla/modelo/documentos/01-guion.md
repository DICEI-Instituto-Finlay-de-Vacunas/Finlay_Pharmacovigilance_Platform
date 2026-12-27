{% import 'documentos/_macros.md' as m %}
---
salida: 1-para-quien-facilita/1-Guion-del-facilitador.pdf
titulo: Guion del facilitador
subtitulo: Sesión de {{ sesiones.larga.minutos }} minutos, con un ordenador para cada pareja
---
## Objetivos

Al terminar, cada participante sabe:

1. [[Un objetivo que se pueda comprobar: empiece por un verbo.]]
2. [[Otro.]]

La idea que tiene que quedar: **[[una sola frase]]**.

## Horario

{{ m.horario(sesiones.larga) }}

!!! ojo "Lo que no se promete"
    [[Qué no hace {{ aplicacion.nombre }}. Cópielo de su declaración de uso previsto y no lo suavice.]]

--- salto ---

## Preparar la sala

<div class="casillas" markdown="1">

- Instale {{ aplicacion.nombre }} ({{ aplicacion.version }}) y ábralo una vez en cada equipo.
- Haga usted los ejercicios, con las soluciones al lado.
- Copie el kit en cada equipo y compruebe que «index.html» se abre sin red.
- Siéntese en la última fila: ¿se lee la diapositiva?
- Imprima las hojas de los participantes, y un juego de reserva.
- Compruebe los enchufes.

</div>

### Qué necesita conexión

| Qué | ¿Internet? | Alternativa |
|---|---|---|
| Presentación, práctica y hojas | No | Están en la memoria USB |
| [[Lo que la necesite]] | [[Sí o no]] | [[Qué se hace si falla]] |

{% for b in sesiones.larga.bloques %}
{{ m.bloque(sesiones.larga, b.id) }}

**En pantalla:** [[qué diapositivas]]

!!! decir "Qué decir"
    «[[Dos o tres frases, como las diría en voz alta.]]»

**Preguntas esperables:** [[la pregunta, y su respuesta corta]]

{% endfor %}

<div class="junto" markdown="1">

## Si algo falla

| Qué falla | Qué hace |
|---|---|
| El proyector | Cada pareja abre la presentación en su equipo. Diga el número de la diapositiva. |
| La luz | Siga con las hojas en papel: ejercicios, guía y evaluación. |
| La aplicación en un equipo | Junte a esa pareja con otra, o póngala con la práctica interactiva. |
| Falta tiempo | Quite [[el bloque menos importante]]. No quite la evaluación ni la opinión. |

</div>
