# Taller de Farmacovigilancia

Material para presentar la plataforma y enseñar a usarla en una sala sin internet y, si se va la luz, en papel.

**Para dar el taller**, descargue `Taller-Farmacovigilancia-kit.zip` de la versión
[`taller-2027-t1`](https://github.com/DICEI-Instituto-Finlay-de-Vacunas/Finlay_Pharmacovigilance_Platform/releases/tag/taller-2027-t1),
descomprímalo en una memoria USB y abra `index.html`. Aquí está lo mismo, menos los vídeos y las versiones PowerPoint y PDF
de la presentación.

Si la versión todavía no está publicada, el mismo fichero se hace [con una orden](#rehacerlo-todo). Sus notas están en
[`notas-de-la-version.md`](notas-de-la-version.md).

| Para… | Abra |
| --- | --- |
| Preparar la práctica y la sala | [`0-Preparar-la-practica.pdf`](kit/1-para-quien-facilita/0-Preparar-la-practica.pdf) y [el guion](kit/1-para-quien-facilita/1-Guion-sesion-de-medicos.pdf) |
| Repartir | [Guía de la familia, con la hoja de papel al dorso](kit/3-guias-de-una-pagina/1-Guia-para-la-familia-con-hoja-de-papel.pdf), [del médico](kit/3-guias-de-una-pagina/2-Guia-para-el-medico.pdf) y [del jefe municipal](kit/3-guias-de-una-pagina/3-Guia-para-el-jefe-municipal.pdf) |
| Validar | [Los textos con contenido de salud](kit/8-por-validar/Textos-de-salud-por-validar.pdf) |

## La instancia de práctica

```bash
docker compose -f compose.practica.yml up --build -d --wait
```

<http://localhost:8090>. Contraseña de todas las cuentas: `Practica-2027!`. Cada pareja `N` tiene su municipio y tres cuentas,
`medicoN`, `colegaN` y `jefeN` (`@ejemplo.test`), con los mismos cinco reportes inventados.

Tiene su propia base, sus claves y su dirección, y un rótulo en todas las pantallas. Para empezar de cero, la misma orden
después de `docker compose -f compose.practica.yml down -v`.

## Rehacerlo todo

Lo que pide [la plantilla](../plantilla/README.md#qué-hace-falta), Docker, y desde esta carpeta:

```bash
pip install -r ../plantilla/requirements.txt
```

```bash
python hacer_todo.py
```

Pone en marcha la práctica desde cero, hace los cinco ejercicios en la pantalla, toma las capturas, graba los vídeos y
genera el kit y su `.zip`. Tarda unos tres minutos y se para si algo no es como dicen los textos: un botón que cambió de
nombre, un ejercicio que no termina como dice la solución o una guía que ya no cabe en una página.

| Orden | Qué hace |
| --- | --- |
| `python aplicacion.py ejercicios` | Los cinco ejercicios. Con `--servidor` corta la conexión parando la web, como en la sala |
| `python aplicacion.py capturas` | Las pantallas de los recorridos |
| `python aplicacion.py hojas` | La hoja de papel, en blanco y rellena |
| `python aplicacion.py videos [nombre]` | Los vídeos |
| `python aplicacion.py version` | Falla si la aplicación cambió después de las capturas |
| `python ../plantilla/generar.py .` | Documentos, presentación, práctica interactiva e índice |

## Dónde se cambia cada cosa

| Qué | Dónde |
| --- | --- |
| **La dirección definitiva y su código QR** | `direccion`, en `taller.yaml`. Hoy está vacía y la guía lleva el hueco |
| Minutos, cifras, fechas y nombres de los botones | `taller.yaml` |
| Los reportes inventados de la práctica | [`practice-cases.json`](../../../backend/Finlay.PharmaVigilance.Infrastructure/Initializer/practice-cases.json): los usan la práctica y los textos |
| Lo que contesta cada familia inventada | `fichas.yaml` |
| Ejercicios, evaluación, presentación, práctica y vídeos | El `.yaml` de cada uno |

Los vídeos no llevan voz: se lee lo que pasa debajo de la pantalla.
