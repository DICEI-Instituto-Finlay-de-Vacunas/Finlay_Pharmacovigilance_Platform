# Plantilla de talleres

Con esta carpeta se hace el material completo de un taller: guion, presentación interactiva, práctica que se corrige sola, hojas para imprimir, evaluación, hoja de opinión, vídeos y una carpeta lista para una memoria USB. Todo sale de unos pocos archivos de texto y se rehace con una orden.

No depende de ninguna aplicación ni de ningún repositorio. Copie la carpeta `plantilla/` entera donde haga falta.

## Montar un taller en otro repositorio

1. Copie `plantilla/` a ese repositorio, por ejemplo a `Material/Talleres/plantilla/`.
2. Instale lo necesario (abajo) y compruebe que funciona:

   ```bash
   python plantilla/pruebas/probar.py
   ```

3. Cree el taller con su nombre, sus colores y su logotipo:

   ```bash
   python plantilla/nuevo_taller.py Farmacovigilancia --nombre "Taller de Farmacovigilancia" --lema "Una frase con la idea" --organizacion "Quién lo organiza" --principal "#1D4ED8" --claro "#93C5FD" --logo logo.svg
   ```

4. Escriba lo que está entre dobles corchetes, `[[así]]`. Empiece por `taller.yaml`.
5. Genere el kit. Al final le dice cuántos textos faltan:

   ```bash
   python plantilla/generar.py Farmacovigilancia
   ```

6. Abra `Farmacovigilancia/kit/index.html`.

## Qué hace falta

- Python 3.11 o posterior, con `pip install -r plantilla/requirements.txt`.
- Node 18 o posterior, con Playwright y su Chromium: `npm install -g playwright` y `npx playwright install chromium`.
- `pdfinfo`, del paquete `poppler-utils`. Para los vídeos, también `ffmpeg`.

Las letras (Space Grotesk, Inter y JetBrains Mono) están en `fuentes/`, con su licencia.

## Qué es cada archivo de un taller

| Archivo | Qué contiene | Qué sale de él |
|---|---|---|
| `taller.yaml` | Nombre, colores, logotipo, horarios, cifras y nombres de las pantallas | Entra en todo lo demás |
| `documentos/*.md` | Guion, soluciones, ejercicios, guías, evaluación, clave y opinión | Un PDF cada uno |
| `ejercicios.yaml`, `evaluacion.yaml` | Los ejercicios y las preguntas, una sola vez | Hojas, soluciones, clave y diapositivas |
| `presentacion.yaml` | Las diapositivas y sus notas | HTML, PDF y PPTX |
| `practica.yaml` | Los ejercicios que se corrigen solos | HTML |
| `capturas.yaml` (opcional) | Qué pantallas se fotografían y dónde se pulsa | `capturas/` |
| `videos.yaml` (opcional) | Qué se hace y qué se lee en cada vídeo | MP4, SRT y VTT |

**Las cifras, las fechas y los nombres de pantallas van solo en `taller.yaml`.** En los demás archivos se escribe `{{ cifras.casos }}` o `{{ botones.aceptar }}`. Un nombre que no existe detiene la generación.

`generar.py` se para si los minutos de los bloques no suman la sesión, si una hoja de una página ocupa dos, si una diapositiva no cabe, si falta una carpeta en el índice o si la presentación o la práctica piden algo a la red.

## Las diapositivas

| `tipo` | Campos propios |
|---|---|
| `portada` | `titulo`, `texto` |
| `seccion` | `numero`, `titulo`, `texto` |
| `puntos` | `titulo`, `puntos`, `clave` (opcional) |
| `comparacion` | `titulo`, `izquierda` y `derecha` (`titulo`, `puntos`), `clave` (opcional) |
| `recorrido` | `titulo`, `captura`, `pasos` (`zona`, `pide`, `explica` y, si cambia de pantalla, `captura`) |
| `pregunta` | `pregunta`, `opciones`, `correcta` (desde 1), `porque`, `documento` (opcional: `titulo`, `lineas`) |
| `ejercicio` | `numero`, `titulo`, `minutos`, `pasos`, `resultado` |
| `cierre` | `titulo`, `puntos` |

Todas llevan `notas`, lo que dice quien presenta. Con `corta: true` salen también en la versión corta. `**Así**` se escribe en negrita.

Quedan bien con cinco puntos como mucho y una línea por punto.

## Los ejercicios que se corrigen solos

`decision` (aceptar o rechazar, con su motivo), `eleccion`, `encuentra` (frases que se contradicen), `orden` y `pareja`. En `modelo/practica.yaml` hay uno de cada tipo. Cada respuesta lleva su `porque`: también las equivocadas.

## Capturas y vídeos de la aplicación

La plantilla maneja la aplicación, pero no sabe arrancarla: eso lo pone cada taller, con datos ficticios. Con la aplicación en marcha:

```python
from pathlib import Path
from motor import pantallas, videos
from motor.datos import Workshop

taller = Workshop(Path("Farmacovigilancia"))
pantallas.captures(taller, "http://localhost:8000", sesion)       # capturas.yaml
for video in taller.yaml("videos.yaml")["videos"]:
    videos.make(taller, video, "http://localhost:8000", sesion)   # videos.yaml
```

`sesion` es el archivo de sesión de Playwright (`storageState`), o `None` si no hay que entrar. En `pruebas/probar.py` hay un ejemplo completo y pequeño. Las acciones que se pueden escribir están al principio de `motor/pantallas.cjs`.

Los vídeos no llevan voz: se lee lo que pasa debajo de la pantalla, en letra grande. Así se entienden sin sonido y sirven en una sala ruidosa. Cada frase se queda el tiempo de leerla.

Con `{red: false}` y `{red: true}` la conexión se va y vuelve; con `{cierra: true}` se cierra la página y se abre otra; con `{otra_persona: true}` se empieza con otro equipo.

Un vídeo con `formato: vertical` sale con la forma de un teléfono y con poco peso, para compartirlo por mensajería. Admite `limite` (segundos), `rotulo` (una línea fija debajo del texto), `sobretitulo`, `despedida` y `oculta` (lo que no debe salir en la imagen).

## Hojas con dorso y códigos QR

En la cabecera de un documento, `dorso: capturas/hoja.pdf` pone ese PDF detrás. En cualquier texto, `{{ qr(direccion) }}` es la imagen del código QR de una dirección: `<img src="{{ qr(direccion) }}">`.

## Reglas que conviene mantener

- Ningún dato real de personas, ni en las capturas. Las portadas y los pies lo dicen.
- No prometa más que la declaración de uso previsto de la aplicación.
- Incluya un caso que parezca un error y no lo sea. Es el que más enseña.
- Haga usted los ejercicios siguiendo solo la hoja antes de darlos por buenos.
- Nada depende solo del color: lo correcto lleva ✓ y borde grueso; lo incorrecto, ✗ y borde discontinuo.

## Qué hay dentro

- `nuevo_taller.py`: crea un taller a partir de `modelo/`.
- `generar.py`: hace las piezas. Acepta los nombres de las que quiera: `python generar.py <taller> documentos indice`.
- `motor/`: los generadores. `motor/web/` tiene los estilos y el código de los HTML.
- `pruebas/probar.py`: monta un taller de mentira, con otro nombre y otros colores, y revisa el resultado.
