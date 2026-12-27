---
salida: 1-para-quien-facilita/2-Soluciones.pdf
titulo: Soluciones
subtitulo: Solo para quien facilita. No la reparta antes de corregir.
clase: guia
---
{% for e in ejercicios %}
## Ejercicio {{ e.numero }}. {{ e.titulo }}

{% for s in e.solucion %}
- {{ s }}
{% endfor %}

**Así tiene que quedar:** {{ e.resultado }}

{% endfor %}
