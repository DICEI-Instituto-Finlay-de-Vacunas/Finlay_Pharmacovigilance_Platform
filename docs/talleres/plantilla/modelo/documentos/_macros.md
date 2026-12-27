{% macro bloque(sesion, id) %}
{% set ns = namespace(desde=0) %}
{% for b in sesion.bloques %}
{% if b.id == id %}
## {{ b.titulo }} · minuto {{ ns.desde }} a {{ ns.desde + b.minutos }}
{% endif %}
{% set ns.desde = ns.desde + b.minutos %}
{% endfor %}
{% endmacro %}
{% macro horario(sesion) %}
| Minutos | Bloque | Qué se hace |
|---|---|---|
{% set ns = namespace(desde=0) %}
{% for b in sesion.bloques %}
| {{ ns.desde }}–{{ ns.desde + b.minutos }} | {{ b.titulo }} | {{ b.que }} |
{% set ns.desde = ns.desde + b.minutos %}
{% endfor %}
{% endmacro %}
