import random
from flask import Flask, jsonify
from generator import generate_all_routes
from config import CITY_NAME, DELIVERY_POINTS, ORDER_TIME

app = Flask(__name__)
@app.route("/generate", methods=["GET"])
def get_route():

    route = generate_all_routes()

    delivery_point = random.choice(DELIVERY_POINTS)

    order = {
        "city": CITY_NAME,
        "delivery_point": delivery_point,
        "time": ORDER_TIME
    }
    response = {
        "order": order,
        "routes": route
    }
    return jsonify(response)


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=5000, debug=False)
