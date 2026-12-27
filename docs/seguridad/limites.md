# Límites de peticiones

En Cuba muchas personas salen a internet por la misma dirección: un barrio con datos móviles, un policlínico entero. Un
límite bajo por dirección dejaría fuera a familias de verdad. Por eso los límites por dirección son anchos y los
estrechos se cuentan **por cuenta**.

| Qué se limita | Valor | Por qué ese valor | Variable |
| --- | --- | --- | --- |
| Todo, por dirección sin sesión | 1200 por minuto | Una familia hace unas 8 peticiones: caben unas 150 a la vez por la misma dirección | `Limits__PerAddressPerMinute` |
| Todo, por persona con sesión | 300 por minuto | Abrir la lista y varios reportes son unas 30. Nadie bloquea a su compañero | `Limits__PerUserPerMinute` |
| Entrar, activar y recuperar, por dirección | 120 por minuto | Cada contraseña cuesta trabajo al servidor. Un policlínico entero puede entrar a la vez | `Limits__AccountsPerAddressPerMinute` |
| Entrar, por cuenta y dirección | 10 cada 15 minutos | Equivocarse varias veces cabe; probar claves, no | `Abuse__LoginsPerQuarter` |
| Contraseñas malas, por cuenta | 10 seguidas: 15 minutos de espera | Vale aunque se pruebe desde muchas direcciones | Fijo |
| Enlaces para recuperar la contraseña, por cuenta | 3 por hora | Nadie puede llenar el correo de otro | `Abuse__LinksPerHour` |
| Reportes **sin captcha**, por dirección | 120 por hora | El cálculo de abajo | `Abuse__ReportsPerHour` |
| Reportes **sin captcha**, en total | 1200 por hora | Diez veces el pico calculado | `Abuse__AllReportsPerHour` |
| Consultar un código o añadir datos, por dirección | 300 cada 15 minutos | La consulta solo enseña el estado, nunca datos de la persona | `Abuse__LookupsPerQuarter` |
| Tamaño de un envío | 256 KB | El reporte más largo que permite el formulario ocupa unos 60 KB | Fijo |

**Cálculo de los reportes.** Es un supuesto, no una medida: campaña de un millón de dosis en un mes y un reporte por cada
100 dosis. Son 330 reportes al día, unos 40 en la hora más cargada; con un margen de tres, 120 en todo el país. Es decir,
aunque *todo el país* saliera por una sola dirección, cabría. Con captcha este límite no se aplica.

En `deploy/.env` se cambian con `LIMITE_REPORTES_HORA`, `LIMITE_REPORTES_HORA_TOTAL` y `LIMITE_PETICIONES_MINUTO`.

## Qué pasa al llegar al límite

El servidor contesta "espere" (429) y cuántos segundos. A cada teléfono le dice un tiempo algo distinto, para que no
vuelvan todos a la vez. **El reporte no se pierde:** sigue guardado en el teléfono, la página lo explica y lo envía sola
cuando pasa el tiempo. Mientras tanto nada lo apura, ni el botón ni la conexión que vuelve. Una espera de más de una hora
se toma como una hora.

La dirección se lee de lo que escribe nuestro proxy, no de lo que diga quien envía. Si delante hay más de un proxy, se
indica con `Proxy__Hops` y `Proxy__Networks`.
