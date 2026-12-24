#!/usr/bin/env python3
"""Download and structurally validate CC BY 4.0 small-ruminant GLB sources."""
import json
import struct
import sys
import urllib.request
from pathlib import Path

ASSETS = {
    "goat": {"url": "https://vinish-models.pages.dev/farm-animals/goat.glb",
             "animations": {"idle", "walk", "trot", "gallop", "graze", "rear"}},
    "sheep": {"url": "https://vinish-models.pages.dev/farm-animals/sheep.glb",
              "animations": {"idle", "walk", "trot", "gallop", "graze"}},
}
MAX_BYTES = 40 * 1024 * 1024


def inspect_glb(data, required):
    if len(data) < 20:
        raise ValueError("File too small to be GLB")
    magic, version, declared = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or declared != len(data):
        raise ValueError("Invalid GLB 2.0 header or declared file length")
    offset, document = 12, None
    while offset + 8 <= len(data):
        size, kind = struct.unpack_from("<I4s", data, offset)
        offset += 8
        end = offset + size
        if end > len(data):
            raise ValueError("GLB chunk exceeds file boundary")
        if kind == b"JSON":
            document = json.loads(data[offset:end].decode("utf-8").rstrip(" \\t\\r\\n\\0"))
            break
        offset = end
    if document is None:
        raise ValueError("Missing GLB JSON chunk")
    meshes, nodes = document.get("meshes", []), document.get("nodes", [])
    animations = document.get("animations", [])
    if not meshes or not nodes:
        raise ValueError("No mesh or node data")
    names = {str(a.get("name", "")).strip().lower() for a in animations}
    names.discard("")
    missing = sorted(required - names)
    if missing:
        raise ValueError("Missing expected clips: " + ", ".join(missing))
    return {"mesh_count": len(meshes), "node_count": len(nodes),
            "animation_names": sorted(names), "has_skins": bool(document.get("skins")),
            "has_materials": bool(document.get("materials")),
            "has_images": bool(document.get("images")), "byte_length": len(data)}


def main():
    output = Path(sys.argv[1] if len(sys.argv) > 1 else "artifacts/small-ruminants")
    output.mkdir(parents=True, exist_ok=True)
    report = {"source": "Vinish.Dev Farm Animals", "license": "CC BY 4.0", "assets": {}}
    failures = []
    for animal, item in ASSETS.items():
        path = output / (animal + ".glb")
        try:
            request = urllib.request.Request(item["url"], headers={"User-Agent": "LivestockDynasty-AssetValidation/1.0"})
            with urllib.request.urlopen(request, timeout=45) as response:
                data = response.read(MAX_BYTES + 1)
            if len(data) > MAX_BYTES:
                raise ValueError("Asset exceeds 40 MiB safety limit")
            path.write_bytes(data)
            report["assets"][animal] = inspect_glb(data, item["animations"])
            print("PASS", animal, report["assets"][animal])
        except Exception as exc:
            failures.append(animal + ": " + str(exc))
            print("FAIL", animal, exc, file=sys.stderr)
            path.unlink(missing_ok=True)
    (output / "validation-report.json").write_text(json.dumps(report, indent=2) + "\\n", encoding="utf-8")
    if failures:
        print("\\n".join(failures), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
