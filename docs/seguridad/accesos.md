# Accesos: quién puede hacer qué

Cada acción del servidor está aquí, y solo las que están aquí. **La prueba automática lee esta misma tabla**
(`backend/Finlay.PharmaVigilance.Tests/AccessControlTests.cs`): si alguien añade una acción sin ponerla, o si el servidor
no hace lo que dice la tabla, la prueba falla.

- Lo que no está marcado como *cualquiera* necesita sesión. Sin ella: 401. Con otro rol: 403.
- El rol no basta. La columna *Límite* dice hasta dónde llega cada persona. Lo ajeno contesta 403 o 404.

| Acción | Quién | Para qué | Límite |
| --- | --- | --- | --- |
| `POST api/Report/createPublic` | cualquiera | Enviar un reporte | Captcha o límites. La misma clave no se guarda dos veces |
| `POST api/Report/complement` | cualquiera | Añadir datos a un reporte ya enviado | Solo el teléfono que lo envió (tiene la clave), hasta que un médico lo cierra. No cambia lo que ya está |
| `GET api/Report/get-report` | cualquiera | Ver por dónde va un reporte con su código | Solo el estado y las fechas. Ningún dato de la persona |
| `GET api/GetCatalog/vaccines/actives` | cualquiera | Lista de vacunas para el formulario | Sin datos personales |
| `GET api/GetCatalog/symptoms/actives` | cualquiera | Lista de síntomas para el formulario | Sin datos personales |
| `GET api/VaccinationCenter/getByMunicipality` | cualquiera | Vacunatorios de un municipio | Sin datos personales |
| `GET api/Lot/getByVaccine` | cualquiera | Lotes de una vacuna | Sin datos personales |
| `POST api/Authentication/login` | cualquiera | Entrar | 10 intentos por cuenta y conexión cada 15 minutos; 10 fallos bloquean la cuenta 15 minutos |
| `POST api/Authentication/refresh` | cualquiera | Seguir con la sesión abierta | Necesita la cookie de la sesión |
| `POST api/Authentication/logout` | cualquiera | Salir | Cierra solo la sesión de esa cookie |
| `POST api/Authentication/complete-registration` | cualquiera | Activar la cuenta de un médico | Necesita el enlace, de un solo uso, y su registro profesional |
| `POST api/Authentication/forgot-password` | cualquiera | Pedir un enlace para otra contraseña | Contesta igual exista o no la cuenta. 3 por cuenta y hora |
| `POST api/Authentication/reset-password` | cualquiera | Poner otra contraseña | Necesita el enlace, de un solo uso |
| `POST api/Authentication/register/admins` | cualquiera | Crear el primer administrador | Cerrada (404) salvo mientras el servidor arranca con `Setup__AllowAdminRegistration=true` |
| `GET api/Report/reviewer` | Médico | Lista de reportes | Solo los asignados a esa persona |
| `GET api/Report/reviewer/{reportId:guid}` | Médico | Abrir un reporte | Solo si se lo asignaron. Queda en el rastro |
| `POST api/Report/staff` | Médico | Pasar un reporte de papel o teléfono | Va a su jefe municipal si no se sabe el municipio |
| `POST api/MedicalReview` | Médico | Evaluar y cerrar un reporte | Solo si lo tiene asignado y sin cerrar |
| `GET api/Report/municipal` | Jefe | Lista de reportes | Solo los de su municipio |
| `GET api/Report/municipal/{reportId:guid}` | Jefe | Abrir un reporte | Solo de su municipio. Queda en el rastro |
| `POST api/MedicalReviewAssignment/create` | Jefe | Asignar un reporte | Reporte y médico de su municipio |
| `POST api/MedicalReviewAssignment/reassigned` | Jefe | Pasarlo a otro médico | Reporte y médico de su municipio |
| `DELETE api/MedicalReviewAssignment/delete` | Jefe | Quitar una asignación | Reporte de su municipio y sin cerrar |
| `GET api/ReportDuplicate/pending` | Jefe | Posibles repetidos | Solo de su municipio |
| `GET api/ReportDuplicate/{id}` | Jefe | Comparar dos reportes | Solo si el primero es de su municipio. Los dos quedan en el rastro |
| `POST api/ReportDuplicate/{id}/resolve` | Jefe | Decidir si es repetido | Solo de su municipio |
| `POST api/MedicalReviewer/register` | Jefe | Crear la cuenta de un médico | Queda en su municipio y sin activar |
| `POST api/MedicalReviewer/{medicalReviewerId:guid}/activation-link` | Jefe | Dar el enlace de activación a mano | Médico de su municipio y sin activar |
| `POST api/MedicalReviewer/{medicalReviewerId:guid}/recovery-link` | Jefe | Dar un enlace para otra contraseña | Médico de su municipio. Queda en el rastro y se avisa al médico |
| `GET api/MedicalReviewer/by-current-user-municipality` | Jefe | Médicos y su trabajo | Solo de su municipio |
| `GET api/MedicalReviewer/summary` | Jefe | Médicos para asignar | Solo de su municipio |
| `GET api/VaccinationCenter/getBySectionResponsible` | Jefe | Vacunatorios | Solo de su municipio |
| `GET api/MunicipalDashboard/overview` | Jefe | Panel | Solo de su municipio |
| `GET api/MunicipalDashboard/doctors-performance` | Jefe | Panel | Solo de su municipio |
| `GET api/MunicipalDashboard/stats_municipal` | Jefe | Panel | Solo de su municipio |
| `GET api/Report/unassigned` | Admin | Reportes sin jefe municipal | Todo el país |
| `POST api/Report/{reportId:guid}/route` | Admin | Enviar uno a un jefe municipal | Solo si no tiene ya jefe |
| `GET api/Report/admin/summary` | Admin | Lista de reportes | Todo el país |
| `GET api/Report/admin/detail` | Admin | Abrir un reporte | Todo el país. Queda en el rastro |
| `GET api/Report/{reportId:guid}/trail` | Admin | Quién vio, cambió o cerró un reporte | Dice qué datos cambiaron, no sus valores |
| `DELETE api/MedicalReview` | Admin | Anular una evaluación | Queda en el rastro |
| `GET api/AdminDashboard/report` | Admin | Panel | Todo el país |
| `GET api/AdminDashboard/performance` | Admin | Panel | Todo el país |
| `GET api/AdminDashboard/vaccines` | Admin | Panel | Todo el país |
| `GET api/User` | Admin | Cuentas | Datos de la plataforma, no de pacientes |
| `GET api/User/{userId:Guid}` | Admin | Una cuenta | Datos de la plataforma, no de pacientes |
| `GET api/User/search/{userName}` | Admin | Buscar una cuenta | Datos de la plataforma, no de pacientes |
| `DELETE api/User/{userId:Guid}` | Admin | Borrar una cuenta | No si tiene trabajo registrado. Queda en el rastro |
| `POST api/SectionResponsible/register` | Admin | Crear la cuenta de un jefe municipal | Datos de la plataforma, no de pacientes |
| `POST api/SectionResponsible/{sectionResponsibleId:guid}/recovery-link` | Admin | Dar un enlace para otra contraseña | Queda en el rastro y se avisa al jefe |
| `GET api/SectionResponsible/GetAll` | Admin | Jefes municipales | Datos de la plataforma, no de pacientes |
| `GET api/SectionResponsible/searchbymunicipality` | Admin | Jefes de un municipio | Datos de la plataforma, no de pacientes |
| `POST api/VaccinationCenter/register` | Admin | Crear un vacunatorio | Datos de la plataforma, no de pacientes |
| `POST api/Lot/register` | Admin | Crear un lote | Datos de la plataforma, no de pacientes |
| `GET api/Manufacturer` | Admin | Fabricantes | Datos de la plataforma, no de pacientes |
| `POST api/Catalog/register/symptom` | Admin | Crear un síntoma | Datos de la plataforma, no de pacientes |
| `POST api/Catalog/register/vaccine` | Admin | Crear una vacuna | Datos de la plataforma, no de pacientes |
| `POST api/Catalog/updateStatus/symptom` | Admin | Activar o quitar un síntoma | Datos de la plataforma, no de pacientes |
| `POST api/Catalog/updateStatus/vaccine` | Admin | Activar o quitar una vacuna | Datos de la plataforma, no de pacientes |
| `DELETE api/Catalog` | Admin | Borrar una vacuna | No si algún reporte la usa |
| `GET api/GetCatalog/vaccine` | Admin | Catálogo de vacunas | Datos de la plataforma, no de pacientes |
| `GET api/GetCatalog/symptom` | Admin | Catálogo de síntomas | Datos de la plataforma, no de pacientes |
| `GET api/GetCatalog/finlayVaccines` | Admin | Vacunas del Instituto | Datos de la plataforma, no de pacientes |
| `GET /health` | cualquiera | Saber si el servidor está en pie | No toca la base |

