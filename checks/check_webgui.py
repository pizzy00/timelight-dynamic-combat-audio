"""Run in a fresh Python process. Only loopback ports and temporary files are used."""
import importlib.util
import json
import os
import tempfile
import threading
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

source = Path(__file__).resolve().parents[1] / "webgui" / "audio_webgui.py"
spec = importlib.util.spec_from_file_location("gui", source)
gui = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gui)


class Speech(BaseHTTPRequestHandler):
    contacts = []

    def log_message(self, *args):
        pass

    def do_GET(self):
        self.contacts.append(time.monotonic())
        self.send_response(200)
        self.send_header("Content-Type", "text/event-stream")
        self.end_headers()
        # First and third connections close cleanly without any events.
        if len(self.contacts) == 2:
            self.wfile.write(b'event: say\ndata: {"secs":"bad"}\n\n'
                             b'event: say\ndata: {"secs":0.5,"text":"Test: short"}\n\n')
        if len(self.contacts) == 4:
            self.wfile.write(b'event: say\ndata: {"secs":70,"text":"Test: long"}\n\n')


def serve(handler):
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return f"http://127.0.0.1:{server.server_port}"


def check(root):
    gui.LIVE_CONFIG_PATH = root / "live.json"
    gui.LIVE_CMD_PATH = root / "command.json"
    gui.MOD_CONFIG_PATHS = [root / "local.json"]
    os.environ["COMBAT_AUDIO_TTS_EVENTS_URL"] = serve(Speech) + "/events"
    api = serve(gui.AudioWebHandler)

    def post():
        body = b'{"persist":true,"config":{"AudioVolumeDb":-6.0}}'
        with urllib.request.urlopen(api + "/api/config", data=body, timeout=2) as response:
            return json.load(response)

    original = gui.atomic_write_json
    gui.atomic_write_json = lambda *args: False
    try:
        post()
        raise AssertionError("Failed write returned success")
    except urllib.error.HTTPError as error:
        assert error.code == 503 and not json.load(error)["ok"]

    writes = []
    failed = []

    def write(path, data):
        if data.get("active") and not failed:
            failed.append(time.monotonic())
            return False
        if not original(path, data):
            return False
        if "active" in data:
            writes.append((time.monotonic(), json.loads(path.read_text())))
        return True

    gui.atomic_write_json = write
    assert post()["ok"]
    assert gui.LIVE_CONFIG_PATH.read_bytes() == gui.MOD_CONFIG_PATHS[0].read_bytes()
    def send(path, body, expected=200, origin=None):
        req = urllib.request.Request(api + "/api/" + path, data=body.encode(),
                                     headers={"Content-Type":"application/json"})
        if origin:
            req.add_header("Origin", origin)
        try:
            with urllib.request.urlopen(req, timeout=2) as response:
                assert expected == response.status
                return json.load(response)
        except urllib.error.HTTPError as e:
            assert e.code == expected and not json.load(e)["ok"]

    send("genre", '{"genre":"realistic"}')
    send("config", '{"config":{"On":false}}')
    result = send("config", '{"config":{"AudioVolumeDb":-11}}')["config"]
    assert result["AudioVolumeDb"] == -11 and result["AudioGenre"] == "realistic" and not result["On"]
    previous = gui.LIVE_CONFIG_PATH.read_bytes()
    for invalid in ("", "null", "[]", "{}", '{"config":null}', '{"On":"false"}',
                    '{"unknown":2}', '{"AudioVolumeDb":NaN}', '{"AudioVolumeDb":1e999}'):
        send("config", invalid, 400)
    send("preset", '{"preset":"bad"}', 400)
    send("genre", '{"genre":"bad"}', 400)
    send("config", '{"On":true}', 403, "https://example.org")
    assert gui.LIVE_CONFIG_PATH.read_bytes() == previous
    send("trigger", '{"action":"save"}')
    assert gui.MOD_CONFIG_PATHS[0].read_bytes() == previous and not gui.LIVE_CMD_PATH.exists()
    gui.atomic_write_json = lambda *args: False
    send("trigger", '{"action":"duel"}', 503)
    gui.atomic_write_json = write
    send("trigger", '{"action":"injury_hive_maim"}')
    assert json.loads(gui.LIVE_CMD_PATH.read_text())["action"] == "injury_hive_maim"
    print("PASS partial settings, validation, origin checks, save, preview and trigger errors")
    gui._start_tts_duck_watcher(root)
    deadline = time.monotonic() + 7
    while len(writes) < 4 and time.monotonic() < deadline:
        time.sleep(0.04)
    assert [row["active"] for _, row in writes] == [False, True, False, True], writes
    assert Speech.contacts[1] - Speech.contacts[0] >= 0.46
    assert 0.15 < writes[1][0] - failed[0] < 0.70
    row = writes[-1][1]
    assert 44.5 < row["until"] - row["t"] <= 45.26 and row["who"] == "Test", row
    print("PASS config errors, persistence, EOF reconnect, malformed data, retry, expiry and cap")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as directory:
        check(Path(directory))
