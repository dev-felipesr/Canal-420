#!/usr/bin/env python3
"""Reúne evidências do Estágio 1 do Canal 420. Python 3.9+, sem dependências.
Uso: python3 Canal420-Auditoria.py [pasta-do-projeto]
Somente leitura no projeto. Sem rede, Editor, coleta de PlayerPrefs ou envio.
O ZIP contém documentação, tabelas, capturas, relatórios de teste do Estágio 1,
nomes e hashes dos arquivos protegidos e dados locais de versão. Revise antes de enviar.
"""
import argparse
import datetime
import hashlib
import json
import os
import re
import subprocess
import tempfile
import zipfile
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("project", nargs="?", type=Path,
                    default=Path.home() / "Documents/Projects/Canal 420")
parser.add_argument("--output", type=Path, default=Path.home() / "Desktop")
args = parser.parse_args()
root = args.project.expanduser().resolve()
out = args.output.expanduser().resolve()
folders = ("Assets", "Packages", "ProjectSettings")
if not (root / "ProjectSettings/ProjectVersion.txt").is_file() or not all(
        (root / f).is_dir() for f in (*folders, "Docs")):
    parser.error("Projeto Unity com Docs/ não localizado. Informe a pasta do projeto.")
if not out.is_dir() or out == root or root in out.parents:
    parser.error("Escolha uma pasta de saída existente e fora do projeto com --output.")
docs = """Docs/Audit/TECHNICAL_AUDIT.md
Docs/Production/RESTRUCTURING_PLAN.md
Docs/Performance/PERFORMANCE_BASELINE.md
ARCHITECTURE.md
AGENTS.md
MAPA_MENTAL_OPERACIONAL.md
Docs/Art/GRAYBOX.md
Docs/Art/ASSET_INVENTORY.md
Docs/QA/TESTING.md
Docs/Production/DECISIONS.md
Docs/Production/PROJECT_STATUS.md
Docs/Production/ROADMAP.md
Docs/Production/RESTRUCTURING_PROGRESS.md
Docs/Production/BOOST_HANDOFF.md
Docs/README.md""".splitlines()
baseline = "C420-AUDIT-20261216-5c74d55"
report = {"expected_baseline": baseline, "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
          "scope": "Disk files only. No runtime, unsaved Editor state or PlayerPrefs checks.",
          "sha256_protected": {}, "sha256_documents_and_evidence": {}, "issues": []}
issues = report["issues"]

def allowed(p):
    if root not in p.parents:
        return False
    q = p
    while q != root:
        if q.is_symlink():
            return False
        q = q.parent
    return True

def files(folder):
    start = root / folder
    if not allowed(start):
        issues.append("Skipped linked tree: " + folder)
        return
    def failure(e):
        issues.append("Cannot scan: " + str(Path(e.filename).relative_to(root)))
    for d, subdirs, names in os.walk(start, onerror=failure):
        for n in list(subdirs):
            p = Path(d) / n
            if p.is_symlink() or n == ".git":
                subdirs.remove(n)
                issues.append("Excluded directory: " + str(p.relative_to(root)))
        for name in names:
            if name in (".DS_Store", ".git") or name.startswith("._"):
                continue
            p = Path(d) / name
            if p.is_symlink() or not p.is_file():
                issues.append("Excluded link or special file: " + str(p.relative_to(root)))
            else:
                yield p.relative_to(root).as_posix()

def sha(p):
    h = hashlib.sha256()
    s = p.stat()
    with p.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    if s.st_mtime_ns != p.stat().st_mtime_ns:
        issues.append("Changed during read: " + p.name)
    return h.hexdigest()

def git(*cmd):
    try:
        return subprocess.check_output(["git", "--no-optional-locks", "-c", "core.fsmonitor=false", *cmd],
                cwd=root, stderr=subprocess.DEVNULL, timeout=45).decode("utf-8","replace").strip()
    except (OSError, subprocess.SubprocessError):
        return None

def git_state():
    if git("rev-parse", "--show-toplevel") != str(root):
        return {"status": "Git root unavailable or different"}
    index = git("ls-files", "--stage", "-z")
    return {"head": git("rev-parse", "HEAD"), "branch": git("branch","--show-current"),
            "index_entries_digest": hashlib.sha256(index.encode()).hexdigest() if index is not None else None}

print("Lendo o estado local. Pode levar alguns minutos em projetos grandes.")
report["git_start"] = git_state()
for folder in folders:
    for name in files(folder):
        try:
            report["sha256_protected"][name] = sha(root / name)
        except OSError:
            issues.append("Unreadable: " + name)
for name in ("roteiro_completo_canal_420.md",):
    p = root / name
    if allowed(p) and p.is_file():
        report["sha256_protected"][name] = sha(p)
    else:
        issues.append("Not available at root: " + name)
selected = set(docs)
for name in files("Docs"):
    p = Path(name)
    if any(part.startswith(".") for part in p.parts):
        continue
    if p.name in ("ASSET_INVENTORY.csv", "MIGRATION_MANIFEST_DRAFT.json"):
        selected.add(name)
    if not name.startswith(("Docs/Audit/Evidence/", "Docs/Performance/Evidence/")):
        continue
    if p.suffix.lower() in {".md",".json",".csv",".tsv",".xml",".png",".jpg",".jpeg",".webp",".sha256"}:
        if not re.search("secret|token|password|credential|private.key|playerprefs|auth[.]", name, re.I):
            selected.add(name)
        else:
            issues.append("Sensitive filename excluded: " + p.name)
dest = tempfile.NamedTemporaryFile(dir=out, prefix="Canal420-Auditoria-",suffix=".zip",delete=False)
with dest, zipfile.ZipFile(dest,"w",compression=zipfile.ZIP_DEFLATED,compresslevel=4) as z:
    for name in sorted(selected):
        p = root / name
        if not allowed(p) or not p.is_file():
            issues.append("Missing or linked: " + name)
            continue
        if p.stat().st_size > 80*1024*1024:
            issues.append("Over 80 MiB: " + name)
            continue
        try:
            data = p.read_bytes()
        except OSError:
            issues.append("Unreadable: " + name)
            continue
        report["sha256_documents_and_evidence"][name] = hashlib.sha256(data).hexdigest()
        z.writestr(name,data)
        if name in docs and not data.strip():
            issues.append("Empty: " + name)
    report["canonical_included"] = [n for n in docs if n in z.namelist()]
    report["wave1_markdown"] = [n for n in z.namelist() if re.search(r"/WAVE1_.*\.md$",n,re.I)]
    report["git_end"] = git_state()
    if report["git_start"] != report["git_end"]:
        issues.append("Git state changed during collection")
    z.writestr("LOCAL_SNAPSHOT.json",json.dumps(report,ensure_ascii=False,indent=2).encode())
print("Documentos incluídos:", len(report["canonical_included"]),"/ 15. Avisos:",len(issues))
print("ZIP salvo em",dest.name)
print("Revise o ZIP antes de compartilhar. Esta coleta não certifica a aprovação do Estágio 1.")
