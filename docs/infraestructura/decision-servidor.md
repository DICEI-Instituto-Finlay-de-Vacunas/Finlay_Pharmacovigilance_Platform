# Dónde vive Farmacovigilancia

Documento para decidir antes del **22 de enero de 2027** (puerta D1). La decisión es de Richard y de la institución.

## Recomendación

**Un servidor del Instituto Finlay de Vacunas, con la copia diaria cifrada en un segundo sitio.** Los datos son de salud y
muchos de menores: deben estar bajo la custodia de quien responde por ellos. Si Informática no puede dar respaldo
eléctrico y una salida estable a internet, la segunda opción es un servidor virtual en el centro de datos nacional, con
las claves en manos del Instituto. La nube comercial actual queda **solo para un piloto con datos inventados**.

La plataforma cabe en una máquina modesta y ya se instala con las mismas órdenes en cualquiera de las tres opciones
([deploy/](../../deploy/README.md)), así que cambiar de opinión después cuesta una tarde, no un proyecto.

## Las tres opciones

| | 1. Servidor del IFV | 2. Centro de datos nacional (ETECSA) | 3. Nube comercial actual |
| --- | --- | --- | --- |
| **Datos de salud** | La mejor: los guarda quien responde por ellos | Buena, con contrato y claves nuestras | No recomendable: datos de menores repartidos entre cuatro empresas de fuera del país |
| **Se va la luz** | Depende del respaldo eléctrico. La plataforma vuelve sola y no pierde nada (probado) | Mejor respaldo previsible · *por validar* | Sin efecto en el servidor |
| **Se va internet en el IFV** | Nadie de fuera entra. Lo escrito espera en cada teléfono | Sin efecto en el servidor | Sin efecto en el servidor |
| **Desde datos móviles en Cuba** | Buena si el dominio sale a internet · *por validar* | Buena · *por validar* | Funciona, con más demora. El captcha y el correo dependen de servicios que pueden bloquear a Cuba |
| **Coste** | Máquina y horas de Informática | Cuota según memoria, procesador y disco · *tarifa por pedir* | 0 mientras dure el plan gratuito; el servidor se apaga si se agota el crédito |
| **Quién la mantiene** | Informática del IFV, con el Grupo de Ciencia de Datos | El Grupo de Ciencia de Datos | El Grupo de Ciencia de Datos |
| **Falta confirmar** | Máquina, dominio, certificado, respaldo eléctrico y persona de contacto ([solicitud](solicitud-informatica.md)) | Que una institución de salud pueda contratarlo, tarifa vigente y condiciones | Si la norma permite alojar fuera un servicio de una institución cubana |

En las tres, los reportes escritos sin conexión no se pierden: esperan en el teléfono y salen después una sola vez.

## Normas que hay que cumplir

> Los sitios oficiales no respondieron al preparar este documento (error 503, 27 de diciembre de 2026), así que **no se
> leyó el texto completo** de ninguna norma cubana. Lo que sigue identifica cuáles aplican. Los artículos concretos
> están **por validar con la institución**.

| Norma | Por qué aplica | Por validar con la institución |
| --- | --- | --- |
| [Ley 149/2022, De Protección de Datos Personales](https://www.mincom.gob.cu/sites/default/files/ley-de-proteccion-de-datos-personales.pdf) (Gaceta Oficial nº 90 de 2022) | Se guardan datos personales. El estado de salud es un dato sensible | Consentimiento, quién consiente por un menor, qué informar a la familia, envío de datos a otro país, plazos de conservación |
| [Resolución 58/2022 del MINCOM](https://www.mincom.gob.cu/sites/default/files/marcoregulatorio/r_58-22_registro_de_base_datos_personales_.pdf) | Seguridad de los datos personales en formato electrónico | Si hay que inscribir la base de datos, ante quién y con qué medidas |
| [Decreto 360/2019, seguridad de las TIC](https://www.mincom.gob.cu/sites/default/files/marcoregulatorio/d_360-2019_seguridad_tic_y_ciberespacio_nacional.pdf) y [Resolución 128/2019, su reglamento](https://www.mincom.gob.cu/sites/default/files/marcoregulatorio/r_128-19_reglamento_de_seguridad_de_las_tic.pdf) | Todo sistema de una entidad | Cómo entra esta plataforma en el Plan de Seguridad de las TIC del IFV, registros que hay que conservar y aviso de incidentes |
| [Decreto-Ley 370/2018, informatización de la sociedad](https://www.mincom.gob.cu/sites/default/files/marcoregulatorio/dl_370-18_informatizacion_sociedad.pdf) | Según la prensa, su artículo 68 sanciona alojar un sitio en servidores de otro país si no es réplica de uno nacional | **Si afecta al piloto actual.** Es la pregunta que más pesa contra la opción 3 |
| Ley 165/2023, De la Salud Pública (Gaceta Oficial nº 9, 23 de enero de 2026) | Es un servicio de salud | Confidencialidad y conservación de los datos clínicos |
| Normas de farmacovigilancia del CECMED | La vigilancia de vacunas usa la encuesta oficial 84-30-2, según la [OPS](https://paho.org/sites/default/files/CUB-VIGILANCIA-DE-MEDICAMENTOS-EN-CUBA.pdf) | Si la plataforma complementa esa encuesta o debe producirla, y con qué plazos |

## Para firmar

| Decisión | Propuesta | Decidido | Fecha y firma |
| --- | --- | --- | --- |
| Servidor | Opción 1. Si no hay respaldo eléctrico o salida estable, opción 2 | ☐ 1  ☐ 2  ☐ otra: ________ | |
| Dominio | Un subdominio del IFV con HTTPS | ________________ | |
| Base de datos | MySQL en el mismo servidor, sin acceso desde fuera | ☐ sí  ☐ otra: ________ | |
| Copias | Diaria, cifrada, 14 días y 12 meses, en un segundo sitio ([detalle](copias-y-recuperacion.md)) | Segundo sitio: ________ | |
| Custodia de claves | Dos personas, en dos sitios ([detalle](custodia-claves.md)) | ________ y ________ | |
| Si no hay servidor el 22 de enero | Piloto con datos inventados el 29 ([plan B](plan-b-piloto.md)) | ☐ sí  ☐ no | |
