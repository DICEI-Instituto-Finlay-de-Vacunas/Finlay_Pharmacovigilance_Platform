#!/usr/bin/env python3
"""Prueba de apagón contra una instalación de PRUEBA con datos inventados.

Muchos "teléfonos" envían reportes a la vez. En medio se matan de golpe todos los contenedores,
como en un corte de luz, y se vuelven a arrancar. Cada teléfono repite su envío con la misma clave
hasta que el servidor confirma. Al final tiene que haber un reporte por clave, ni más ni menos, y
un aviso guardado por cada reporte.

    python3 pruebas/apagon.py http://localhost:8088 .env.prueba
"""
import json, os, subprocess, sys, threading, time, urllib.error, urllib.request, uuid
from concurrent.futures import ThreadPoolExecutor

URL, ENTORNO = sys.argv[1].rstrip("/"), sys.argv[2]
REPORTES, TELEFONOS, APAGONES = 400, 16, 2
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
COMPOSE = ["docker", "compose", "--env-file", ENTORNO, "-f", "compose.yml"]
if "DATOS_INVENTADOS=true" not in open(ENTORNO).read():
    sys.exit("Esta prueba solo se hace en una instalación con DATOS_INVENTADOS=true.")

confirmados, reintentos, cerrojo, encendido = {}, 0, threading.Lock(), threading.Event()
encendido.set()


def sql(orden):
    dentro = 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" exec mysql -uroot -N farmacovigilancia'
    return subprocess.run(COMPOSE + ["exec", "-T", "mysql", "sh", "-c", dentro], input=orden, text=True, capture_output=True, check=True).stdout.split()


def enviar(n):
    global reintentos
    clave = str(uuid.uuid4())
    datos = json.dumps({
        "narrative": "Texto inventado",
        "vaccinatedSubject": {"fullName": f"Apagon {clave[:13]}", "ageMonths": 24, "gender": "Female", "municipalityId": 10},
        "adverseEvents": [{"reportedAs": "Fiebre"}],
        "reporter": {"phoneNumber": f"5{n:07d}"},
    }).encode()
    while True:
        peticion = urllib.request.Request(URL + "/api/Report/createPublic", datos, {"Content-Type": "application/json", "Idempotency-Key": clave})
        try:
            with urllib.request.urlopen(peticion, timeout=10) as respuesta:
                codigo = json.load(respuesta)["data"]["notificationNumber"]
            with cerrojo:
                confirmados[clave] = codigo
            return
        except urllib.error.HTTPError as error:
            if error.code < 500 and error.code != 429:
                raise
        except (OSError, ValueError):
            pass
        with cerrojo:
            reintentos += 1
        time.sleep(0.3)


def contenedores():
    return subprocess.run(COMPOSE + ["ps", "-q"], text=True, capture_output=True, check=True).stdout.split()


antes = int(sql("select count(*) from AefiReport;")[0])
inicio = time.time()
with ThreadPoolExecutor(TELEFONOS) as grupo:
    tareas = [grupo.submit(enviar, n) for n in range(REPORTES)]
    for corte in range(1, APAGONES + 1):
        while len(confirmados) < REPORTES * corte // (APAGONES + 1):
            time.sleep(0.02)
        guardados = len(confirmados)
        subprocess.run(["docker", "kill", "--signal", "KILL", *contenedores()], check=True, capture_output=True)
        print(f"Apagón {corte}: contenedores muertos con {guardados} de {REPORTES} confirmados")
        time.sleep(2)
        vuelta = time.time()
        subprocess.run(COMPOSE + ["up", "-d", "--no-build"], check=True, capture_output=True)
        while True:
            try:
                urllib.request.urlopen(URL + "/health", timeout=3)
                break
            except OSError:
                time.sleep(0.5)
        print(f"          de vuelta en {time.time() - vuelta:.0f} s")
    for tarea in tareas:
        tarea.result()

total = int(sql("select count(*) from AefiReport;")[0]) - antes
claves = set(sql("select IdempotencyKey from AefiReport;"))
codigos = dict(zip(*[iter(sql("select IdempotencyKey, NotificationNumber from AefiReport;"))] * 2))
avisos = int(sql("select count(distinct o.Id) from OutboxMessages o join AefiReport r on json_unquote(json_extract(o.Payload,'$.ReportNumber'))=r.NotificationNumber where o.Type='ReportReceivedEvent' and r.Narrative='Texto inventado';")[0])
todos = int(sql("select count(*) from AefiReport where Narrative='Texto inventado';")[0])

print(f"\nEnviados {REPORTES} en {time.time() - inicio:.0f} s, con {reintentos} reintentos")
comprobaciones = {
    "no falta ninguno": all(c in claves for c in confirmados) and len(confirmados) == REPORTES,
    "no se repite ninguno": total == REPORTES,
    "cada teléfono tiene el código que está guardado": all(codigos[c] == n for c, n in confirmados.items()),
    f"un aviso guardado por reporte ({avisos} de {todos})": avisos == todos,
}
for texto, bien in comprobaciones.items():
    print(("BIEN  " if bien else "MAL   ") + texto)
sys.exit(0 if all(comprobaciones.values()) else 1)
