"""Fills the RGAA's official audit grid with the example of RgaaTests and prints the rates LibreOffice computes.

The grid is the ODS of the referential's audit kit ("grille d'audit"). Download it next to this script as grid.ods,
then run, from this directory:

    docker build -t rgaa-grid-check - <<'EOF'
    FROM debian:bookworm-slim
    RUN apt-get update && apt-get install -y --no-install-recommends libreoffice-calc-nogui python3-uno
    EOF
    docker run --rm -v "$PWD":/work -w /work rgaa-grid-check python3 grid-check.py
    docker rmi rgaa-grid-check

The output must match Rates_match_the_referentials_audit_grid_on_its_example: the page rates, "Pourcentage de
critères respectés" and "Taux moyen de conformité du service en ligne".
"""

import shutil
import subprocess
import time

import uno
from com.sun.star.beans import PropertyValue


def pattern(page, i):
    """The example: criterion i (0 to 105, in the referential's order) on each of the 20 pages of the grid."""
    if page == 1:
        return "NC" if i % 5 == 0 else "C" if i % 5 in (1, 2) else "NA"
    if page == 2:
        return "NC" if i % 7 == 0 else "NA" if i % 3 == 0 else "C"
    if page == 3:
        return "NC" if i % 11 == 0 else "C" if i % 2 == 0 else "NA"
    return "NA"


office = subprocess.Popen(["soffice", "--headless", "--invisible", "--norestore", "--accept=socket,host=localhost,port=2002;urp;"])
context = uno.getComponentContext()
resolver = context.ServiceManager.createInstanceWithContext("com.sun.star.bridge.UnoUrlResolver", context)
for _ in range(60):
    try:
        remote = resolver.resolve("uno:socket,host=localhost,port=2002;urp;StarOffice.ComponentContext")
        break
    except Exception:
        time.sleep(1)
time.sleep(5)
desktop = remote.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", remote)
hidden = PropertyValue()
hidden.Name = "Hidden"
hidden.Value = True
# LibreOffice does not open the file from a mounted directory here; a copy inside the container works.
shutil.copy("grid.ods", "/tmp/grid.ods")
document = desktop.loadComponentFromURL(uno.systemPathToFileUrl("/tmp/grid.ods"), "_blank", 0, (hidden,))
sheets = document.Sheets

# The criteria are the rows of each page's sheet whose column B holds a criterion number such as 1.1.
first = sheets.getByName("P01")
rows = []
for row in range(200):
    number = first.getCellByPosition(1, row).getString()
    if number.count(".") == 1 and number.replace(".", "").isdigit():
        rows.append(row)
assert len(rows) == 106, len(rows)

for page in range(1, 21):
    sheet = sheets.getByName("P%02d" % page)
    for i, row in enumerate(rows):
        sheet.getCellByPosition(3, row).setString(pattern(page, i))
document.calculateAll()

summary = sheets.getByName("Synthèse")
for row in range(10, 18):
    text = summary.getCellByPosition(1, row).getString()
    if text:
        print(text)
base = sheets.getByName("BaseDeCalcul")
print("Pages:", [base.getCellByPosition(column, 124).getString() for column in range(3, 23)])
document.close(True)
office.terminate()
