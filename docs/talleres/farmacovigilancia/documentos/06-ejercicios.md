---
salida: 5-para-participantes/Ejercicios.pdf
titulo: Ejercicios
subtitulo: Por parejas, en la instancia de práctica
---
**Su tarjeta** dice qué cuentas, qué municipio y qué teléfono usa su pareja. La clave y la dirección también están ahí.

**Tres reglas.** Escriba solo lo que alguien le contó. Si no se sabe, se deja en blanco. Cuando se vaya la conexión, siga trabajando.

{% for e in ejercicios %}
<div class="junto" markdown="1">

## {{ e.numero }}. {{ e.titulo }} · {{ e.minutos }} minutos

**{{ e.con }}.** {{ e.caso }}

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
