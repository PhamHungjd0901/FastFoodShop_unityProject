"""Download the District 1 (Quan 1) models from Sketchfab into Assets/_Game/District1/Models/<key>/.

Sketchfab only allows downloads with your own account token:
  1. Sign in at sketchfab.com > Settings > Password & API > copy "API Token".
  2. In PowerShell:  $env:SKETCHFAB_API_TOKEN = "<token>"
  3. From the project folder:  python Tools/District1/download_sketchfab_models.py
     (add model keys to fetch only some, e.g. ... bitexco nha-tho)

Unity imports .glb/.gltf through the glTFast package (com.unity.cloud.gltfast).
Afterwards run Fast Food Prototype > Build District 1 (Quận 1) in Unity.
"""
import json
import os
import sys
import urllib.request
import zipfile
from pathlib import Path

# key -> (uid, title, author). Keys match District1Builder.Slots.
MODELS = {
    "plastic-chairs": ("0a6eafb63018479b98d29456dc3f6fc8", "Dirty Plastic Chairs & Tables (For Unity)", "CheeseARG3d"),
    "drink-cart": ("bb36c67963b340168f8d4ab9c194ed5e", "STREET SOFT DRINK VIETNAM - xe ban nuoc Viet Nam", "minchou19"),
    "dinh-doc-lap": ("2c4905c6a1fd4fb18981886a77ba4fa9", "Dinh Doc Lap Independence Palace", "danghoanghuy69"),
    "water-tank": ("2f584f889a0d46d0b81d26dfab5105fd", "Water Tank", "Mai.Huy"),
    "meat-stall": ("0cd04f3c727347d9899b52b9b88be871", "Vietnamese Meat Market stall", "ngdkh"),
    "banh-mi-cart": ("f45b8dfd3a874779ac18323399a10258", "BanhMi Cart", "ngdkh"),
    "vietnamese-bed": ("a81c405eb15c411bb0927f4492204642", "Vietnamese bed", "ngdkh"),
    "electric-pole": ("838358343f2a4a7e82cff10326207902", "Vietnam Electric Pole", "ngdkh"),
    "bitexco": ("94a5c0da9381435188cd9d40d31d45bf", "Bitexco Financial Tower", "Tyler_Dave"),
    "nha-tho": ("c3dfdc2be8504c4ba7ee076994a15108", "Notre-Dame Cathedral Basilica of Saigon", "goart"),
    "phone": ("4ff99cf17b164e7b9790638c5d2ef4ce", "Low Poly Mobile Phone", "k_nelms"),
    "paper-cup": ("1903f3873e2b44d2b71d37c2fa19f43a", "Paper Cup (Unperfect)", "RoboHoloclone12"),
    "street-light": ("1173b0c4d9b0400bbeaafbee0e94ca59", "Various Low-Poly Street Lights", "kmb_jr"),
    "chalkboard-sign": ("d989e2cf9a0744cb8bcb90c2560bb409", "Chalkboard_sign_V1", "clon6767"),
    "park-tree": ("73201f05280d48dcb10ed4ca362d69f8", "Tree low poly lowpoly", "00amza"),
    "cypress": ("a81126aa966b4664bb6185134e53415b", "Cypress Tree", "smaugthedeceiver"),
    "fountain": ("8580500134194ba5be3f6df7593049f2", "Fountain", "yorre.detavernier"),
    "bench": ("1400c9340d5049589deb43601462ac55", "Bench Wooden 01", "randombug"),
    "vario": ("6c67aa3f3c60455ba12780f442c65a81", "Vario PSX Style - Han66st", "Han66st"),
    "vinfast-vf3": ("ae07de4f566746aaa65aa6316c40066c", "Vinfast VF3 (9k faces)", "thanthanhtranvan7"),
    "house-1": ("7bbb52c44c13460eaa0892b44955c87f", "Vietnamese house", "nguyenhoanglam20100609"),
    "house-2": ("967b21d2961d43a5891ced3d6b9980a9", "Low Poly Vietnamese Urban House [Game Ready]", "rimichama"),
    "house-3": ("ed488f18482b4398b734ae73364daef2", "Low Poly 2 Floors Vietnamese House [Game Ready]", "rimichama"),
    "house-4": ("ee23032e59f54414ae4bfc6d7e153145", "Low Poly Vietnamese Urban House [Game Ready]", "rimichama"),
    "house-5": ("88fd692683004c47b69fb32b1c7ca12e", "Low Poly Vietnamese Urban House [Game Ready]", "rimichama"),
    "apartment": ("56fed4ab37084fbfaaff6beaddf71a15", "Chung cu Bau Cat 2 (Bau Cat 2 Apartment)", "Tyler_Dave"),
    # Not placed in the street scene: interior outlets, and a 5.3M-face padel court.
    "electrical-outlets": ("f94a348e79e6438eb5b3a10a0d7303fc", "Electrical Outlet Pack", "zirodesign"),
    "padel-court": ("a2028f2809674091b35dc03191a92b06", "Tennis Padel Galis Split", "Sergo_CRAFTSMAN"),
}
# "my old motocycle Supra Fit" (0981fa56...) is Editorial and not downloadable; motorbikes are built from primitives.

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets" / "_Game" / "District1" / "Models"


def api(url, token):
    req = urllib.request.Request(url, headers={"Authorization": "Token " + token})
    with urllib.request.urlopen(req) as r:
        return json.load(r)


def fetch(url, dest):
    with urllib.request.urlopen(url) as r, open(dest, "wb") as f:
        while chunk := r.read(1 << 20):
            f.write(chunk)


def main():
    token = os.environ.get("SKETCHFAB_API_TOKEN")
    if not token:
        sys.exit("Set SKETCHFAB_API_TOKEN first (see the top of this file).")
    keys = sys.argv[1:] or [k for k in MODELS if k not in ("electrical-outlets", "padel-court")]
    for key in keys:
        uid, title, _ = MODELS[key]
        folder = OUT / key
        if folder.exists() and any(folder.rglob("*.gl*")):
            print(f"[skip] {key}: already downloaded")
            continue
        folder.mkdir(parents=True, exist_ok=True)
        try:
            links = api(f"https://api.sketchfab.com/v3/models/{uid}/download", token)
        except Exception as e:  # 401 bad token, 403 not downloadable, 429 rate limit
            print(f"[fail] {key}: {e}")
            continue
        if "glb" in links:
            dest = folder / f"{key}.glb"
            print(f"[get ] {key}: glb {links['glb'].get('size', 0) / 1e6:.1f} MB")
            fetch(links["glb"]["url"], dest)
        elif "gltf" in links:
            dest = folder / f"{key}.zip"
            print(f"[get ] {key}: gltf {links['gltf'].get('size', 0) / 1e6:.1f} MB")
            fetch(links["gltf"]["url"], dest)
            with zipfile.ZipFile(dest) as z:
                for name in z.namelist():  # refuse paths that escape the folder
                    target = (folder / name).resolve()
                    if not str(target).startswith(str(folder.resolve())):
                        raise RuntimeError("unsafe path in zip: " + name)
                z.extractall(folder)
            dest.unlink()
        else:
            print(f"[fail] {key}: no glb/gltf link ({', '.join(links)})")
            continue
        print(f"[ ok ] {key}: {title}")
    print("Done. Switch to Unity and run Fast Food Prototype > Build District 1 (Quận 1).")


if __name__ == "__main__":
    main()
