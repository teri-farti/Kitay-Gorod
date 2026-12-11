import math
import random

BLOCK_TYPES = [
    "straight"
]

BLOCK_LENGTH = 50

SPAWN_POINTS = [
    {"pos": (-239.75, 0.3, 97.94044),    "rot": (0, -15.111, 0)},
    {"pos": (-316.9, 0.3, 20.71),       "rot": (0, -9.748, 0)},
    {"pos": (-363.3, 0.3, 17.53),       "rot": (0, -9.748, 0)},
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

KITAY_GOROD_STREETS = {
    "ул. Маросейка": [
        "д. 2/15, стр. 1", "д. 3/13, стр. 1", "д. 4/2, стр. 1", "д. 5, стр. 1",
        "д. 6/8, стр. 1", "д. 7/8, стр. 1", "д. 8", "д. 9/2, стр. 1",
        "д. 10/1, стр. 1", "д. 11/4, стр. 1", "д. 12", "д. 13, стр. 1", "д. 15", "д. 17/6"
    ],
    "ул. Покровка": [
        "д. 1/13, стр. 1", "д. 2/1, стр. 1", "д. 3/7, стр. 1А", "д. 4, стр. 1",
        "д. 6", "д. 8", "д. 9, стр. 1", "д. 10, стр. 1",
        "д. 11", "д. 12, стр. 1", "д. 14/2, стр. 1", "д. 15/16", "д. 17, стр. 1", "д. 19"
    ],
    "Лубянский проезд": [
        "д. 3/6, стр. 1", "д. 5, стр. 1", "д. 7, стр. 1", "д. 9, стр. 1",
        "д. 11/1, стр. 1", "д. 13", "д. 15, стр. 2", "д. 17",
        "д. 19, стр. 1", "д. 21, стр. 1", "д. 25, стр. 1", "д. 27/1, стр. 1"
    ],
    "Китайгородский проезд": [
        "д. 3, стр. 1", "д. 5, стр. 1", "д. 7, стр. 1", "д. 7, стр. 2",
        "д. 7, стр. 3", "д. 9, стр. 1", "д. 9, стр. 2", "д. 9, стр. 5",
        "д. 9, стр. 8", "д. 9, стр. 10"
    ],
    "Большой Спасоглинищевский пер.": [
        "д. 2/4, стр. 2", "д. 3, стр. 1", "д. 4", "д. 5/4, стр. 5",
        "д. 6/1", "д. 8", "д. 9/1, стр. 4", "д. 9/1, стр. 7",
        "д. 9/1, стр. 10", "д. 10"
    ],
    "Большой Златоустинский пер.": [
        "д. 1, стр. 1", "д. 2/13, стр. 1", "д. 3/5, стр. 1", "д. 4",
        "д. 5", "д. 6, стр. 1", "д. 7, стр. 1", "д. 8",
        "д. 9", "д. 11/1"
    ],
    "ул. Солянка": [
        "д. 1/2, стр. 1", "д. 2/6, стр. 1", "д. 3, стр. 1", "д. 4, стр. 1",
        "д. 6", "д. 7, стр. 1", "д. 8", "д. 9, стр. 1",
        "д. 11/6, стр. 1", "д. 12/14, стр. 1", "д. 14/2, стр. 1", "д. 15"
    ],
    "ул. Варварка": [
        "д. 1, стр. 1", "д. 2", "д. 4", "д. 5/10, стр. 1",
        "д. 7/11, стр. 1", "д. 8", "д. 10", "д. 11, стр. 1",
        "д. 12", "д. 14, стр. 1", "д. 15, стр. 1"
    ],
    "ул. Ильинка": [
        "д. 3/8, стр. 1", "д. 4", "д. 5/2", "д. 6/1, стр. 1",
        "д. 7/3", "д. 8, стр. 1", "д. 9, стр. 1", "д. 10/2",
        "д. 12", "д. 13/19, стр. 1", "д. 15"
    ],
    "Армянский пер.": [
        "д. 1/8, стр. 1", "д. 2, стр. 1", "д. 3/5, стр. 1", "д. 4",
        "д. 5, стр. 1", "д. 6", "д. 7", "д. 9, стр. 1",
        "д. 11/2А", "д. 13"
    ],
    "Колпачный пер.": [
        "д. 3, стр. 2", "д. 4, стр. 1", "д. 5, стр. 1", "д. 6, стр. 2",
        "д. 7, стр. 2", "д. 8, стр. 1", "д. 9А, стр. 1", "д. 10/7, стр. 1",
        "д. 11", "д. 14/5"
    ],
    "Старосадский пер.": [
        "д. 1/12", "д. 3, стр. 1", "д. 5/8, стр. 1", "д. 6/12, стр. 1",
        "д. 7/10, стр. 1", "д. 8", "д. 9", "д. 10, стр. 1",
        "д. 11/1, стр. 1", "д. 12"
    ],
    "Кривоколенный пер.": [
        "д. 3, стр. 1", "д. 4, стр. 1", "д. 5, стр. 1", "д. 7",
        "д. 8", "д. 9, стр. 1", "д. 10, стр. 1", "д. 11/13, стр. 1",
        "д. 12, стр. 1", "д. 14, стр. 1"
    ],
    "Хохловский пер.": [
        "д. 3, стр. 1", "д. 5/14", "д. 7-9, стр. 2", "д. 10, стр. 1",
        "д. 11, стр. 1", "д. 12", "д. 13, стр. 1", "д. 14, стр. 1",
        "д. 15", "д. 16, стр. 1"
    ],
}


def build_route_addresses():
    num_streets = random.choice([2, 3])
    if num_streets == 3:
        counts = [5, 5, 5]
    else:
        first = random.randint(5, 10)
        second = random.randint(5, min(10, 15 - first))
        counts = [first, second]

    chosen_streets = random.sample(list(KITAY_GOROD_STREETS.keys()), num_streets)

    addresses = []
    streets_info = []

    for street_name, house_count in zip(chosen_streets, counts):
        all_houses = KITAY_GOROD_STREETS[street_name]
        start_idx = random.randint(0, len(all_houses) - house_count)
        selected_houses = all_houses[start_idx : start_idx + house_count]

        streets_info.append({
            "street": street_name,
            "houses_count": house_count
        })

        for house in selected_houses:
            addresses.append({
                "street": street_name,
                "house": house,
                "address": f"{street_name}, {house}"
            })

    return addresses, streets_info


def generate_route(start_pos, rotation):
    route = []
    addresses, streets_info = build_route_addresses()
    count = len(addresses)

    start_x, start_y, start_z = start_pos
    rot_x, rot_y, rot_z = rotation

    angle_rad = math.radians(rot_y)
    dir_x = math.sin(angle_rad)
    dir_z = math.cos(angle_rad)

    for i in range(count + 1):
        is_end = (i == count)
        block_type = "end" if is_end else random.choice(BLOCK_TYPES)
        distance = i * BLOCK_LENGTH

        addr_data = addresses[i] if not is_end else {
            "street": "",
            "house": "",
            "address": ""
        }

        block = {
            "type": block_type,
            "street": addr_data["street"],
            "house": addr_data["house"],
            "address": addr_data["address"],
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

    return route, streets_info


def generate_all_routes():
    routes = []
    for idx, point in enumerate(SPAWN_POINTS, start=1):
        blocks, streets_info = generate_route(point["pos"], point["rot"])
        routes.append({
            "route_id": idx,
            "streets": streets_info,
            "blocks": blocks
        })
    return routes