from pathlib import Path
import xml.etree.ElementTree as ET
import subprocess
root = Path(__file__).resolve().parents[2]
tree = ET.parse(root / 'Assembly-CSharp.csproj')
refs = []
for elem in tree.iter():
    if elem.tag.endswith('HintPath'):
        path = Path(elem.text)
        if not path.is_absolute(): path = root / path
        if path.exists(): refs.append(path)
refs += [root / 'Library/ScriptAssemblies/Assembly-CSharp.dll']
sources = [root / 'Assets/MalolosRush/Scripts/PooledObject.cs', root / 'Assets/MalolosRush/WorldBendPreview/WorldBendPreview.cs']
folder = Path(__file__).parent
args = ['/nologo', '/target:library', '/nostdlib+', '/define:UNITY_EDITOR', '/nowarn:0436', f'/out:"{folder / "PreviewCompileCheck.dll"}"']
args += [f'/reference:"{p}"' for p in dict.fromkeys(refs)]
args += [f'"{p}"' for p in sources]
rsp = folder / 'compile-preview.rsp'
rsp.write_text('\n'.join(args))
command = ['dotnet', 'C:/Program Files/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll', '@' + str(rsp)]
raise SystemExit(subprocess.run(command, cwd=root).returncode)
