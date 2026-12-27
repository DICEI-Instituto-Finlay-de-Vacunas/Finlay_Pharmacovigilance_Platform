{% import 'documentos/_macros.md' as m %}
---
salida: 5-para-participantes/Tarjetas-de-las-parejas.pdf
titulo: Tarjetas de las parejas
subtitulo: Recorte por la línea de puntos. Los papeles de la madre y del padre (páginas 3 y 4) no se enseñan a la pareja. Imprima los que hagan falta.
clase: guia
paginas: 4
---
<div class="tarjetas" markdown="1">
{% for n in range(1, practica.parejas + 1) %}
<div markdown="1">

### Pareja {{ n }}

| | |
|---|---|
| **Dirección** | {{ practica.direccion }} |
| **Médico** | medico{{ n }}@{{ practica.correo }} |
| **Jefe** | jefe{{ n }}@{{ practica.correo }} |
| **Contraseña** | {{ practica.clave }} |
| **Municipio** | {{ m.municipio(casos, municipios, n) }} |
| **Teléfono, ejercicio 1** | {{ m.telefono(n, 8) }} |
| **Teléfono, ejercicio 4** | {{ m.telefono(n, 9) }} |

</div>
{% endfor %}
</div>

--- salto ---

<div class="tarjetas" markdown="1">
{% for copia in range(4) %}
<div markdown="1">

### La madre de {{ fichas.lucia.persona }} · Ejercicio 2

| Si le preguntan | Conteste |
|---|---|
{% for p, r in fichas.lucia.sabe + fichas.lucia.no_sabe %}
| {{ p }} | {{ r }} |
{% endfor %}

De lo demás, diga: «No lo sé».

</div>
{% endfor %}
</div>

--- salto ---

<div class="tarjetas" markdown="1">
{% for copia in range(6) %}
<div markdown="1">

### El padre de {{ fichas.mateo.persona }} · Ejercicio 3

No se lo enseñe a su pareja.

| Si le preguntan | Conteste |
|---|---|
{% for p, r in fichas.mateo.sabe %}
| {{ p }} | {{ r }} |
{% endfor %}

De lo demás, diga: «No lo sé».

</div>
{% endfor %}
</div>
