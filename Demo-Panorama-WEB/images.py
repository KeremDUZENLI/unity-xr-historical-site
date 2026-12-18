import os
import shutil
from PIL import Image

SCENE_FILES = [
    ("Daylight", "Demo-Panorama-Daylight_1.jpg"),
    ("Daylight", "Demo-Panorama-Daylight_2.jpg"),
    ("Daylight", "Demo-Panorama-Daylight_3.jpg"),
    ("Daylight", "Demo-Panorama-Daylight_4.jpg"),
    ("Daylight", "Demo-Panorama-Daylight_5.jpg"),
    ("Sunset", "Demo-Panorama-Sunset_1.jpg"),
    ("Sunset", "Demo-Panorama-Sunset_2.jpg"),
    ("Sunset", "Demo-Panorama-Sunset_3.jpg"),
    ("Sunset", "Demo-Panorama-Sunset_4.jpg"),
    ("Sunset", "Demo-Panorama-Sunset_5.jpg"),
]


def slice_panoramas():
    script_dir = os.path.dirname(os.path.abspath(__file__))
    image_dir = os.path.join(script_dir, "Images")
    unity_pano_root = os.path.abspath(
        os.path.join(script_dir, "..", "..", "..", "Assets", "Images", "Panoramas")
    )
    os.makedirs(image_dir, exist_ok=True)

    for subfolder, filename in SCENE_FILES:
        dst_path = os.path.join(image_dir, filename)
        src_path = os.path.join(unity_pano_root, subfolder, filename)

        if not os.path.exists(dst_path):
            if os.path.exists(src_path):
                shutil.copy2(src_path, dst_path)
            else:
                print(f"[WARNING] Missing source file: {src_path}")
                continue

        with Image.open(dst_path) as img:
            width, height = img.size
            if width != height:
                print(f"[SKIP] {filename} is already mono ({width}x{height}).")
                continue

            cropped_img = img.crop((0, 0, width, height // 2))
            cropped_img.save(dst_path, "JPEG", quality=90, optimize=True)
            print(f"[OK] Sliced {filename}: {width}x{height} -> {width}x{height // 2}")


if __name__ == "__main__":
    slice_panoramas()
