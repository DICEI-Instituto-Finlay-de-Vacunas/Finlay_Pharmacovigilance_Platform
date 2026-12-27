---
salida: 5-para-participantes/Evaluacion.pdf
titulo: Evaluación
subtitulo: Cinco minutos. No escriba su nombre.
clase: hoja
---
Marque una respuesta en cada pregunta.

{% for p in evaluacion %}
{{ loop.index }}. **{{ p.pregunta }}**
{% for o in p.opciones %}
    - {{ 'ABCD'[loop.index0] }}. {{ o }}
{% endfor %}

{% endfor %}
