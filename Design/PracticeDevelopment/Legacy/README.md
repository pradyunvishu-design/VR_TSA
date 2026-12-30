# Archived ROOK narration

These 31 WAV files and their 32 Unity metadata files were moved intact from the original Resources folder. They remain in project history for comparison. They are **outside the Unity project**. Do not package this archive, the repository or internal drafts with a demonstration player.

PULSE currently presents ROOK through text, gestures and illustrations. The old [Windows utility](../GenerateRobotVoice.ps1) used System.Speech. Its presence does not establish which voice made each recording or grant reuse permission. The utility now outputs to ignored local scratch space and cannot reintroduce narration by its previous default path.

The archive has no role in the NPC dialogue system. The latter uses separate team recordings or explicitly local temporary rehearsal voices. Check [source records](../Immersive/Sources/README.md) and obtain team and advisor review before sharing a competition build.

Run `python3 -B scripts/PracticeQA/check_voice_archive.py` from the repository root after staging. This checks the original Git object IDs, the metadata set and the absence of references from project assets. No recording is decoded.
