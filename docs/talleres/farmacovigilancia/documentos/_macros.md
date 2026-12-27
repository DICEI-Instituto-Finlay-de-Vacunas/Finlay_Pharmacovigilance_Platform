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
{% macro municipio(casos, municipios, pareja) %}{% set id = casos.firstMunicipality + pareja - 1 %}{% for p in municipios %}{% for m in p.municipalities %}{% if m[0] == id %}{{ m[1] }}{% endif %}{% endfor %}{% endfor %}{% endmacro %}
{% macro telefono(pareja, final) %}5000{{ '%02d' % pareja }}{{ '%02d' % final }}{% endmacro %}
