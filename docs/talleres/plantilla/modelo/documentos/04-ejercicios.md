---
salida: 5-para-participantes/Ejercicios.pdf
titulo: Ejercicios
subtitulo: Con {{ aplicacion.nombre }} abierto, por parejas
---
**El caso.** [[La situación, en dos frases.]] {{ taller.aviso_largo }}

{% for e in ejercicios %}
<div class="junto" markdown="1">

## {{ e.numero }}. {{ e.titulo }} · {{ e.minutos }} minutos

{{ e.objetivo }}

{% for p in e.pasos %}
{{ loop.index }}. {{ p }}
{% endfor %}

{% for p in e.preguntas %}
**{{ p }}** <span class="linea"></span>
{% endfor %}

!!! solucion "Así tiene que quedar"
    {{ e.resultado }}

**Si le sobra tiempo:** {{ e.si_sobra }}

</div>

{% endfor %}
