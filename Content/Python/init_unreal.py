"""Whispering Wilds editor RPC bootstrap.

Loaded automatically by the Unreal Editor Python plugin (Content/Python/init_unreal.py).
It polls a command file and executes Python inside the editor's game thread, so the
agent can script level edits, PIE sessions and in-engine screenshots reliably.

Protocol
    write  Saved/WWRPC/cmd.json   {"id": "<unique>", "code": "<python>"}
    read   Saved/WWRPC/res.json   {"id": ..., "ok": bool, "result": str, "error": str}

The executed code runs with `unreal`, `os`, `json` and `traceback` in scope and may
assign a value to `result` to return data. Nothing is written unless `result` is set.
"""

import json
import os
import traceback

import unreal

RPC_DIR = r"D:/TheWhisperingWilds/Saved/WWRPC"
CMD_PATH = os.path.join(RPC_DIR, "cmd.json")
RES_PATH = os.path.join(RPC_DIR, "res.json")

_LAST_KEY = [None]


def _log(msg):
    try:
        unreal.log("[WWRPC] " + str(msg))
    except Exception:
        pass


def _handle():
    if not os.path.exists(CMD_PATH):
        return
    try:
        st = os.stat(CMD_PATH)
    except OSError:
        return
    key = (st.st_mtime_ns, st.st_size)
    if key == _LAST_KEY[0]:
        return
    _LAST_KEY[0] = key
    try:
        with open(CMD_PATH, "r", encoding="utf-8") as handle:
            request = json.load(handle)
    except Exception:
        return

    scope = {
        "unreal": unreal,
        "os": os,
        "json": json,
        "traceback": traceback,
        "__name__": "__wwrpc__",
    }
    payload = {"id": request.get("id"), "ok": True, "result": None, "error": None}
    try:
        exec(request.get("code", ""), scope)
        if "result" in scope:
            payload["result"] = repr(scope["result"])
    except Exception:
        payload["ok"] = False
        payload["error"] = traceback.format_exc()

    try:
        os.makedirs(RPC_DIR, exist_ok=True)
        tmp = RES_PATH + ".tmp"
        with open(tmp, "w", encoding="utf-8") as handle:
            json.dump(payload, handle)
        os.replace(tmp, RES_PATH)
        _log("handled %s ok=%s" % (payload["id"], payload["ok"]))
    except Exception:
        _log("failed to write result: " + traceback.format_exc())


def _tick(_delta_seconds):
    try:
        _handle()
    except Exception:
        _log("tick error: " + traceback.format_exc())


def _register():
    for name in (
        "register_slate_post_tick_callback",
        "register_slate_pre_tick_callback",
        "register_editor_performance_tick_callback",
    ):
        register = getattr(unreal, name, None)
        if register is None:
            continue
        try:
            register(_tick)
            _log("ready via " + name)
            return True
        except Exception:
            continue
    return False


try:
    os.makedirs(RPC_DIR, exist_ok=True)
except Exception:
    pass

if not _register():
    _log("could not register a tick callback; RPC disabled")
