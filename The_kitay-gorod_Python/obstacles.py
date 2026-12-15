import random
import math

def generate_obstacle_slots(routes, seed=None):
    rng = random.Random(seed)
    slots = []

    sub_positions = [-18.0, -6.0, 6.0, 18.0]

    for route in routes:
        blocks = route.get("blocks", [])
        road_blocks = [b for b in blocks if b.get("type") != "end"]
        if not road_blocks:
            continue

        segments = []
        cur_seg = [road_blocks[0]]
        for b in road_blocks[1:]:
            prev_rot = float(cur_seg[-1].get("rotation", {}).get("y", 0.0))
            cur_rot = float(b.get("rotation", {}).get("y", 0.0))
            if abs(cur_rot - prev_rot) < 0.5:
                cur_seg.append(b)
            else:
                segments.append(cur_seg)
                cur_seg = [b]
        segments.append(cur_seg)

        for seg in segments:
            first_b = seg[0]
            rot_y = float(first_b.get("rotation", {}).get("y", 0.0))
            angle_rad = math.radians(rot_y)
            fx = math.sin(angle_rad)
            fz = math.cos(angle_rad)
            rx = fz
            rz = -fx

            origin_x = float(first_b.get("x", 0.0))
            origin_y = float(first_b.get("y", 0.3))
            origin_z = float(first_b.get("z", 0.0))

            min_along = -21.0
            max_along = (len(seg) - 1) * 50.0 + 21.0

            for idx, block in enumerate(seg):
                bx = float(block.get("x", 0.0))
                by = float(block.get("y", origin_y))
                bz = float(block.get("z", 0.0))
                block_base_along = idx * 50.0

                for sub in sub_positions:
                    if rng.random() < 0.15:
                        lane_side = rng.choice([-1, 1])
                        lane_offset = lane_side * 1.85
                        cur_along = block_base_along + sub + rng.uniform(-3.5, 3.5)

                        lane_start_x = origin_x + rx * lane_offset + fx * min_along
                        lane_start_z = origin_z + rz * lane_offset + fz * min_along
                        lane_end_x = origin_x + rx * lane_offset + fx * max_along
                        lane_end_z = origin_z + rz * lane_offset + fz * max_along

                        if lane_side > 0:
                            sx, sz, ex, ez = lane_start_x, lane_start_z, lane_end_x, lane_end_z
                            car_rot = rot_y
                        else:
                            sx, sz, ex, ez = lane_end_x, lane_end_z, lane_start_x, lane_start_z
                            car_rot = (rot_y + 180.0) % 360.0

                        slots.append({
                            "type": "car",
                            "x": round(origin_x + rx * lane_offset + fx * cur_along, 2),
                            "y": round(by, 3),
                            "z": round(origin_z + rz * lane_offset + fz * cur_along, 2),
                            "rotY": round(car_rot, 1),
                            "speed": round(rng.uniform(11.0, 17.5), 2),
                            "startX": round(sx, 2),
                            "startZ": round(sz, 2),
                            "endX": round(ex, 2),
                            "endZ": round(ez, 2)
                        })

                    for side in (-1, 1):
                        if rng.random() < 0.48:
                            walk_offset = side * rng.uniform(5.15, 5.85)
                            cur_along = block_base_along + sub + rng.uniform(-4.5, 4.5)
                            walk_dir = rng.choice([-1, 1])

                            p_start_x = origin_x + rx * walk_offset + fx * min_along
                            p_start_z = origin_z + rz * walk_offset + fz * min_along
                            p_end_x = origin_x + rx * walk_offset + fx * max_along
                            p_end_z = origin_z + rz * walk_offset + fz * max_along

                            if walk_dir > 0:
                                sx, sz, ex, ez = p_start_x, p_start_z, p_end_x, p_end_z
                                person_rot = rot_y
                            else:
                                sx, sz, ex, ez = p_end_x, p_end_z, p_start_x, p_start_z
                                person_rot = (rot_y + 180.0) % 360.0

                            slots.append({
                                "type": "person",
                                "x": round(origin_x + rx * walk_offset + fx * cur_along, 2),
                                "y": round(by, 3),
                                "z": round(origin_z + rz * walk_offset + fz * cur_along, 2),
                                "rotY": round(person_rot, 1),
                                "speed": round(rng.uniform(2.0, 3.8), 2),
                                "startX": round(sx, 2),
                                "startZ": round(sz, 2),
                                "endX": round(ex, 2),
                                "endZ": round(ez, 2)
                            })

                        place_trash = rng.random() < 0.30
                        if place_trash:
                            curb_offset = side * rng.uniform(6.6, 7.15)
                            along = sub + rng.uniform(-4.0, 4.0)
                            tx = round(bx + rx * curb_offset + fx * along, 2)
                            tz = round(bz + rz * curb_offset + fz * along, 2)
                            slots.append({
                                "type": "trash",
                                "x": tx,
                                "y": round(by, 3),
                                "z": tz,
                                "rotY": round(rot_y + (90.0 if side < 0 else -90.0), 1),
                                "speed": 0.0,
                                "startX": tx,
                                "startZ": tz,
                                "endX": tx,
                                "endZ": tz
                            })

                        if rng.random() < 0.38 and not place_trash:
                            outer_offset = side * rng.uniform(6.7, 7.15)
                            along = sub + rng.uniform(-4.5, 4.5)
                            ux = round(bx + rx * outer_offset + fx * along, 2)
                            uz = round(bz + rz * outer_offset + fz * along, 2)
                            slots.append({
                                "type": "bush",
                                "x": ux,
                                "y": round(by, 3),
                                "z": uz,
                                "rotY": round(rng.uniform(0.0, 360.0), 1),
                                "speed": 0.0,
                                "startX": ux,
                                "startZ": uz,
                                "endX": ux,
                                "endZ": uz
                            })

    return slots
