import random
from flask import Flask, jsonify, request
from generator import generate_all_routes
from obstacles import generate_obstacle_slots
import dialogs
import dialogs_school

app = Flask(__name__)

# True = школьная версия
# False = оригинальная версия
USE_SCHOOL_DIALOGS = False

CITY_NAME = "Москва, Китай-город"
CURRENT_ROUTES = []


def get_active_pack(mode_arg=""):
    m = mode_arg.lower()
    use_school = (m == "school") if m in ("school", "orig") else USE_SCHOOL_DIALOGS
    return dialogs_school.get_dialogs() if use_school else dialogs.get_dialogs()


def pick_random_target():
    valid_targets = []
    for r in CURRENT_ROUTES:
        for b in r["blocks"]:
            if b["type"] != "end" and b["address"]:
                valid_targets.append({
                    "route_id": r["route_id"],
                    "street": b["street"],
                    "house": b["house"],
                    "address": b["address"]
                })
    if valid_targets:
        return random.choice(valid_targets)
    return {
        "route_id": 1,
        "street": "ул. Маросейка",
        "house": "д. 8",
        "address": "ул. Маросейка, д. 8"
    }


@app.route("/generate", methods=["GET"])
def get_route():
    global CURRENT_ROUTES
    pack = get_active_pack(request.args.get("mode", ""))
    CURRENT_ROUTES = generate_all_routes()
    obstacle_slots = generate_obstacle_slots(CURRENT_ROUTES)
    target = pick_random_target()

    order = {
        "city": CITY_NAME,
        "route_id": target["route_id"],
        "street": target["street"],
        "house": target["house"],
        "delivery_point": target["address"],
        "time": 120
    }
    return jsonify({
        "order": order,
        "routes": CURRENT_ROUTES,
        "obstacles": obstacle_slots,
        "dialogs": pack
    })


@app.route("/new_order", methods=["GET"])
def get_new_order():
    target = pick_random_target()
    return jsonify({
        "city": CITY_NAME,
        "route_id": target["route_id"],
        "street": target["street"],
        "house": target["house"],
        "delivery_point": target["address"],
        "time": 120
    })


@app.route("/dialogs", methods=["GET"])
def dialogue_pack():
    # Changing the dialogue setting must leave routes and orders intact.
    return jsonify(get_active_pack(request.args.get("mode", "school")))


@app.route("/dialog", methods=["GET"])
def random_dialog():
    npc = request.args.get("npc", "curator").lower()
    kind = request.args.get("kind", "ask").lower()
    pack = get_active_pack(request.args.get("mode", ""))

    section = pack.get(npc, {})
    ru_list = section.get(f"{kind}Ru", [])
    en_list = section.get(f"{kind}En", [])

    if not ru_list:
        return jsonify({"ru": "", "en": ""})

    idx = random.randrange(len(ru_list))
    ru_line = ru_list[idx]
    en_line = en_list[idx] if idx < len(en_list) else ru_line
    return jsonify({"ru": ru_line, "en": en_line})


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=5000, debug=False)
