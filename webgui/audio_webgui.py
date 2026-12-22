#!/usr/bin/env python3
"""TimeLight Dynamic Combat Audio [MeitouClient Only]: Live WebGUI control server.
Serves the interactive combat audio control deck on 127.0.0.1:9203 and syncs
live JSON config/triggers/telemetry through /tmp/meitou-ctl (on Linux/show) or the mod folder.
"""
import argparse
import copy
import json
import math
import os
import tempfile
import threading
import time
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse


def _detect_paths(mod_dir_arg: str = None):
    ctl_dir = Path("/tmp/meitou-ctl")
    script_parent = Path(__file__).resolve().parent.parent
    mod_dir = Path(mod_dir_arg) if mod_dir_arg else script_parent
    use_ctl = os.name != "nt" and ctl_dir.is_dir() and not mod_dir_arg

    live_cfg = Path(os.environ.get(
        "COMBAT_AUDIO_LIVE_CONFIG",
        str(ctl_dir / "timelight_combat_audio.json") if use_ctl else str(mod_dir / "timelight-combat-audio.json")
    ))
    live_status = Path(os.environ.get(
        "COMBAT_AUDIO_LIVE_STATUS",
        str(ctl_dir / "timelight_combat_audio_status.json") if use_ctl else str(mod_dir / "timelight_combat_audio_status.json")
    ))
    live_cmd = Path(os.environ.get(
        "COMBAT_AUDIO_LIVE_CMD",
        str(ctl_dir / "timelight_combat_audio_cmd.json") if use_ctl else str(mod_dir / "timelight_combat_audio_cmd.json")
    ))
    persist_paths = [mod_dir / "timelight-combat-audio.json"]
    extra = os.environ.get("COMBAT_AUDIO_PERSIST_PATHS", "")
    if extra:
        for p in extra.split(os.pathsep):
            if p.strip():
                persist_paths.append(Path(p.strip()))
    return live_cfg, live_status, live_cmd, persist_paths


LIVE_CONFIG_PATH, LIVE_STATUS_PATH, LIVE_CMD_PATH, MOD_CONFIG_PATHS = _detect_paths()
CONFIG_LOCK = threading.Lock()

BASE_DEFAULTS = {
    "On": True,
    "Preset": "combat_balanced",
    "AudioGenre": "80s_martial_arts",
    "DynamicAudioOn": True,
    "AudioVolumeDb": -6.0,
    "MuteTownHammerAudio": True,
    "FixLockpickAudio": True,
    "OnCameraAndSquadAudioOnly": True,
    "PlayerSquadCombatOnly": False,
    "AudioReach": 340.0,
    "SwingCooldownMs": 110.0,
    "ClashCooldownMs": 140.0,
    "MaxAudioVoices": 10,
    "SwordSwingAudioOn": True,
    "ReplaceVanillaSwings": False,
    "ForwardStrikeOnly": True,
    "BackDrawAudioScale": 0.0,
    "SwingVolume": 0.85,
    "SwingBrightness": 0.95,
    "SwingVariation": 1.15,
    "ClashAudioOn": True,
    "ClashAudioVolume": 1.0,
    "ArmorMinAbsorb": 14.0,
    "BoltAudioOn": True,
    "BoltFlybyOn": True,
    "BoltAudioVolume": 0.95,
    "BattleVoicesOn": True,
    "BattleVoiceVolume": 0.85,
    "BattleVoiceChance": 0.42,
    "BattleVoiceCooldownMs": 560.0,
    "CreatureAudioOn": True,
    "CreatureAudioVolume": 0.95,
    "GameSpeedAudioOn": True,
    "GameSpeedAudioStrength": 1.0,
    "TtsDuckingOn": True,
    "TtsDuckingDb": -16.0,
}


