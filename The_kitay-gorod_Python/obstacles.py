import random
import math

def generate_obstacle_slots(routes, seed=None):
    rng = random.Random(seed)
    slots = []

    sub_positions = [-18.0, -6.0, 6.0, 18.0]
    first_blocks = []

    for route in routes:
        blocks = route.get("blocks", [])
        road_blocks = [b for b in blocks if b.get("type") != "end"]
        if not road_blocks:
            continue

        first_blocks.append(road_blocks[0])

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
                    if rng.random() < 0.45:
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
                            walk_offset = side * rng.uniform(4.2, 4.9)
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

                        if rng.random() < 0.30:
                            curb_offset = side * rng.uniform(4.45, 4.85)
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

                        if rng.random() < 0.38:
                            outer_offset = side * rng.uniform(5.05, 5.45)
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

    if first_blocks:
        base_y = float(first_blocks[0].get("y", 0.3))
        safe_inner_r = 22.0

        for fb in first_blocks:
            fx_end = float(fb.get("x", 0.0))
            fz_end = float(fb.get("z", 0.0))
            dist = math.hypot(fx_end, fz_end)
            if dist < 35.0:
                continue

            ux_dir = fx_end / dist
            uz_dir = fz_end / dist
            rx_dir = uz_dir
            rz_dir = -ux_dir
            rot_deg = math.degrees(math.atan2(ux_dir, uz_dir))

            d_min = safe_inner_r + 6.0
            d_max = max(d_min + 10.0, dist - 26.0)

            if rng.random() < 0.38:
                lane_side = rng.choice([-1, 1])
                lane_off = lane_side * 1.85
                d_cur = rng.uniform(d_min, d_max)
                sx = ux_dir * d_min + rx_dir * lane_off
                sz = uz_dir * d_min + rz_dir * lane_off
                ex = ux_dir * d_max + rx_dir * lane_off
                ez = uz_dir * d_max + rz_dir * lane_off
                if lane_side < 0:
                    sx, sz, ex, ez = ex, ez, sx, sz
                    c_rot = (rot_deg + 180.0) % 360.0
                else:
                    c_rot = rot_deg
                slots.append({
                    "type": "car",
                    "x": round(ux_dir * d_cur + rx_dir * lane_off, 2),
                    "y": round(base_y, 3),
                    "z": round(uz_dir * d_cur + rz_dir * lane_off, 2),
                    "rotY": round(c_rot, 1),
                    "speed": round(rng.uniform(8.5, 12.5), 2),
                    "startX": round(sx, 2),
                    "startZ": round(sz, 2),
                    "endX": round(ex, 2),
                    "endZ": round(ez, 2)
                })

            if rng.random() < 0.55:
                side = rng.choice([-1, 1])
                w_off = side * rng.uniform(4.2, 5.0)
                d_cur = rng.uniform(d_min, d_max)
                sx = ux_dir * d_min + rx_dir * w_off
                sz = uz_dir * d_min + rz_dir * w_off
                ex = ux_dir * d_max + rx_dir * w_off
                ez = uz_dir * d_max + rz_dir * w_off
                slots.append({
                    "type": "person",
                    "x": round(ux_dir * d_cur + rx_dir * w_off, 2),
                    "y": round(base_y, 3),
                    "z": round(uz_dir * d_cur + rz_dir * w_off, 2),
                    "rotY": round(rot_deg, 1),
                    "speed": round(rng.uniform(1.8, 3.1), 2),
                    "startX": round(sx, 2),
                    "startZ": round(sz, 2),
                    "endX": round(ex, 2),
                    "endZ": round(ez, 2)
                })

            if rng.random() < 0.42:
                side = rng.choice([-1, 1])
                d_cur = rng.uniform(d_min + 2.0, d_max - 2.0)
                t_type = rng.choice(["trash", "bush"])
                off = side * (4.65 if t_type == "trash" else 5.35)
                tx = round(ux_dir * d_cur + rx_dir * off, 2)
                tz = round(uz_dir * d_cur + rz_dir * off, 2)
                slots.append({
                    "type": t_type,
                    "x": tx,
                    "y": round(base_y, 3),
                    "z": tz,
                    "rotY": round(rng.uniform(0.0, 360.0), 1),
                    "speed": 0.0,
                    "startX": tx,
                    "startZ": tz,
                    "endX": tx,
                    "endZ": tz
                })
    return slots