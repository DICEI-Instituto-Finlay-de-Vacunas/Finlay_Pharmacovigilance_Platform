---
salida: 8-por-validar/Textos-de-salud-por-validar.pdf
titulo: Textos de salud por validar
subtitulo: Para los médicos del Instituto. Marque y corrija a mano.
pie: Pendiente de validar
clase: guia
paginas: 1
---
Estos textos los escribió el grupo de Ciencia de Datos. **Ninguno lo ha aprobado todavía un médico.** Hasta que se aprueben, las guías llevan al pie «por validar».

{% set textos = [
  ["Si es una urgencia, vaya primero al policlínico o al hospital, o llame al 104.", "Portada de la aplicación y guía de la familia"],
  ["Busque atención médica ahora mismo. Vaya al policlínico o al hospital más cercano, o llame al 104. El reporte puede esperar.", "Autorreporte, al marcar una señal de alarma"],
  ["Si sigue con señales de alarma, busque atención médica ahora mismo. Enviar este reporte no sustituye al médico.", "Autorreporte, después de enviar"],
  ["Si le cuesta respirar, convulsiona, se desmaya o se le hincha la cara: busque atención médica ahora mismo. La hoja puede esperar.", "Hoja de papel, al dorso de la guía de la familia"],
  ["Son señales de alarma: le cuesta respirar, convulsión, desmayo, cara hinchada. ¿Falta alguna, por ejemplo en bebés?", "Autorreporte, hoja de papel, vídeos y ejercicio 3"],
  ["Síntomas frecuentes: fiebre, dolor donde lo pincharon, hinchado o rojo donde lo pincharon, ronchas o picazón, vómitos, diarrea, llanto que no para, decaído o con mucho sueño, dolor de cabeza.", "Autorreporte y hoja de papel"],
  ["Se llama a la familia si hay señales de alarma, si pide que la llamen o si falta algo que cambia la evaluación (qué vacuna fue, cuándo, cómo está).", "Guía del médico, guion y presentación"],
  ["Ante una señal de alarma, lo primero es llamar para saber si ya atienden a la persona.", "Guía del médico, ejercicio 3, práctica interactiva y vídeo «Revisar un reporte»"],
  ["Plazos: 24 horas con señales de alarma y 7 días sin ellas; 3 días para asignar un reporte sin señales de alarma.", "Aplicación, guías del médico y del jefe, evaluación"],
  ["Si la familia no sabe qué vacuna fue, el reporte se acepta igual y el médico la averigua después.", "Todo el material"],
  ["Si hay duda entre un caso repetido y dos casos, se tratan como dos.", "Guía del jefe y ejercicio 3"],
] %}
| | Texto | Dónde sale | ¿Vale? |
|---|---|---|---|
{% for texto, sitio in textos %}
| **{{ loop.index }}** | {{ texto }} | {{ sitio }} | ☐&nbsp;Sí ☐&nbsp;No |
{% endfor %}

**Correcciones** <span class="linea"></span><span class="linea"></span>

**Revisado por** <span class="linea"></span>

La causalidad y la relevancia de los casos del taller no tienen respuesta correcta a propósito: el material no opina sobre ellas.