def make_preset(name: str) -> dict:
    key = (name or "combat_balanced").strip().lower()
    d = copy.deepcopy(BASE_DEFAULTS)
    d["Preset"] = key
    if key == "combat_balanced":
        pass
    elif key == "cinematic_duel":
        d.update({
            "AudioVolumeDb": -3.0,
            "ReplaceVanillaSwings": True,
            "SwingVolume": 0.98,
            "ClashAudioVolume": 1.25,
            "BackDrawAudioScale": 0.0,
            "BattleVoiceChance": 0.55,
            "SwingCooldownMs": 85.0,
            "ClashCooldownMs": 105.0,
        })
    elif key == "subtle_immersive":
        d.update({
            "AudioVolumeDb": -9.0,
            "SwingVolume": 0.72,
            "ClashAudioVolume": 0.80,
            "BoltAudioVolume": 0.78,
            "BattleVoiceVolume": 0.65,
            "BattleVoiceChance": 0.30,
            "CreatureAudioVolume": 0.75,
        })
    elif key == "firewall_only":
        d.update({
            "On": True,
            "DynamicAudioOn": False,
            "MuteTownHammerAudio": True,
            "FixLockpickAudio": True,
        })
    else:
        d["Preset"] = "combat_balanced"
    return d


PRESETS = {
    name: make_preset(name)
    for name in ("combat_balanced", "cinematic_duel", "subtle_immersive", "firewall_only")
}


def atomic_write_json(path: Path, data: dict) -> bool:
    tmp = None
    try:
        path.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(mode="w", dir=path.parent, prefix=path.name + ".",
                                         delete=False, encoding="utf-8") as handle:
            tmp = Path(handle.name)
            json.dump(data, handle, indent=2, allow_nan=False)
            handle.write("\n")
        os.replace(tmp, path)
        return True
    except Exception:
        if tmp is not None:
            try:
                tmp.unlink(missing_ok=True)
            except OSError:
                pass
        return False


def sanitize_config(raw: dict) -> dict:
    out = copy.deepcopy(BASE_DEFAULTS)
    for k, default_val in BASE_DEFAULTS.items():
        if k not in raw:
            continue
        v = raw[k]
        if isinstance(default_val, bool):
            out[k] = bool(v)
        elif isinstance(default_val, int):
            try:
                out[k] = int(round(float(v)))
            except Exception:
                pass
        elif isinstance(default_val, float):
            try:
                out[k] = float(v)
            except Exception:
                pass
        elif isinstance(default_val, str):
            out[k] = str(v)

    if out.get("AudioGenre") not in ("80s_martial_arts", "90s_american_ninja", "realistic", "samurai_kurosawa", "anime_hyper"):
        out["AudioGenre"] = "80s_martial_arts"

    bounds = {
        "AudioVolumeDb": (-24.0, 6.0),
        "AudioReach": (150.0, 900.0),
        "SwingCooldownMs": (20.0, 300.0),
        "ClashCooldownMs": (20.0, 400.0),
        "MaxAudioVoices": (2, 20),
        "BackDrawAudioScale": (0.0, 1.0),
        "SwingVolume": (0.0, 2.0),
        "SwingBrightness": (0.4, 1.8),
        "SwingVariation": (0.0, 1.5),
        "ClashAudioVolume": (0.0, 2.0),
        "ArmorMinAbsorb": (1.0, 100.0),
        "BoltAudioVolume": (0.0, 2.0),
        "BattleVoiceVolume": (0.0, 2.0),
        "BattleVoiceChance": (0.0, 1.0),
        "BattleVoiceCooldownMs": (150.0, 2000.0),
        "CreatureAudioVolume": (0.0, 2.0),
        "GameSpeedAudioStrength": (0.0, 1.5),
        "TtsDuckingDb": (-30.0, 0.0),
    }
    for k, (lo, hi) in bounds.items():
        if isinstance(lo, int):
            out[k] = max(lo, min(hi, int(out[k])))
        else:
            out[k] = max(lo, min(hi, float(out[k])))
    return out


