from pathlib import Path
import hashlib, json, zipfile
root = Path(__file__).resolve().parents[2]
folder = Path(__file__).parent / 'checkpoints'
folder.mkdir(exist_ok=True)
archive = folder / 'world-bend-lod-fog-2026-10-29.zip'
i = 1
while archive.exists():
    archive = folder / f'world-bend-lod-fog-2026-10-29-{i}.zip'
    i += 1
files = list((root / 'Assets/MalolosRush/WorldBendPreview').rglob('*'))
files += [root / name for name in ['Assets/MalolosRush/Scripts/PooledObject.cs', 'CLAUDE.md', 'docs/NEXT_SESSION.md', 'docs/CODEX_WORLD_BEND_HANDOFF_2026-10-29.md', 'docs/WorldBendPreview/README.md', 'docs/WorldBendPreview/generate_preview.py', 'docs/WorldBendPreview/compile_preview.py', 'PERFORMANCE_DEBUGGING_HISTORY.md']]
manifest = {}
with zipfile.ZipFile(archive, 'x', compression=zipfile.ZIP_DEFLATED) as saved:
    for file in files:
        if not file.is_file(): continue
        relative = file.relative_to(root).as_posix()
        data = file.read_bytes()
        saved.writestr(relative, data)
        manifest[relative] = hashlib.sha256(data).hexdigest()
    saved.writestr('CHECKPOINT_SHA256.json', json.dumps(manifest, indent=2))
with zipfile.ZipFile(archive) as saved:
    assert saved.testzip() is None
    for name, sha in manifest.items():
        assert hashlib.sha256(saved.read(name)).hexdigest() == sha
print(f'Saved and verified {len(manifest)} files: {archive}')
