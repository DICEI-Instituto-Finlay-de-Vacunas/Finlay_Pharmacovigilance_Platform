{% import 'documentos/_macros.md' as m %}
---
salida: 1-para-quien-facilita/1-Guion-sesion-de-medicos.pdf
titulo: Guion de la sesión de médicos
subtitulo: {{ sesiones.medicos.minutos }} minutos, por parejas
---
## Objetivos

Al terminar, cada médico sabe:

1. **Explicar** a una familia que puede reportar sin conexión y sin la tarjeta.
2. **Revisar** un reporte con datos que faltan, sin inventar ninguno.
3. **Atender primero** el que tiene señales de alarma.
4. **Pasar** a la plataforma una hoja de papel.
5. **Seguir trabajando** cuando se va la luz o la conexión.

La idea que tiene que quedar: **lo escrito no se pierde, y lo que no se sabe se deja en blanco**. Si falta tiempo, sacrifique cualquier otra cosa antes que esa.

## Horario

{{ m.horario(sesiones.medicos) }}

Los jefes municipales se quedan {{ sesiones.jefes.minutos }} minutos más: siga con el otro guion.

!!! ojo "Lo que no se promete"
    La plataforma no diagnostica ni decide si la vacuna causó algo: eso lo hace el médico. No sustituye a las urgencias. No prometa a nadie en cuánto tiempo lo van a llamar: ese plazo no está confirmado.

--- salto ---

## Preparar la sala

### Unos días antes

<div class="casillas" markdown="1">

- Elija cómo entrarán a la **instancia de práctica**. Nunca use la plataforma real para el taller.
    - **Opción A, la recomendada.** La práctica está en un servidor de la institución con su propia dirección «https». Sirve para teléfonos y ordenadores. La prepara Informática.
    - **Opción B.** La práctica está en un portátil, y cada pareja trabaja en un portátil que también la tiene. No necesita ninguna red.
    - **Opción C.** Un solo portátil la tiene y los demás ordenadores entran por la red de la sala, sin internet. El navegador de cada equipo se abre con una orden especial. No sirve para teléfonos.
- Prepárela con internet, una vez, en cada equipo que la vaya a tener. Los pasos están en «Preparar la práctica».
- Compruebe el rótulo: **todas** las pantallas de la práctica dicen «{{ practica.rotulo }}». Si no lo ve, no es la práctica.
- Haga usted los cinco ejercicios con las soluciones al lado. Reserve una hora.
- Vuelva a empezar de cero antes de cada sesión, para que cada pareja encuentre sus casos.

</div>

### El mismo día, media hora antes

<div class="casillas" markdown="1">

- Abra la práctica en cada equipo y espere a que cargue. Desde ese momento se abre también sin conexión.
- Entre con «medico1» y compruebe que hay {{ cifras.por_revisar }} reportes en «{{ pestanas.por_revisar }}».
- Abra la presentación en el equipo del proyector. Pulse F para la pantalla completa y N para sus notas.
- Siéntese en la última fila. Si no lee la diapositiva, baje la luz de la sala o acerque el proyector.
- Reparta en cada puesto: la tarjeta de la pareja, los ejercicios, la hoja de {{ fichas.rosa.persona }} y la guía del médico.
- Tenga a mano, impresos: «El taller en papel» (uno por pareja), la evaluación, la opinión y este guion.
- Cargue los portátiles. Cargue también su teléfono: es su reloj si se va la luz.

</div>

### Cómo se corta la conexión en los ejercicios

| Cómo entran | Cortar | Volver a conectar |
|---|---|---|
| Teléfono (opción A) | Modo avión | Quitar el modo avión |
| Ordenador por la red de la sala (A o C) | Desconectar la wifi, o quitar el cable | Conectarla otra vez |
| Portátil con la práctica (B). En la C, corta a toda la sala | `docker compose -f compose.practica.yml stop web` | `docker compose -f compose.practica.yml start web` |

--- salto ---

{{ m.bloque(sesiones.medicos, 'bienvenida') }}

**En pantalla:** portada y objetivos.

!!! decir "Qué decir"
    «Hoy se va a ir la conexión varias veces, y a propósito. Quiero que lo vean aquí y no en el consultorio.»

    «Todo lo que van a ver es inventado: las personas, las vacunas y los teléfonos. Pueden equivocarse.»

**Pregunta para empezar:** «¿Cuándo fue la última vez que se quedaron sin luz a mitad de un trabajo? ¿Qué perdieron?» Recoja dos respuestas.

Forme las parejas. Quien menos use el ordenador se sienta al teclado.

{{ m.bloque(sesiones.medicos, 'cambia') }}

**En pantalla:** «Por qué se simplificó», «Lo que contesta la familia», «Qué se espera de cada quien» y la primera pregunta.

!!! decir "Qué decir"
    «En el encuentro preliminar nos dijeron que era demasiado rígido, y tenían razón. Una madre con un niño con fiebre no puede contestar {{ cifras.datos_antes }} preguntas.»

    «Ahora la familia cuenta lo mínimo. Lo que falta lo completa el médico, si hace falta y si se puede saber.»

**Preguntas esperables**

| Preguntan | Responda |
|---|---|
| ¿No nos llegará más trabajo? | Puede que lleguen más reportes, y con menos datos. A cambio, cerrar uno son cuatro toques, y nada es obligatorio salvo su evaluación. |
| ¿Y si la familia se equivoca? | Lo que contó no se cambia. Usted completa lo que falta, y queda anotado que lo aportó usted. |
| ¿Y si mandan bromas? | Hay límites contra los envíos en masa. Si duda de un reporte, llame. |
| ¿Quién ve los datos? | El jefe de vacunación del municipio y el médico que revisa. Queda registrado quién abre cada reporte. |
| ¿Funciona con mi teléfono? | Es una página: se abre con el navegador. Hay que haberla abierto una vez con conexión. |

