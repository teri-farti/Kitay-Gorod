import random
from flask import Flask, jsonify
from generator import generate_all_routes
from obstacles import generate_obstacle_slots

app = Flask(__name__)

CITY_NAME = "Москва, Китай-город"
CURRENT_ROUTES = []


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
        "obstacles": obstacle_slots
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


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=5000, debug=False)
