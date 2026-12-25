"""Package the Unity Linux x86_64 player with offline routes and traffic."""
import json
import random
import tarfile
from pathlib import Path

from generator import generate_all_routes
from obstacles import generate_obstacle_slots

RELEASE = Path(__file__).resolve().parents[1] / "The_kitay-gorod/Build/Release"
ROOT = RELEASE / "Linux-2.1.0"
PLAYER = ROOT / "KitayGorod.x86_64"
DATA = ROOT / "KitayGorod_Data"
ARCHIVE = RELEASE / "KitayGorod-2.1.0-Linux-x86_64.tar.gz"


def shift(index):
    routes = generate_all_routes()
    route = random.choice(routes)
    target = random.choice(route["blocks"][:-1])
    order = dict(city="Москва, Китай-город", route_id=route["route_id"],
                 street=target["street"], house=target["house"],
                 delivery_point=target["address"], time=120)
    return dict(order=order, routes=routes,
                obstacles=generate_obstacle_slots(routes, seed=index))


def permissions(info):
    info.uid = info.gid = 0
    info.uname = info.gname = ""
    info.mode = 0o755 if info.isdir() or info.name.endswith((".x86_64", ".so", "/UnityCrashHandler64")) else 0o644
    return info


def package():
    with PLAYER.open("rb") as stream:
        header = stream.read(20)
    if header[:5] != b"\x7fELF\x02" or header[18:20] != b"\x3e\x00":
        raise ValueError("Expected an x86_64 Linux player")
    if not (ROOT / "UnityPlayer.so").exists() or not (DATA / "Managed/Assembly-CSharp.dll").exists():
        raise ValueError("Incomplete Linux player")
    shifts = DATA / "StreamingAssets/Shifts"
    shifts.mkdir(parents=True, exist_ok=True)
    random.seed(210)
    for i in range(128):
        (shifts / f"{i:03}.json").write_text(json.dumps(shift(i), ensure_ascii=False,
            separators=(",", ":")), encoding="utf-8")
    with tarfile.open(ARCHIVE, "w:gz", compresslevel=5) as archive:
        for path in sorted(ROOT.rglob("*")):
            if "DoNotShip" in str(path) or path.name.startswith("KitayGorodBackend.exe"):
                continue
            archive.add(path, arcname=path.relative_to(RELEASE).as_posix(), recursive=False, filter=permissions)
    with tarfile.open(ARCHIVE) as archive:
        members = archive.getmembers()
        assert archive.getmember(f"{ROOT.name}/{PLAYER.name}").mode == 0o755
        assert sum("/Shifts/" in m.name and m.isfile() for m in members) == 128
        assert not any(m.name.endswith(".exe") and "Backend" in m.name for m in members)
    print(ARCHIVE, ARCHIVE.stat().st_size)


if __name__ == "__main__":
    package()

