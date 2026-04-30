import os

log_path = os.path.expandvars(r"%LOCALAPPDATA%\Unity\Editor\Editor.log")
try:
    with open(log_path, "r", encoding="utf8", errors="ignore") as f:
        lines = f.readlines()
        errors = set()
        for line in lines[-1500:]:
            if "error CS" in line:
                errors.add(line.strip())
        for e in errors:
            print(e)
except Exception as ex:
    print(ex)
