using System;
using System.Collections.Generic;
using First180.Practice;

static partial class PulseTests
{
    static void Wing()
    {
        var progress = new FieldWingProgress();
        Check(FieldWingProgress.Count == 5, "Five field posts expected");
        Check(progress.Logged == 0 && progress.Mask == 0 && !progress.Complete && progress.NextMissing() == 0,
            "Fresh field guide starts empty");
        Check(!progress.Has(-1) && !progress.Has(5) && !progress.Collect(-1) && !progress.Collect(5) &&
            progress.Logged == 0, "Out-of-range field notes rejected");
        Check(progress.Collect(2) && progress.Logged == 1 && progress.Mask == (1 << 2) &&
            progress.Has(2) && progress.NextMissing() == 0 && !progress.Complete, "Field note 03 logged");
        Check(!progress.Collect(2) && progress.Logged == 1 && progress.Mask == (1 << 2),
            "Duplicate field note ignored");
        progress.Restore(0b10101);
        Check(progress.Logged == 3 && progress.Mask == 0b10101 && progress.Has(0) && progress.Has(2) &&
            progress.Has(4) && progress.NextMissing() == 1 &&
            progress.NextHint.Contains(FieldWingProgress.Title(1)), "Restored field guide mask");
        progress.Restore(0);
        Check(progress.Logged == 0 && progress.Mask == 0, "Empty mask clears notes");
        progress.Restore((1 << FieldWingProgress.Count) - 1);
        Check(progress.Complete && progress.Logged == FieldWingProgress.Count && progress.NextMissing() == -1 &&
            progress.NextHint.Contains("complete"), "Complete field guide");
        var titles = new HashSet<string>();
        for (int id = 0; id < FieldWingProgress.Count; id++)
        {
            string title = FieldWingProgress.Title(id), note = FieldWingProgress.Note(id);
            Check(!string.IsNullOrWhiteSpace(title) && titles.Add(title) &&
                note.Contains(title) && note.Contains("Field note"), "Field note " + id + " text");
        }
        Check(!string.IsNullOrWhiteSpace(FieldWingProgress.Title(-1)) && !string.IsNullOrWhiteSpace(FieldWingProgress.Title(5)) &&
            !string.IsNullOrWhiteSpace(FieldWingProgress.Note(-1)) && !string.IsNullOrWhiteSpace(FieldWingProgress.Note(5)),
            "Missing field note lookup falls back cleanly");
        Console.WriteLine("PASS field guide note model, titles, hints and restoration");
    }
}
