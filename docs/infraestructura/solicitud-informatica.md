# Solicitud a Informática del Instituto Finlay de Vacunas

*Rellene lo que está entre 【】 y envíela. No la ha enviado nadie todavía.*

La Habana, 【fecha】 de enero de 2027

**A:** 【nombre y cargo】, Informática del IFV
**De:** Richard 【apellidos】, Grupo de Ciencia de Datos, DICEI
**Asunto:** servidor para la plataforma de Farmacovigilancia

El IFV va a recibir por la web los reportes de lo que ocurre después de una vacuna. Los escriben familias y los revisan
médicos. Son datos de salud, muchos de menores, y por eso pedimos alojarlos en el Instituto. Necesitamos una respuesta
antes del **15 de enero**: el 22 se decide dónde se instala.

| Qué | Lo que pedimos |
| --- | --- |
| Máquina | Virtual o física: 2 procesadores, 4 GB de memoria, 80 GB de disco. Mejor 4 y 8 GB |
| Sistema | Ubuntu Server 24.04 o Debian 12, con Docker y actualizaciones de seguridad |
| Dominio | Uno del Instituto, por ejemplo 【farmacovigilancia.finlay.edu.cu】, que se abra desde los datos móviles |
| Certificado | HTTPS válido para ese dominio. **Sin él, la plataforma no funciona sin conexión** |
| Puertos | Entrada: 443 y 80. Salida: correo y, si se autoriza, actualizaciones. La base de datos no se abre a nadie |
| Correo saliente | Servidor, puerto, usuario y dirección para avisar a médicos y jefes municipales |
| Respaldo eléctrico | ¿Cuántos minutos aguanta? ¿Arranca sola la máquina cuando vuelve la corriente? |
| Copias | 30 GB en **otro** equipo, mejor en otro edificio, para la copia diaria cifrada |
| Acceso | SSH con clave para 【Richard】 y 【Abel】, desde 【red o VPN】 |
| Hora | Servidor de hora activo y datos de zona horaria al día |
| Contacto | Una persona para incidencias, con teléfono: 【________】 |

**Cómo se calculó.** Suponemos 20 000 reportes al año, 200 médicos y jefes municipales y 50 personas a la vez. Cada
reporte ocupa unos 13 KB con su registro de cambios (medido); contamos 40 KB con la revisión: menos de 1 GB al año. La
plataforma en marcha usa unos 620 MB de memoria (medido, casi sin carga). El resto del disco es para el sistema, las
copias locales y el crecimiento.

**También necesitamos saber:**

1. ¿Cómo entra esta plataforma en el Plan de Seguridad de las TIC del Instituto?
2. ¿Hay que inscribir la base de datos personales (Ley 149/2022, Resolución 58/2022)? ¿Quién lo hace?
3. ¿Quién autoriza publicar el servicio en internet y cuánto tarda?

Gracias. Para cualquier duda: 【teléfono y correo】.

【Firma】
