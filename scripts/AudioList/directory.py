"""Build or check the runtime list of accepted non-dialogue recording names. No audio or keys."""
from pathlib import Path
import argparse
import re
from check import ASSETS, SHEET, validate

OUT = ASSETS / "Scripts/Acoustics/CueDirectory.cs"
GROUPS = {"World": "World", "Person": "Patient", "Tools": "Action", "Interface": "Controls",
          "Stingers": "Controls", "Music": "Music", "Ambience": "World"}


def directory():
    rows = validate(SHEET)[0]
    items = []
    for row in rows:
        key = row["key"]
        if not re.fullmatch(r"[a-z][a-z0-9_.]+", key):
            raise ValueError("Unrecognized identifier in recording sheet")
        folder = Path(row["unity_folder"]).name
        path = folder + "/" + Path(row["filename"]).stem
        group = GROUPS[folder]
        secs = float(row["duration_s"])
        count = int(row["variations"])
        loop = str(row["loop"] == "Loop").lower()
        items.append(f'            new("{key}", "{path}", SoundGroup.{group}, {secs:g}f, {count}, {loop}),')
    return """// Generated from the reviewed cue sheet by scripts/AudioList/directory.py --write.
// Edit the sheet and regenerate. Kept in C# so IL2CPP needs no spreadsheet reader.
namespace First180.Practice
{
    internal static partial class CueDirectory
    {
        internal static readonly CueSpec[] All =
        {
""" + "\n".join(items) + """
        };
    }
}
"""


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write",action="store_true")
    args=parser.parse_args()
    output=directory()
    if args.write:
        OUT.write_text(output, encoding="utf-8")
    if not OUT.is_file() or OUT.read_text(encoding="utf-8")!=output:
        raise SystemExit("Runtime cue map differs. Review the recording sheet and run again with --write.")
    print("PASS C# directory covers every expected key, group, length, take and loop mode.")