## Sesiones y cuentas

| Qué | Valor | Por qué |
| --- | --- | --- |
| Contraseña | 10 letras o más, con mayúscula, minúscula, número y signo. Ni el propio nombre ni las obvias | La cuenta da acceso a datos de salud |
| Bloqueo | 10 fallos seguidos: 15 minutos de espera | Frena a quien prueba claves. Más estricto permitiría dejar fuera a un médico a propósito |
| Mensaje al fallar | Siempre el mismo, exista o no la cuenta | No ayuda a averiguar quién trabaja aquí |
| Pase de trabajo | 30 minutos, solo en la memoria de la página | Si se copia, sirve poco tiempo |
| Sesión | 7 días sin uso, 30 como máximo | El médico puede estar días sin conexión |
| Cookie de la sesión | No la lee la página, solo viaja por HTTPS y no la mandan otros sitios | La base guarda su huella, no la cookie |
| Salir, cambiar la contraseña o borrar la cuenta | Corta en el momento, también el pase de trabajo | |
| Clave de sesión usada dos veces | Se cierra la sesión en todas partes. Si fue una respuesta que se perdió, sigue | Alguien puede tener una copia |
| Enlaces de activar o recuperar | 24 horas y un solo uso | |

En el piloto, con la web y el servidor en dominios distintos, la cookie sí tiene que viajar entre sitios
(`Auth__CrossSiteCookies=true`). En el servidor propio no hace falta.
