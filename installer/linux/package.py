"""Baut dist/Zeiterfassung-<version>-linux-x64.tar.gz mit korrekten Ausführungsrechten (unter Windows sonst nicht setzbar)."""
import sys, tarfile, pathlib
root = pathlib.Path(__file__).resolve().parents[2]
version = sys.argv[1]
name = f"Zeiterfassung-{version}-linux-x64"
files = [(root/"dist/linux/Zeiterfassung", 0o755), (root/"installer/linux/install.sh", 0o755),
         (root/"installer/linux/zeiterfassung.desktop", 0o644), (root/"src/Zeiterfassung.App/Assets/logo.png", 0o644)]
out = root/"dist"/f"{name}.tar.gz"
with tarfile.open(out, "w:gz") as tar:
    for path, mode in files:
        arc = "zeiterfassung.png" if path.name == "logo.png" else path.name
        info = tar.gettarinfo(str(path), f"{name}/{arc}")
        info.mode, info.uid, info.gid, info.uname, info.gname = mode, 0, 0, "", ""
        with open(path, "rb") as f:
            tar.addfile(info, f)
print(out)