def read_live_config() -> dict:
    for p in [LIVE_CONFIG_PATH] + MOD_CONFIG_PATHS:
        try:
            if p.exists():
                raw = json.loads(p.read_text(encoding="utf-8-sig"))
                return sanitize_config(raw)
        except Exception:
            pass
    return make_preset("combat_balanced")


def write_live_config(cfg: dict, persist: bool = False) -> dict:
    clean = sanitize_config(cfg)
    if not atomic_write_json(LIVE_CONFIG_PATH, clean):
        raise OSError("Could not write the live configuration")
    if persist:
        for p in dict.fromkeys(MOD_CONFIG_PATHS):
            if p != LIVE_CONFIG_PATH and not atomic_write_json(p, clean):
                raise OSError("Could not persist the configuration")
    return clean


def read_live_status() -> dict:
    now = time.time()
    status = {
        "connected": False,
        "staleSeconds": None,
        "modInstalled": MOD_CONFIG_PATHS[0].parent.exists(),
        "liveConfigPath": str(LIVE_CONFIG_PATH),
    }
    try:
        if LIVE_STATUS_PATH.exists():
            mtime = LIVE_STATUS_PATH.stat().st_mtime
            age = max(0.0, now - mtime)
            data = json.loads(LIVE_STATUS_PATH.read_text(encoding="utf-8-sig"))
            status.update(data)
            status["staleSeconds"] = round(age, 2)
            status["connected"] = age < 3.5
    except Exception as exc:
        status["readError"] = str(exc)
    return status


INJURY_ACTIONS = {
    f"injury_{voice}_{kind}"
    for voice in ("male", "female", "shek", "sf", "hive", "robot")
    for kind in ("hit", "heavy", "ko", "crush", "maim", "death")
}

ALLOWED_ACTIONS = {
    *INJURY_ACTIONS,
    "test", "test_robot", "test_armor", "duel", "clear", "save",
    "swing_katana", "swing_nodachi", "swing_wakizashi", "swing_sabre", "swing_ringed",
    "swing_heavy", "swing_plank", "swing_axe", "swing_hacker",
    "swing_polearm", "swing_staff", "swing_jitte", "swing_blunt", "swing_martial",
    "bolt_arrow", "bolt_crossbow", "bolt_harpoon", "bolt_deflect",
    "voice_human_male", "voice_human_female", "voice_shek_male", "voice_shek_female",
    "voice_hive", "voice_robot", "voice_hit_male", "voice_hit_female",
    "speed_025", "speed_05", "speed_10", "speed_20", "speed_50", "speed_warp",
    "creature_bonedog", "creature_beak", "creature_horn",
    "creature_spider", "creature_ironspider", "creature_gorillo",
}


