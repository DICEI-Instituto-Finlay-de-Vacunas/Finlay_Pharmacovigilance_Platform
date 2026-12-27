---
salida: 5-para-participantes/Hoja-de-opinion.pdf
titulo: Su opinión en un minuto
subtitulo: No escriba su nombre
clase: hoja
paginas: 1
---
{% for frase in ["Sé qué hace la aplicación y qué no hace.", "Podría usarla con ayuda de la guía.", "El ritmo del taller fue adecuado.", "Los ejercicios se parecen a mi trabajo."] %}
**{{ frase }}**

<div class="escala"><span>Nada de acuerdo</span><span>Poco</span><span>Bastante</span><span>Muy de acuerdo</span></div>

{% endfor %}

**¿A qué se dedica?** Marque lo que más se parezca.

<div class="escala"><span>[[Un oficio]]</span><span>[[Otro]]</span><span>[[Otro]]</span><span>Otra cosa</span></div>

**Lo más útil fue…** <span class="linea"></span><span class="linea"></span>

**Cambiaría…** <span class="linea"></span><span class="linea"></span>

**Me quedó la duda de…** <span class="linea"></span><span class="linea"></span>

Gracias. Deje la hoja boca abajo en la mesa de la salida.
