"""Четыре интеграционных тест-кейса API. Пароли задаются в окружении."""
import os
import json
import uuid
import urllib.request
import urllib.error

server = os.environ.get("KP_API_URL", "http://localhost:5085")

def call(method, path, body=None, token=None):
    headers = {"Content-Type": "application/json"}
    if token: headers["Authorization"] = "Bearer " + token
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(server + path, data, headers, method=method)
    try: response = urllib.request.urlopen(request, timeout=30)
    except urllib.error.HTTPError as error: response = error
    with response:
        raw = response.read()
        return response.status, json.loads(raw) if raw else None

def run():
    results = []
    token = None
    klient_id = zakaz_id = None
    def passed(name):
        results.append({"name": name, "result": "Пройден"})
        print("OK " + name)
    try:
        # ТК-1. Без токена доступ закрыт, сотрудник получает JWT после входа.
        assert call("GET", "/api/kurery")[0] == 401
        code, auth = call("POST", "/api/vhod", {
            "login": os.environ.get("KP_API_DISPATCHER_LOGIN", "d1"),
            "parol": os.environ["KP_API_DISPATCHER_PASSWORD"]})
        assert code == 200
        token = auth["token"]
        passed("ТК-1 Авторизация сотрудника")
        # ТК-2. Новая заявка сохраняется, возвращаются цена, срок и статус.
        code, tariffs = call("GET", "/api/tarify", token=token)
        assert code == 200 and tariffs
        tariff = tariffs[0]
        code, klient = call("POST", "/api/klienty", {
            "fio": "Тест API " + uuid.uuid4().hex[:8],
            "telefon": "+79990000000", "adres": "Проверка"}, token)
        assert code == 201
        klient_id = klient["id_klienta"]
        body = {"idKlienta": klient_id, "idZony": tariff["id_zony"],
                "adresOtpravitelya": "Проверка отправления", "adresPoluchatelya": "Проверка вручения",
                "ves": tariff["vesDo"]}
        code, order = call("POST", "/api/zakazy", body, token)
        assert code == 201
        zakaz_id = order["id_zakaza"]
        assert order["itogovayaStoimost"] == tariff["stoimost"] and order["planDostavkiDo"]
        code, state = call("GET", f"/api/zakazy/{zakaz_id}/status", token=token)
        assert code == 200 and state["status"] == "Новый"
        passed("ТК-2 Создание и отслеживание заявки")
        # ТК-3. Отрицательный вес отклоняется.
        assert call("POST", "/api/zakazy", dict(body, ves=-1), token)[0] == 400
        passed("ТК-3 Проверка веса")
        # ТК-4. Администратор просматривает, обработка заявок доступна диспетчеру.
        code, admin = call("POST", "/api/vhod", {
            "login": os.environ.get("KP_API_ADMIN_LOGIN", "a1"),
            "parol": os.environ["KP_API_ADMIN_PASSWORD"]})
        assert code == 200
        assert call("GET", f"/api/zakazy/{zakaz_id}", token=admin["token"])[0] == 200
        assert call("POST", "/api/zakazy", body, admin["token"])[0] == 403
        passed("ТК-4 Разграничение ролей")
    finally:
        try:
            if token and zakaz_id:
                assert call("DELETE", f"/api/zakazy/{zakaz_id}", token=token)[0] == 204
        finally:
            if token and klient_id:
                assert call("DELETE", f"/api/klienty/{klient_id}", token=token)[0] == 204
    print("Проверочные записи удалены.")
    return results

if __name__ == "__main__":
    run()