class AudioWebHandler(BaseHTTPRequestHandler):
    html_path: Path = Path(__file__).parent / "index.html"

    def log_message(self, fmt, *args):
        pass

    def _send_json(self, code: int, payload: dict):
        body = json.dumps(payload).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _send_html(self, path: Path):
        if not path.exists():
            self.send_error(404, "index.html missing")
            return
        body = path.read_bytes()
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _read_body_json(self) -> dict:
        length = int(self.headers.get("Content-Length", "0") or "0")
        if length <= 0 or length > 262144:
            raise ValueError("Expected a nonempty JSON object up to 256 KiB")
        raw = self.rfile.read(length)
        body = json.loads(raw.decode("utf-8"))
        if not isinstance(body, dict) or not body:
            raise ValueError("Expected a nonempty JSON object")
        if not isinstance(body.get("persist", False), bool):
            raise ValueError("persist must be a boolean")
        return body

    def do_GET(self):
        parsed = urlparse(self.path)
        if parsed.path in ("/", "/index.html"):
            return self._send_html(self.html_path)
        if parsed.path == "/api/config":
            return self._send_json(200, {
                "ok": True,
                "config": read_live_config(),
                "presets": PRESETS,
            })
        if parsed.path == "/api/status":
            return self._send_json(200, {
                "ok": True,
                "status": read_live_status(),
            })
        self.send_error(404, "Not found")

    def do_POST(self):
        try:
            origin = self.headers.get("Origin")
            if origin and (urlparse(origin).netloc.lower() != self.headers.get("Host", "").lower()
                           or urlparse(origin).scheme not in ("http", "https")):
                return self._send_json(403, {"ok": False, "error": "Use the local control page"})
            self._handle_post()
        except (ValueError, OverflowError) as exc:
            self._send_json(400, {"ok": False, "error": str(exc)})
        except OSError as exc:
            self._send_json(503, {"ok": False, "error": str(exc)})

    def _handle_post(self):
        parsed = urlparse(self.path)
        try:
            body = self._read_body_json()
        except Exception as exc:
            return self._send_json(400, {"ok": False, "error": f"bad json: {exc}"})

        if parsed.path in ("/api/config", "/api/preset", "/api/genre"):
            persist = body.get("persist", False)
            with CONFIG_LOCK:
                cur = read_live_config()
                if parsed.path == "/api/preset":
                    name = body.get("preset")
                    if not isinstance(name, str) or name not in PRESETS:
                        raise ValueError("Unknown preset")
                    cur = dict(PRESETS[name], AudioGenre=cur["AudioGenre"])
                else:
                    patch = ({"AudioGenre": body.get("genre")} if parsed.path == "/api/genre" else
                             body.get("config", {k:v for k,v in body.items() if k != "persist"}))
                    if not isinstance(patch, dict) or not patch:
                        raise ValueError("Expected settings")
                    for key, value in patch.items():
                        if key not in BASE_DEFAULTS:
                            raise ValueError("Unknown setting " + key)
                        default = BASE_DEFAULTS[key]
                        if isinstance(default, bool):
                            valid = isinstance(value, bool)
                        elif isinstance(default, str):
                            valid = isinstance(value, str) and (value in (*PRESETS, "custom") if key == "Preset"
                                else value in ("80s_martial_arts", "90s_american_ninja", "realistic", "samurai_kurosawa", "anime_hyper"))
                        else:
                            valid = type(value) in (int, float) and math.isfinite(value)
                        if not valid:
                            raise ValueError("Invalid value for " + key)
                    cur.update(patch)
                saved = write_live_config(cur, persist=persist)
            return self._send_json(200, {"ok": True, "config": saved, "persisted": persist,
                                         "genre": saved["AudioGenre"], "preset": saved["Preset"]})

        if parsed.path == "/api/trigger":
            action = str(body.get("action", "")).strip().lower()
            if action not in ALLOWED_ACTIONS:
                return self._send_json(400, {"ok": False, "error": "unknown action"})
            if action == "save":
                with CONFIG_LOCK:
                    write_live_config(read_live_config(), persist=True)
            elif not atomic_write_json(LIVE_CMD_PATH, {"action": action, "ts": time.time()}):
                raise OSError("Could not write the preview command")
            return self._send_json(200, {"ok": True, "action": action})

        self.send_error(404, "Not found")


