"""
Poly Haven(CC0, 무료·출처표기 불필요)에서 게임에 쓸 질감과 모델을 내려받는다.

  python -I Tools/fetch_polyhaven.py

- 이미 받은 파일은 건너뛴다 (다시 받으려면 해당 폴더를 지운다).
- 모델: FBX + 1k 색(jpg)·노멀(jpg) + 금속/매끄러움 마스크(512 png, arm에서 변환).
- 질감: 2k 색·노멀(jpg) + 마스크(512 png).
- 받은 뒤 Unity 메뉴 RecordedRoom/Setup Poly Haven Assets 를 실행하면 재질이 연결된다.
"""
import io
import json
import os
import sys
import urllib.request

from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_RecordedRoom", "ThirdParty", "PolyHaven")
UA = {"User-Agent": "RecordedRoomAssetFetcher/1.0"}

SURFACES = [
    "decrepit_wallpaper",   # 낡은 벽지
    "worn_plaster_wall",    # 복도 벽
    "peeling_painted_wall", # 창고방 벽
    "old_wood_floor",       # 바닥
    "laminate_floor_02",    # 방 바닥
    "dirty_tiles",          # 화장실·부엌 타일
    "ceiling_interior",     # 천장
    # 방송국 (챕터 1)
    "dirty_carpet",         # 로비·사무실 카펫
    "black_painted_planks", # 스튜디오 벽
    "concrete_floor_painted", # 스튜디오·창고 바닥
    "rubber_tiles",         # 음향실 바닥
]

MODELS = [
    # 큰 가구
    "Sofa_01", "ArmChair_01", "CoffeeTable_01", "vintage_cabinet_01", "wooden_bookshelf_worn",
    "old_bed_frame", "ClassicNightstand_01", "painted_wooden_cabinet_02", "painted_wooden_cabinet",
    "drawer_cabinet", "vintage_wooden_drawer_01", "WoodenTable_01", "steel_frame_shelves_01", "steel_frame_shelves_02",
    # 가전·생활
    "Television_01", "television_02", "vintage_microwave", "electric_stove", "vintage_electric_kettle", "boombox",
    # 소품
    "standing_picture_frame_01", "standing_picture_frame_02", "hanging_picture_frame_01", "hanging_picture_frame_02",
    "wall_clock", "vintage_telephone_wall_clock", "mantel_clock_01", "alarm_clock_01", "vintage_suitcase",
    "cardboard_box_01", "plastic_crate_01", "trashbag", "wheelchair_01", "vintage_crutches_01",
    "korean_fire_extinguisher_01", "pull_chain_light_socket", "lightbulb_01", "binder_notebook",
    "plastic_broom", "dustpan", "tea_set_01",
    # 유품·손에 드는 물건
    "vintage_pocket_watch", "cassette_player", "portable_cassette_player", "vintage_flashlight",
    # 방송국 (챕터 1)
    "metal_office_desk", "SchoolChair_01", "plastic_monobloc_chair_01", "clipboard", "office_notepads",
    "flood_lights", "projector_screen", "standing_chalkboard_01", "vintage_video_camera", "rubber_duck_toy",
    "garden_gnome", "industrial_storage_cart", "vintage_radio_transceiver", "Megaphone_01", "ornate_mirror_01",
    "wooden_crate_01", "power_box_01", "security_camera_01", "ladder_sectioned_01",
]


def get_json(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
        return json.load(r)


def get_bytes(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()


def save(path, data):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(data)


def mask_from_arm(arm_bytes, size=512):
    """arm(R=AO, G=거칠기, B=금속) → Unity Lit 마스크(R=금속, A=매끄러움)."""
    arm = Image.open(io.BytesIO(arm_bytes)).convert("RGB").resize((size, size), Image.BILINEAR)
    _, rough, metal = arm.split()
    smooth = rough.point(lambda v: 255 - v)
    black = Image.new("L", arm.size, 0)
    buf = io.BytesIO()
    Image.merge("RGBA", (metal, black, black, smooth)).save(buf, "PNG", optimize=True)
    return buf.getvalue()


def fetch(asset_id, kind, res):
    folder = os.path.join(ROOT, kind, asset_id)
    if os.path.isdir(folder) and any(n.endswith("_diff.jpg") for n in os.listdir(folder)):
        print(f"  건너뜀 {asset_id}")
        return 0
    files = get_json(f"https://api.polyhaven.com/files/{asset_id}")
    total = 0

    if kind == "Models":
        fbx = get_bytes(files["fbx"]["1k"]["fbx"]["url"])
        save(os.path.join(folder, f"{asset_id}.fbx"), fbx)
        total += len(fbx)

    # 질감 세트가 하나면 "Diffuse", 부품별이면 "body_diff", "glass_diff"... 처럼 나뉜다
    if "Diffuse" in files:
        sets = [("", "Diffuse", "nor_gl", "arm")]
    else:
        parts = sorted(k[:-5] for k in files if k.endswith("_diff"))
        sets = [(f"_{p}", f"{p}_diff", f"{p}_nor_gl", f"{p}_arm") for p in parts]

    for suffix, d_key, n_key, a_key in sets:
        fmt = "jpg" if "jpg" in files[d_key][res] else "png"
        diff = get_bytes(files[d_key][res][fmt]["url"])
        if fmt == "png":  # 부품별 질감은 png뿐이라 jpg로 줄여 저장
            buf = io.BytesIO()
            Image.open(io.BytesIO(diff)).convert("RGB").save(buf, "JPEG", quality=90)
            diff = buf.getvalue()
        save(os.path.join(folder, f"{asset_id}{suffix}_diff.jpg"), diff)
        total += len(diff)
        if n_key in files:
            nfmt = "jpg" if "jpg" in files[n_key][res] else "png"
            nor = get_bytes(files[n_key][res][nfmt]["url"])
            if nfmt == "png":
                buf = io.BytesIO()
                Image.open(io.BytesIO(nor)).convert("RGB").save(buf, "JPEG", quality=92)
                nor = buf.getvalue()
            save(os.path.join(folder, f"{asset_id}{suffix}_nor.jpg"), nor)
            total += len(nor)
        if a_key in files:
            afmt = "jpg" if "jpg" in files[a_key]["1k"] else "png"
            mask = mask_from_arm(get_bytes(files[a_key]["1k"][afmt]["url"]))
            save(os.path.join(folder, f"{asset_id}{suffix}_mask.png"), mask)
            total += len(mask)
    return total


def main():
    grand = 0
    print("질감")
    for a in SURFACES:
        try:
            grand += fetch(a, "Surfaces", "2k")
        except Exception as e:  # 하나 실패해도 나머지는 계속
            print(f"  실패 {a}: {e}", file=sys.stderr)
    print("모델")
    for a in MODELS:
        try:
            grand += fetch(a, "Models", "1k")
        except Exception as e:
            print(f"  실패 {a}: {e}", file=sys.stderr)

    credits = os.path.join(ROOT, "CREDITS.md")
    with open(credits, "w", encoding="utf-8") as f:
        f.write("# Poly Haven assets\n\nAll assets in this folder are from https://polyhaven.com and licensed CC0 (public domain).\n\n")
        for a in SURFACES + MODELS:
            f.write(f"- https://polyhaven.com/a/{a}\n")
    print(f"완료: 새로 받은 용량 {grand / 1024 / 1024:.1f} MB")


if __name__ == "__main__":
    main()
