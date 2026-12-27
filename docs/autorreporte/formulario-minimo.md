# El formulario mínimo: qué se pide y por qué

Hasta siete respuestas en tres pantallas. Todo lo demás se ofrece después de enviar y es opcional.

| Lo que se pide | Criterio de reporte válido (ICH E2D) | Qué pasa si no lo sabe |
| --- | --- | --- |
| 1. Qué le pasa | Evento adverso | Puede escribirlo con sus palabras |
| 2. Qué vacuna fue | Producto sospechoso | "No sé cuál". La vacuna queda por averiguar |
| 3. Cuándo se la pusieron | — (ayuda a valorar la relación) | "Hace unos días" o "No me acuerdo" |
| 4. Nombre o iniciales | Persona afectada identificable | Bastan las iniciales |
| 5. Edad | Persona afectada identificable | Aproximada |
| 6. Sexo | Persona afectada identificable | "Prefiero no decirlo" |
| 7. Teléfono o correo | Notificador identificable | Sin esto no se puede enviar: nadie podría llamar |

- **"Prefiero que me llamen"** reduce el reporte a un nombre y un teléfono.
- **El municipio** se pregunta, pero es opcional. Sin él, el reporte lo reparte el administrador.
- Lo que nadie dijo se guarda como "no informado". "Hace unos días" se guarda así, sin inventar una fecha.
- El servidor solo exige el contacto. No rechaza un reporte por ningún otro dato que falte.

La guía [ICH E2D(R1)](https://www.ema.europa.eu/en/documents/scientific-guideline/ich-e2dr1-guideline-post-approval-safety-data-definitions-standards-management-reporting-individual-case-safety-reports_en.pdf)
pide cuatro cosas: persona afectada, notificador, evento y producto sospechoso. Con iniciales, edad o sexo basta para
identificar a la persona. Se consultó un resumen; el texto de la sección 2.2 conviene leerlo entero.

## Por validar con los expertos del Instituto

1. **"No sé cuál" fue la vacuna**: ¿vale como producto sospechoso hasta que el médico lo averigüe?
2. **Las señales de alarma** (le cuesta respirar, convulsión, desmayo, cara hinchada): ¿son estas? ¿Falta alguna, por
   ejemplo en bebés?
3. **Los textos** "Busque atención médica ahora mismo" y "llame al 104". Están marcados en el código con
   `PENDIENTE DE VALIDAR`.
4. **La lista de síntomas** en lenguaje de la calle y su correspondencia con el catálogo.
5. **La encuesta oficial 84-30-2** del sistema de vacunación: ¿qué datos suyos debe completar el médico después?
6. **Los plazos**: hoy un caso con señales de alarma vence a las 24 horas y los demás a los 7 días.

## Antes y después

| | Antes (`f5a2a58`) | Ahora |
| --- | --- | --- |
| Datos obligatorios | 23, más una casilla y el captcha | 7. Con "Prefiero que me llamen", 2 |
| Pantallas | 5 | 3 |
| ¿Se puede sin la tarjeta de vacunación? | No | Sí |
| ¿Se puede sin conexión? | No | Sí |
| Datos que se descargan | 239 KB | 110 KB |
| Tiempo hasta poder escribir, 3G lenta | 15,9 s | 6,4 s |
| Tiempo para rellenarlo | Unos 10 minutos (estimado) | Unos 2 minutos (estimado). Lo medirá la [observación](guion-de-observacion.md) |

Medido el 27 de diciembre de 2026 en un Moto G4 simulado, primera visita, 400 kbit/s y 2 s de espera por petición.
Después de abrirse, la página guarda en segundo plano unos 340 KB sin comprimir para funcionar sin conexión.

## Para más adelante

La **foto de la tarjeta** no se incluyó. Es un dato personal más, gasta datos móviles y obliga a guardar imágenes con
garantías. Se propone para FV-07, reducida en el teléfono y subida solo con wifi o si la persona lo acepta.
