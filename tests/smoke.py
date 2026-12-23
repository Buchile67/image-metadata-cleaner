"""Run after build.cmd. Requires Pillow with AVIF, WebP and JPEG2000."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import sys
import shutil
from PIL import Image, PngImagePlugin, ImageSequence

exe = Path(__file__).resolve().parents[1] / "dist/ImageCleaner.exe"
secret = b"PRIVATE-CHECK-123456"
exif = Image.Exif()
exif[270] = secret.decode()
exif[274] = 6
exif[315] = secret.decode()
im = Image.effect_noise((80, 60), 40).convert("RGB")
other = Image.new("RGB", im.size, "red")
png = PngImagePlugin.PngInfo()
png.add_text("prompt", secret.decode())
png.add_itxt("workflow", secret.decode(), zip=True)
anim = dict(save_all=True, append_images=[other], duration=120, loop=3)
meta = dict(exif=exif.tobytes(), xmp=secret)

def frames(path):
    with Image.open(path) as img:
        return img.format, img.info.get("loop"), [
            (frame.size, frame.convert("RGBA").tobytes(), frame.info.get("duration"))
            for frame in ImageSequence.Iterator(img)]

def run(p, expected=0):
    proc = subprocess.run([exe, "--batch", p], capture_output=True, timeout=30)
    print(proc.stdout.decode("utf-8"))
    assert proc.returncode == expected, proc.stderr

with TemporaryDirectory() as temp:
    p = Path(temp)
    for name, fmt, options in [
        ("wrong.jpg","PNG",dict(pnginfo=png)),
        ("apng.png","PNG",dict(pnginfo=png, **anim)),
        ("progressive","JPEG",dict(progressive=True, **meta)),
        ("anim.gif","GIF",dict(comment=secret, **anim)),
        ("anim.webp","WEBP",dict(**meta, **anim)),
        ("test.webp","WEBP",meta),
        ("test.tif","TIFF",dict(tiffinfo={270:secret.decode()}, compression="tiff_lzw", save_all=True, append_images=[other])),
        ("test.bmp","BMP",{}),
        ("test.ico","ICO",{}),
        ("test.avif","AVIF",meta),
        ("test.jp2","JPEG2000",{}),
    ]:
        im.save(p/name, fmt, **options)
    with (p/"test.jp2").open("ab") as f:
        f.write((8+len(secret)).to_bytes(4,"big")+b"xml "+secret)
    if len(sys.argv)>1:
        shutil.copyfile(sys.argv[1],p/"sample.png")
    original = {f:f.read_bytes() for f in p.iterdir()}
    run(p)
    for f, data in original.items():
        out = p/"Cleaned"/f.name
        assert f.read_bytes()==data
        assert frames(f)==frames(out),f
        assert secret not in out.read_bytes(),f
        with Image.open(out) as result:
            assert not result.info.get("xmp") and 270 not in result.getexif(), f
            if result.format=="JPEG":
                assert result.getexif()[274]==6
            if result.format=="PNG":
                assert not result.text
        print("PASS",f.name,len(data),out.stat().st_size)
    before = {f:f.stat().st_mtime_ns for f in (p/"Cleaned").iterdir()}
    run(p)
    assert all(f.stat().st_mtime_ns==v for f,v in before.items())
    bad = p/"bad.png"
    bad.write_bytes((p/"wrong.jpg").read_bytes()[:-4])
    run(bad,1)
    assert not (p/"Cleaned"/bad.name).exists()

    # Synthetic column-major alpha payload. No user images or prompts required.
    import gzip
    for magic in (b"stealth_pngcomp", b"stealth_pnginfo", b"ordinary_alpha_"):
        payload = gzip.compress(secret) if magic.endswith(b"comp") else secret
        blob = magic + (len(payload)*8).to_bytes(4, "big") + payload
        src = im.convert("RGBA")
        src.putpixel((79, 59), (23, 42, 67, 70))
        expected = src.copy()
        for i, bit in enumerate("".join(format(v, "08b") for v in blob)):
            xy = divmod(i, src.height)
            src.putpixel(xy, src.getpixel(xy)[:3] + (254+int(bit),))
        path = p/(magic.decode()+".png")
        src.save(path)
        run(path)
        with Image.open(p/"Cleaned"/path.name) as cleaned:
            target = expected if magic.startswith(b"stealth") else src
            assert cleaned.tobytes() == target.tobytes()
        print("PASS",path.name)
