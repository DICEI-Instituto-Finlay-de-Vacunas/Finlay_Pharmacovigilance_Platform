---
salida: 3-guias-de-una-pagina/1-Guia-para-la-familia-con-hoja-de-papel.pdf
titulo: ¿Algo no va bien después de una vacuna?
subtitulo: Cuéntelo. Son unos dos minutos y no hay que registrarse.
sobretitulo: Farmacovigilancia
clase: cartel
paginas: 1
pie: Texto de salud por validar por los médicos del Instituto
dorso: capturas/hoja-en-blanco.pdf
---
!!! ojo "Si es una urgencia"
    Vaya primero al policlínico o al hospital, o llame al **104**. El reporte puede esperar.

## Con el teléfono

<div class="lados" markdown="1">
<div markdown="1">

1. **Entre en la dirección** o apunte la cámara al cuadro.
2. **Marque lo que pasa** y qué vacuna fue.
3. **Pulse «{{ botones.enviar }}»** y anote el código.

</div>
{% if direccion %}
<div class="qr"><img src="{{ qr(direccion) }}" alt="Código para abrir la página"><strong>{{ direccion | replace('https://', '') }}</strong></div>
{% else %}
<div class="qr"><div class="hueco">Aquí va el código de la dirección</div>Dirección: <span class="linea"></span></div>
{% endif %}
</div>

## ¿No lo sabe? No pasa nada

- **No hace falta la tarjeta.** «{{ letreros.no_se }}» y «{{ letreros.no_me_acuerdo }}» también valen.
- **¿No puede escribir ahora?** Pulse «{{ botones.llamen }}»: solo pide un nombre y un teléfono.

## ¿Se fue la conexión? Siga

- Si ya había abierto la página, funciona igual. Al terminar dirá «**{{ letreros.guardado }}**».
- Cuando tenga conexión, **abra la página otra vez** y se envía. Dirá «**Enviado**».

## ¿No hay luz ni teléfono?

Rellene **la hoja que está al dorso** y désela a su médico de la familia.

## Después

Un médico lee lo que contó. Si necesita saber algo más, le llama. Con el código puede ver cómo va.
