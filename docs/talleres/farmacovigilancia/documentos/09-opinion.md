---
salida: 5-para-participantes/Hoja-de-opinion.pdf
titulo: Su opinión en un minuto
subtitulo: No escriba su nombre
clase: hoja
paginas: 1
---
{% for frase in ["Sabría qué hacer si se va la conexión a mitad de una revisión.", "Podría revisar un reporte mañana, con ayuda de la guía.", "El ritmo del taller fue adecuado.", "Los ejercicios se parecen a mi trabajo."] %}
**{{ frase }}**

<div class="escala"><span>Nada de acuerdo</span><span>Poco</span><span>Bastante</span><span>Muy de acuerdo</span></div>

{% endfor %}

**¿Cuál es su trabajo?** Marque lo que más se parezca.

<div class="escala"><span>Médico</span><span>Jefe municipal</span><span>Enfermería</span><span>Otra cosa</span></div>

**Lo más útil fue…** <span class="linea"></span><span class="linea"></span>

**Cambiaría de la plataforma…** <span class="linea"></span><span class="linea"></span>

**Me quedó la duda de…** <span class="linea"></span><span class="linea"></span>

Gracias. Deje la hoja boca abajo en la mesa de la salida.
