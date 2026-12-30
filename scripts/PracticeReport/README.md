# PULSE development report

The [report](../../Design/PracticeDevelopment/ScenarioRoutines/PULSE-development-report.pdf) and [evidence ZIP](../../Design/PracticeDevelopment/ExpandedVenues/PULSE-documentation-and-screenshots.zip) are intended for review of the AI-assisted practice project. The November Windows material is preserved separately in each sibling `Archive` directory. Its original report and 35 other files also appear in the December ZIP without any changes to their contents.

## Check the existing files

Use a Python 3.12 environment with ReportLab 4.4.9, Pillow 13.0.0, fonttools 4.69.1 and pypdf 6.21.4. From the project root run the following offline command.

```sh
python3 -B scripts/PracticeReport/package.py --check
```

The check reads the committed PDF and ZIP. It checks the outlines, page labels, text and image counts, link rectangles, allowed external hosts and local targets. It compares the original Windows hashes and the full Blender screenshot hashes against the archives, then reads and byte-compares every member, including the checksum list. A link check verifies destinations in this checkout. It cannot confirm that a website still serves the same text.

## Rebuild

The artwork tools and report use the same pinned OFL fonts. If they are absent, run the first command from the repository root to fetch just the two typefaces into the ignored working cache. This operation requires network access. It verifies each download against a known SHA-256 before installation. The [art record](../../Design/PracticeDevelopment/Immersive/Places/ArtSources.md) lists the upstream sources and licenses.

```sh
python3 -B -c "import sys; sys.path.insert(0, 'scripts/PracticeReport'); from layout import register_fonts; register_fonts(fetch=True)"
python3 -B scripts/PracticeReport/report.py
python3 -B scripts/PracticeReport/package.py
pdftoppm -scale-to 1200 -png output/pdf/PULSE-development-report.pdf tmp/pdfs/practice/proof
```

Review **every** page at reading size. Check the headings, captions, sources, evidence dates and the distinction between original application captures and offline studies. Review the start note in the ZIP. The generator does not modify any source images or add player data, speech files or raw model archives.

After review, `python3 -B scripts/PracticeReport/package.py --publish` writes verified copies into the two documentation directories on disk. It does not push to Git or publish to any service. Run the offline check again. The generated ZIP is just under 47 MB, so share the separate PDF when a smaller attachment is preferable.

When adding live evidence, retain the earlier sources, give new screenshots their own app, device and revision label and update the report text, filenames, test expectations and checksums together.