def _start_tts_duck_watcher(ctl_dir: Path):
    """Watch brain SSE say events and maintain timelight_tts_duck.json for all voices (Crew, Narrator, Host, Thoughts)."""
    events_url = os.environ.get("COMBAT_AUDIO_TTS_EVENTS_URL", "http://127.0.0.1:9160/events").strip()
    if not events_url:
        return
    duck_path = ctl_dir / "timelight_tts_duck.json"
    windows = []
    win_lock = threading.Lock()

    def _sse_reader():
        delay = 0.5
        while True:
            try:
                req = urllib.request.Request(events_url, headers={"Accept": "text/event-stream"})
                with urllib.request.urlopen(req, timeout=35) as resp:
                    kind = None
                    while True:
                        raw = resp.readline()
                        if not raw:
                            break
                        ln = raw.decode("utf-8", "replace").rstrip("\r\n")
                        if not ln:
                            kind = None
                            continue
                        if ln.startswith("event:"):
                            kind = ln[6:].strip()
                            continue
                        if kind != "say" or not ln.startswith("data:"):
                            continue
                        try:
                            d = json.loads(ln[5:])
                            if not isinstance(d, dict):
                                continue
                            secs = float(d.get("secs") or 0.0)
                            wait = float(d.get("wait") or 0.0)
                        except (TypeError, ValueError, OverflowError):
                            continue
                        if not math.isfinite(secs) or not math.isfinite(wait) or secs <= 0.05:
                            continue
                        delay = 0.5
                        now = time.time()
                        start_at = now + max(0.0, wait)
                        end_at = start_at + min(secs, 45.0) + 0.25
                        txt = str(d.get("text") or "")
                        who = txt.split(": ", 1)[0].strip() if ": " in txt else str(d.get("kind") or "voice")
                        say_kind = str(d.get("kind") or "")
                        with win_lock:
                            windows.append((start_at, end_at, who[:48], say_kind[:24]))
                            if len(windows) > 48:
                                del windows[:-32]
            except Exception:
                pass
            # Both EOF and connection errors need backoff. The server does not replay.
            time.sleep(delay)
            delay = min(3.0, delay * 2)

    def _ticker():
        last_active = None
        last_until_bucket = 0.0
        last_write = 0.0
        while True:
            now = time.time()
            with win_lock:
                windows[:] = [w for w in windows if w[1] > now - 1.0]
                active_wins = [w for w in windows if (w[0] - 0.10) <= now <= w[1]]
            active = len(active_wins) > 0
            until = max((w[1] for w in active_wins), default=0.0) if active else 0.0
            until_bucket = round(until, 1)
            need_write = (active != last_active) or (active and (until_bucket != last_until_bucket or (now - last_write) > 10.0))
            if need_write:
                payload = {
                    "active": active,
                    "until": round(until, 3),
                    "who": active_wins[-1][2] if active else "",
                    "kind": active_wins[-1][3] if active else "",
                    "t": round(now, 3),
                }
                if atomic_write_json(duck_path, payload):
                    last_active = active
                    last_until_bucket = until_bucket
                    last_write = now
                else:
                    time.sleep(0.12)
            time.sleep(0.06)

    threading.Thread(target=_sse_reader, name="tts-duck-sse", daemon=True).start()
    threading.Thread(target=_ticker, name="tts-duck-tick", daemon=True).start()


def main():
    global LIVE_CONFIG_PATH, LIVE_STATUS_PATH, LIVE_CMD_PATH, MOD_CONFIG_PATHS
    ap = argparse.ArgumentParser(description="TimeLight Dynamic Combat Audio [MeitouClient Only] WebGUI")
    ap.add_argument("--host", default="127.0.0.1", help="Bind address (default 127.0.0.1)")
    ap.add_argument("--port", type=int, default=int(os.environ.get("COMBAT_AUDIO_WEBGUI_PORT", "9203")))
    ap.add_argument("--mod-dir", default=None, help="Path to TimeLightDynamicCombatAudio mod folder")
    args = ap.parse_args()

    if args.mod_dir:
        LIVE_CONFIG_PATH, LIVE_STATUS_PATH, LIVE_CMD_PATH, MOD_CONFIG_PATHS = _detect_paths(args.mod_dir)

    ctl_dir = LIVE_CONFIG_PATH.parent
    if os.environ.get("COMBAT_AUDIO_TTS_EVENTS_URL") or ctl_dir == Path("/tmp/meitou-ctl"):
        _start_tts_duck_watcher(ctl_dir)

    server = ThreadingHTTPServer((args.host, args.port), AudioWebHandler)
    print(f"TimeLight Dynamic Combat Audio WebGUI listening on http://{args.host}:{args.port}/", flush=True)
    print(f"Live config: {LIVE_CONFIG_PATH}", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
