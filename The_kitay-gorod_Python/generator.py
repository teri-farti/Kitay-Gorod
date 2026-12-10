import math
import random
from blocks import BLOCK_TYPES, BLOCK_LENGTH

SPAWN_POINTS = [
    {"pos": (-239.75, 0.3, 97.94044),   "rot": (0, -15.111, 0)},
    {"pos": (-316.9, 0.3, 20.71),      "rot": (0, -9.748, 0)},
    {"pos": (-363.3, 0.3, 17.53),      "rot": (0, -9.748, 0)},
    {"pos": (-388.74, 0.31, -13.68766), "rot": (0, -94.436, 0)},
    {"pos": (-380.656, 0.3, -479.14),   "rot": (0, -165.347, 0)},
    {"pos": (-292.25, 0.3, -481.79),    "rot": (0, -177.205, 0)},
    {"pos": (-104.2348, 0.3, -487.5533),"rot": (0, -186.695, 0)},
    {"pos": (76.81181, 0.3, -433.8804), "rot": (0, -197.727, 0)},
    {"pos": (308.35, 0.3, -357.39),     "rot": (0, -226.614, 0)},
    {"pos": (308.05, 0.3, -119.24),     "rot": (0, -276.39, 0)},
    {"pos": (276.87, 0.3, 28.31),       "rot": (0, -282.042, 0)},
    {"pos": (206.62, 0.3, 222.09),      "rot": (0, -370.38, 0)},
    {"pos": (-25.63, 0.3, 186.47),      "rot": (0, -370.38, 0)},
    {"pos": (-123.4364, 0.3, 209.4213), "rot": (0, -377.702, 0)},
]

def generate_route(start_pos, rotation):
    route = []
    count = random.randint(10, 15)

    start_x, start_y, start_z = start_pos
    rot_x, rot_y, rot_z = rotation

    angle_rad = math.radians(rot_y)
    dir_x = math.sin(angle_rad)
    dir_z = math.cos(angle_rad)

    for i in range(count + 1):
        block_type = random.choice(BLOCK_TYPES) if i != count else "end"
        distance = i * BLOCK_LENGTH

        block = {
            "type": block_type,
            "x": round(start_x + dir_x * distance, 4),
            "y": start_y,
            "z": round(start_z + dir_z * distance, 4),
            "rotation": {
                "x": rot_x,
                "y": rot_y,
                "z": rot_z
            }
        }
        route.append(block)

    return route


def generate_all_routes():
    routes = []
    for idx, point in enumerate(SPAWN_POINTS, start=1):
        routes.append({
            "route_id": idx,
            "blocks": generate_route(point["pos"], point["rot"])
        })
    return routes