{% for e in ejercicios if e.numero < 5 %}
{{ m.bloque(sesiones.medicos, 'ej' ~ e.numero) }}

**Objetivo:** {{ e.objetivo }}

**El corte:** {{ e.corte }} **Tiempo:** {{ e.minutos }} minutos de trabajo; el resto es para presentarlo y corregirlo.

{% if e.numero == 1 %}
!!! decir "Qué decir"
    «Pónganse en el lugar de una familia. Escriban solo lo que contó la madre. Si no lo dijo, no lo sabemos.»

**Qué enseñar:** el recorrido «El autorreporte». Después, que lo hagan ellos.

**Errores frecuentes**

- *Cortan la conexión antes de que la página cargue.* Tiene que abrirse una vez con conexión. Que conecten, abran, esperen y corten otra vez.
- *Eligen una vacuna de la lista «por probar».* Pregunte: ¿lo dijo la madre?
- *Creen que hay que esperar delante del teléfono.* No: se cierra y se vuelve a abrir más tarde.
- *Creen que se envía solo con la página cerrada.* No siempre. Por eso la pantalla dice «Abra esta página cuando la tenga».

{% elif e.numero == 2 %}
!!! decir "Qué decir"
    «Quien hace de madre contesta solo lo que le pregunten, y con las palabras de la tarjeta. Quien hace de médico escribe solo lo que ella sabe.»

**Qué enseñar:** el recorrido «Revisar un reporte». No diga qué campos van a quedar vacíos.

**Errores frecuentes**

- *Escriben «segunda dosis» porque la madre la nombró primero.* Es la trampa del ejercicio. Úsela al corregir.
- *Quieren rellenarlo todo antes de cerrar.* Solo hacen falta causalidad y relevancia.
- *Preguntan cuál es la causalidad correcta.* No la hay en este ejercicio. No opine usted: es criterio de cada médico.
- *Pulsan «{{ menu.salir }}» sin conexión.* La aplicación avisa de que lo pendiente se borra. Que elijan «Seguir aquí».

{% elif e.numero == 3 %}
!!! decir "Qué decir"
    «Hay un apagón en el municipio. Tienen dos reportes en la lista y un padre esperando. ¿Por dónde empiezan?»

**Qué enseñar:** nada antes. Al corregir, el recorrido «¿Repetidos?».

**Errores frecuentes**

- *Empiezan a escribir antes de llamar.* Pregunte qué necesita saber primero.
- *Marcan «Ingresado: Sí» porque está en el policlínico.* El padre dijo que todavía no lo sabe.
- *Deciden que es el mismo caso sin leer los dos reportes.* Mismo nombre no siempre es la misma persona.
- *Creen que un reporte repetido se borra.* No: se cierra como repetido y queda guardado.

{% else %}
!!! decir "Qué decir"
    «La hoja pregunta lo mismo y en el mismo orden que el teléfono. Pasarla son dos minutos.»

**Qué enseñar:** la hoja en blanco, que está al dorso de la guía de la familia.

**Errores frecuentes**

- *Ponen la fecha de hoy.* En la hoja dice «{{ fichas.rosa.cuando }}».
- *Rellenan el centro de vacunación porque «será el de aquí».* En la hoja está en blanco.
- *Dejan la hoja encima de la mesa.* Tiene datos de salud.

{% endif %}
**Resultado esperado:** {{ e.resultado }}

{% endfor %}
{{ m.bloque(sesiones.medicos, 'evaluacion') }}

Reparta la evaluación. Tres minutos para contestar, sin nombre, y cuatro para corregirla entre todos con la clave.

{{ m.bloque(sesiones.medicos, 'cierre') }}

Vuelva a lo que contaron al principio: ¿habrían perdido ese trabajo hoy? Reparta la hoja de opinión, que tampoco lleva nombre, y recójala boca abajo. Que se lleven la guía de una página.

## Si algo falla

!!! ojo "Regla general"
    No pierda más de tres minutos arreglando un equipo. Siente a esa pareja con otra, o dele «El taller en papel».

| Qué pasa | Qué hacer |
|---|---|
| **Falla el proyector** | Siga con este guion. Cada pareja abre la presentación en su equipo desde la memoria USB. Diga en voz alta el título de cada diapositiva. |
| **Se va la luz y hay portátiles con carga** | Siga. Es justo de lo que trata el taller. Baje el brillo de las pantallas. |
| **Se va la luz del todo** | Pase a «El taller en papel». Los tiempos son los mismos. |
| **La práctica no abre en un equipo** | Esa pareja usa la práctica interactiva («4-practica-interactiva»): solo necesita el navegador. |
| **No abre en ninguno** | Haga usted los ejercicios con los vídeos y el papel, y deje la práctica interactiva para casa. |
| **Una pareja no encuentra sus casos** | Está usando la cuenta de otra pareja, o ya los cerró. Dele las cuentas de una pareja libre. |
| **Vamos con retraso** | Quite el ejercicio 4 y reparta la guía. No quite el 2. |

## Después del taller

- Recoja las opiniones y cuente las respuestas. No busque quién escribió qué.
- Apague la práctica y borre sus datos. La orden está en «Preparar la práctica».
- **Si alguien necesitó ayuda para el autorreporte del ejercicio 1, apúntelo**: el defecto es del autorreporte, no de la persona.
- Apunte la fecha, cuántas personas vinieron y lo que no funcionó. No apunte nombres.
