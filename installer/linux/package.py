"""Baut aus dist/linux/Zeiterfassung die Linux-Pakete:
   dist/Zeiterfassung-<v>-linux-x64.tar.gz  (beliebige Distribution, install.sh)
   dist/zeiterfassung_<v>_amd64.deb         (Debian, Ubuntu, Mint, Pop!_OS …)
Läuft auch unter Windows: Rechte, Besitzer und das ar-Format des .deb werden hier selbst gesetzt (kein dpkg-deb nötig)."""
import gzip, hashlib, io, sys, tarfile, time, pathlib

root = pathlib.Path(__file__).resolve().parents[2]
here = root / "installer/linux"
version = sys.argv[1]
binary = (root / "dist/linux/Zeiterfassung").read_bytes()
icon = (root / "src/Zeiterfassung.App/Assets/logo.png").read_bytes()
desktop = (here / "zeiterfassung.desktop").read_text(encoding="utf-8")
now = int(time.time())


def add(tar, name, data=None, mode=0o644, link=None):
    info = tarfile.TarInfo(name)
    info.mtime, info.uid, info.gid, info.uname, info.gname = now, 0, 0, "root", "root"
    if link is not None:
        info.type, info.linkname, info.mode = tarfile.SYMTYPE, link, 0o777
    elif data is None:
        info.type, info.mode = tarfile.DIRTYPE, 0o755
    else:
        info.size, info.mode = len(data), mode
    tar.addfile(info, io.BytesIO(data) if data is not None else None)


def targz(build):
    buf = io.BytesIO()
    with tarfile.open(fileobj=buf, mode="w:gz", format=tarfile.GNU_FORMAT) as tar:
        build(tar)
    return buf.getvalue()


# ---- tar.gz ----
name = f"Zeiterfassung-{version}-linux-x64"
tgz = root / "dist" / f"{name}.tar.gz"
tgz.write_bytes(targz(lambda t: [
    add(t, f"{name}/Zeiterfassung", binary, 0o755),
    add(t, f"{name}/install.sh", (here / "install.sh").read_bytes(), 0o755),
    add(t, f"{name}/zeiterfassung.desktop", desktop.encode()),
    add(t, f"{name}/zeiterfassung.png", icon),
]))

# ---- .deb ----
files = {  # Pfad im System -> (Inhalt, Rechte)
    "usr/lib/zeiterfassung/Zeiterfassung": (binary, 0o755),
    "usr/share/applications/zeiterfassung.desktop": (desktop.replace("@APP@/Zeiterfassung", "/usr/bin/zeiterfassung").encode(), 0o644),
    "usr/share/icons/hicolor/256x256/apps/zeiterfassung.png": (icon, 0o644),
}
dirs = sorted({str(pathlib.PurePosixPath(p).parents[i]) for p in [*files, "usr/bin/x"]
               for i in range(len(pathlib.PurePosixPath(p).parts) - 1)})


def data(t):
    add(t, "./")
    for d in dirs:
        add(t, f"./{d}/")
    for path, (content, mode) in files.items():
        add(t, f"./{path}", content, mode)
    add(t, "./usr/bin/zeiterfassung", link="../lib/zeiterfassung/Zeiterfassung")


control = f"""Package: zeiterfassung
Version: {version}
Architecture: amd64
Maintainer: Runortyx <14290830+Runortyx@users.noreply.github.com>
Installed-Size: {sum(len(c) for c, _ in files.values()) // 1024 + 1}
Depends: libc6, libstdc++6, libgcc-s1, libfontconfig1, libx11-6, libice6, libsm6, libicu78 | libicu77 | libicu76 | libicu74 | libicu72 | libicu71 | libicu70 | libicu67
Section: utils
Priority: optional
Homepage: https://github.com/Runortyx/zeiterfassung
Description: Einfache Zeiterfassung für Arbeitszeiten und Pausen
 Erfasst mehrere Arbeitsintervalle pro Tag (auch über Mitternacht), Pausen
 mit Mindestpausen-Regel, Auswertungen für Tag, Woche, Monat und Jahr,
 CSV-Export sowie Sicherung und Wiederherstellung. Speichert lokal (SQLite)
 oder optional in MariaDB.
"""
md5sums = "".join(f"{hashlib.md5(c).hexdigest()}  {p}\n" for p, (c, _) in files.items())


def ctrl(t):
    add(t, "./")
    add(t, "./control", control.encode())
    add(t, "./md5sums", md5sums.encode())


def ar_member(name, content):
    head = f"{name:<16}{now:<12}{0:<6}{0:<6}{0o100644:<8o}{len(content):<10}`\n".encode()
    assert len(head) == 60
    return head + content + (b"\n" if len(content) % 2 else b"")


deb = root / "dist" / f"zeiterfassung_{version}_amd64.deb"
deb.write_bytes(b"!<arch>\n" + ar_member("debian-binary", b"2.0\n")
                + ar_member("control.tar.gz", targz(ctrl)) + ar_member("data.tar.gz", targz(data)))

# ---- Selbstprüfung: .deb wieder einlesen ----
raw, pos, members = deb.read_bytes(), 8, {}
assert raw[:8] == b"!<arch>\n"
while pos < len(raw):
    n, size = raw[pos:pos + 16].decode().strip(), int(raw[pos + 48:pos + 58])
    members[n] = raw[pos + 60:pos + 60 + size]
    pos += 60 + size + size % 2
assert list(members) == ["debian-binary", "control.tar.gz", "data.tar.gz"], members.keys()
with tarfile.open(fileobj=io.BytesIO(members["data.tar.gz"])) as t:
    entries = {m.name: m for m in t.getmembers()}
    assert entries["./usr/lib/zeiterfassung/Zeiterfassung"].mode == 0o755
    assert entries["./usr/bin/zeiterfassung"].issym()
with tarfile.open(fileobj=io.BytesIO(members["control.tar.gz"])) as t:
    assert t.extractfile("./control").read().decode().startswith("Package: zeiterfassung\n")
print(tgz)
print(deb)
