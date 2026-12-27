---
salida: 1-para-quien-facilita/4-Clave-de-la-evaluacion.pdf
titulo: Clave de la evaluación
subtitulo: Solo para quien facilita
---
| | Pregunta | Respuesta | Por qué |
|---|---|---|---|
{% for p in evaluacion %}
| **{{ loop.index }}** | {{ p.pregunta }} | **{{ 'ABCD'[p.correcta - 1] }}.** {{ p.opciones[p.correcta - 1] }} | {{ p.porque }} |
{% endfor %}

## Cómo leer los resultados

- Sirve para mejorar el taller, no para calificar a nadie.
- Si falla más de la mitad en la 1 o en la 5, repita antes de cerrar: **lo escrito no se pierde**.
- Si falla más de la mitad en la 2 o en la 3, repita: **lo que no se sabe se deja en blanco**.

| Pregunta | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| Cuántas personas acertaron | | | | | | | |
