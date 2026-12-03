"""Generate the WPF drawing and Windows icons from the reviewed brand SVG.

Dependencies: python -m pip install pillow
"""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "Bloxstrap"
IMAGES = ROOT / "Images"


def main():
    root = ET.parse(IMAGES / "DogePortrait.svg").getroot()
    x, y, width, height = map(int, root.attrib["viewBox"].split())
    with tempfile.TemporaryDirectory() as tmp:
        temp = Path(tmp)

        dictionary = ET.Element("ResourceDictionary", {
            "xmlns": "http://schemas.microsoft.com/winfx/2006/xaml/presentation",
            "xmlns:x": "http://schemas.microsoft.com/winfx/2006/xaml"})
        image = ET.SubElement(dictionary, "DrawingImage", {"x:Key": "DogeStrapLogo"})
        group = ET.SubElement(ET.SubElement(image, "DrawingImage.Drawing"), "DrawingGroup")
        ET.SubElement(group, "GeometryDrawing", Brush="Transparent",
                      Geometry=f"M{x},{y} h{width} v{height} h{-width} Z")
        for path in root:
            if path.tag.split("}")[-1] != "path" or set(path.attrib) - {"fill", "d", "fill-opacity"}:
                raise ValueError("Unsupported SVG element")
            alpha = round(255 * float(path.get("fill-opacity", "1")))
            brush = f"#{alpha:02x}{path.attrib['fill'][1:]}"
            ET.SubElement(group, "GeometryDrawing", Brush=brush,
                          Geometry="F1 " + path.attrib["d"])
        ET.indent(dictionary)
        xaml = APP / "UI/Style/DogeStrapLogo.xaml"
        ET.ElementTree(dictionary).write(xaml, encoding="utf-8", xml_declaration=True)

        # Rasterize the very same vector drawing for Win32 consumers.
        render = """
Add-Type -AssemblyName PresentationCore,PresentationFramework
$dictionary = [Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText($env:DOGE_XAML))
$visual = New-Object Windows.Media.DrawingVisual
$context = $visual.RenderOpen()
$context.DrawImage($dictionary['DogeStrapLogo'], [Windows.Rect]::new(0,0,1024,1024))
$context.Close()
$bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(1024,1024,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($visual)
$encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$stream = [IO.File]::Create($env:DOGE_RENDER)
try { $encoder.Save($stream) } finally { $stream.Dispose() }
"""
        preview = temp / "render.png"
        subprocess.run(["powershell.exe", "-NoProfile", "-STA", "-Command", "$ErrorActionPreference='Stop'\n" + render],
                       env={**os.environ, "DOGE_XAML": str(xaml), "DOGE_RENDER": str(preview)}, check=True)
        with Image.open(preview) as raster:
            sizes = [(s, s) for s in (16, 20, 24, 32, 40, 48, 64, 96, 128, 256)]
            raster.save(APP / "DogeStrap.ico", sizes=sizes)
        shutil.copyfile(APP / "DogeStrap.ico", APP / "Resources/IconDogeStrap.ico")


if __name__ == "__main__":
    main()
