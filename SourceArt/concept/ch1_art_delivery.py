"""Local art handoff bookkeeping only; no image generation or editing."""
import sys, json, pathlib, struct, datetime
ROOT = pathlib.Path(__file__).resolve().parent.parent
def record(task_id, source, filename, notes):
    import shutil
    dst = ROOT / 'concept' / filename
    if dst.exists():
        raise FileExistsError(dst)
    shutil.copy2(source, dst)
    with dst.open('rb') as f:
        header = f.read(24)
    width, height = struct.unpack('>II', header[16:24])
    manifest = ROOT / 'concept' / 'ART-120-126_delivery_manifest.json'
    data = json.loads(manifest.read_text(encoding='utf-8')) if manifest.exists() else []
    entry = dict(id=task_id, filename=filename, path=str(dst), source=source, width=width, height=height, notes=notes, tool='built-in image_gen; model version not exposed')
    data.append(entry)
    manifest.write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(entry,ensure_ascii=False))
if __name__ == '__main__':
    record(*sys.argv[1:])
