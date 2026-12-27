---
salida: 1-para-quien-facilita/3-Clave-de-la-evaluacion.pdf
titulo: Clave de la evaluación
subtitulo: Solo para quien facilita
---
| | Pregunta | Respuesta | Por qué |
|---|---|---|---|
{% for p in evaluacion %}
| **{{ loop.index }}** | {{ p.pregunta }} | **{{ 'ABCD'[p.correcta - 1] }}.** {{ p.opciones[p.correcta - 1] }} | {{ p.porque }} |
{% endfor %}

La evaluación sirve para mejorar el taller, no para calificar a nadie.
