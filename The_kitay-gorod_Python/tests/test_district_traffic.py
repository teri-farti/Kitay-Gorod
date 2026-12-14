import math
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from obstacles import generate_obstacle_slots
from app import app


class DistrictTrafficTests(unittest.TestCase):
    def setUp(self):
        # A street far from the origin makes invented hub shortcuts detectable.
        self.routes = [{"blocks": [
            {"type": "straight", "x": 400, "y": .3, "z": 500 + i * 50,
             "rotation": {"y": 0}} for i in range(100)
        ]}]

    def test_traffic_stays_on_generated_street_without_radial_shortcuts(self):
        slots = generate_obstacle_slots(self.routes, seed=7)
        moving = [slot for slot in slots if slot["speed"] > 0]
        self.assertTrue(moving)
        for slot in moving:
            self.assertAlmostEqual(slot["startX"], slot["endX"])
            self.assertGreater(slot["startX"], 394)
            self.assertGreaterEqual(min(slot["startZ"], slot["endZ"]), 479)
            self.assertGreater(abs(slot["endZ"] - slot["startZ"]), 1)

    def test_car_density_is_reduced_and_pedestrians_remain(self):
        cars = people = 0
        for seed in range(10):
            slots = generate_obstacle_slots(self.routes, seed=seed)
            cars += sum(slot["type"] == "car" for slot in slots)
            people += sum(slot["type"] == "person" for slot in slots)
        self.assertGreater(cars, 400)
        self.assertLess(cars, 800)  # 10 * 100 blocks * 4 slots * ~15%.
        self.assertGreater(people, cars * 3)

    def test_generate_api_keeps_unity_payload_compatible(self):
        with app.test_client() as client:
            response = client.get("/generate?mode=school")
            self.assertEqual(response.status_code, 200)
            data = response.get_json()
            self.assertEqual(len(data["routes"]), 14)
            self.assertTrue(data["order"]["delivery_point"])
            self.assertTrue(data["dialogs"])
            self.assertTrue(data["obstacles"])
            for slot in data["obstacles"]:
                for field in ("x", "y", "z", "rotY", "speed", "startX", "startZ", "endX", "endZ"):
                    self.assertTrue(math.isfinite(slot[field]))
                if slot["speed"] > 0:
                    self.assertGreater(math.hypot(slot["endX"] - slot["startX"], slot["endZ"] - slot["startZ"]), 1)


if __name__ == "__main__":
    unittest.main()
