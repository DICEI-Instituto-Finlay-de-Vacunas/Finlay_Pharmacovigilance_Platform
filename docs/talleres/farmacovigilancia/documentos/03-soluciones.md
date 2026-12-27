---
salida: 1-para-quien-facilita/3-Soluciones.pdf
titulo: Soluciones
subtitulo: Solo para quien facilita. No la reparta antes de corregir.
clase: guia
---
Cada pareja empieza con {{ cifras.por_revisar }} reportes por revisar en la cuenta de médico y, en la de jefe, {{ cifras.sin_asignar }} sin asignar, {{ cifras.atrasados }} atrasado y {{ cifras.repetidos }} posible repetido.

{% for e in ejercicios %}
<div class="junto" markdown="1">

## Ejercicio {{ e.numero }}. {{ e.titulo }}

**Tiene que quedar así:** {{ e.resultado }}

{% for s in e.solucion %}
- {{ s }}
{% endfor %}

</div>
{% endfor %}

## Si alguien decide otra cosa

- **Causalidad y relevancia:** no se corrigen. Son criterio médico.
- **El orden en que preguntan a la madre:** da igual.
- **«{{ botones.dos }}» en el ejercicio 3:** es prudente si no leyeron los dos reportes. Pídales que los lean y vuelvan a pensarlo.
