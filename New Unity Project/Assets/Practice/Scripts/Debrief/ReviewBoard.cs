using System;
using System.Collections.Generic;
using static First180.Practice.BoardInk;
using static First180.Practice.CaseMetrics;

namespace First180.Practice
{
    internal enum BoardInk { Text, Muted, Accent, Attention, Background, Plane, Button, Fine }
    internal enum BoardFace { Left, Right, Center, Block, Action, Brand }
    internal enum BoardTap { None, Case, Log, Filter, Turn, ScoreGuide, Save, Exit }

    // The 1,820 x 1,060 mm studio instrument is the grid. All user-facing measurements
    // come from the same report on both input paths. No per-frame layout or rescoring.
    internal sealed class BoardItem
    {
        public string name, value;
        public int x, y, w, h, size, index;
        public BoardInk ink;
        public BoardFace face;
        public BoardTap command;
        public bool bold;
        public bool Primary => face == BoardFace.Action && ink == Accent;
    }

    internal sealed partial class ReviewBoard
    {
        internal const int Width = 1820, Height = 1060;
        internal readonly List<BoardItem> items = new List<BoardItem>(104);
        internal readonly ReviewTotals totals;
        readonly IReadOnlyList<CaseResult> cases;
        readonly IncidentReview[] reviews;
        readonly bool certification, recording;
        int page, filter, sheet;
        bool timeline, guide;
        internal int CurrentCase => page;
        internal bool InLog => timeline;
        internal bool InGuide => guide;
        internal int Sheet => sheet;
        internal int Filter => filter;
        internal int CaseCount => cases.Count;
        IncidentReview Active => reviews[page - 1];
        static readonly string[] Names = { "Highlights", "Corrections", "Full log" };

        internal ReviewBoard(IReadOnlyList<CaseResult> results, bool assessment, bool rehearsal=false)
        {
            // A new board is built only at handoff. Ignore an incomplete entry without
            // allowing it to count as a successful five-case assessment.
            totals = ReviewTotals.Read(results, assessment);
            var shown = new List<CaseResult>();
            if (results != null)
                foreach (var r in results)
                    if (r != null && (uint)r.scenario < (uint)ScenarioCatalog.All.Length &&
                        shown.Count < ScenarioCatalog.All.Length) shown.Add(r);
            certification = assessment;
            recording = rehearsal;
            cases = shown;
            reviews = new IncidentReview[shown.Count];
            for (int i = 0; i < shown.Count; i++) reviews[i] = new IncidentReview(shown[i]);
        }

        internal bool Navigate(BoardTap command, int target = 0)
        {
            switch (command)
            {
                case BoardTap.Case:
                    if ((uint)target > (uint)cases.Count) return false;
                    page = target;
                    guide = timeline = false;
                    filter = sheet = 0;
                    return true;
                case BoardTap.Log:
                    if (page == 0 || guide) return false;
                    timeline = true;
                    filter = sheet = 0;
                    return true;
                case BoardTap.Filter:
                    if (!timeline || (uint)target >= Names.Length || target == filter ||
                        (target == 1 && Active.corrections.Count == 0)) return false;
                    filter = target;
                    sheet = 0;
                    return true;
                case BoardTap.Turn:
                    if (!timeline || target < 0 || target >= IncidentReview.Pages(Active.Lines(filter).Count) ||
                        Math.Abs(target - sheet) != 1) return false;
                    sheet = target;
                    return true;
                case BoardTap.ScoreGuide:
                    guide = true;
                    timeline = false;
                    page = sheet = filter = 0;
                    return true;
                default: return false;
            }
        }

        internal void Compose(string status = "")
        {
            items.Clear();
            Block("Top edge", 0, 0, Width, 4, Accent);
            Block("Left edge", 0, 0, 4, Height, Accent);
            Block("Right edge", Width - 4, 0, 4, Height, Accent);
            Block("Bottom edge", 0, Height - 4, Width, 4, Accent);
            items.Add(new BoardItem { name = "PULSE", face = BoardFace.Brand, x = 48, y = 36, w = 170, h = 47 });
            string chapter = recording ? "AUTOMATED REHEARSAL" :
                !certification ? "Training review" : guide ? "Scoring" :
                timeline ? "Incident timeline" : page == 0 ? "Practice assessment" : "Case review";
            Write("Chapter", chapter, 267, 32, 865, 53, 30, Muted, true);
            Write("Section", page == 0 ? "Debrief  ·  " + cases.Count + " recorded" :
                "Case  " + page + "  ·  " + cases.Count, 1160, 32, 612, 53, 30, Accent, true, BoardFace.Right);
            Block("Header rule", 48, 108, 1724, 2, Fine);
            if (guide) Guide();
            else if (page == 0) Summary();
            else if (timeline) Timeline();
            else Case();
            Footer(status);
        }

        void Block(string name, int x, int y, int w, int h, BoardInk color)
        {
            if (w <= 0 || h <= 0) return;
            items.Add(new BoardItem { name = name, x = x, y = y, w = w, h = h, face = BoardFace.Block, ink = color });
        }

        void Write(string name, string value, int x, int y, int w, int h, int size = 32, BoardInk color = Text,
            bool bold = false, BoardFace align = BoardFace.Left)
        {
            items.Add(new BoardItem { name = name, value = value ?? "", x = x, y = y, w = w, h = h, size = size,
                ink = color, bold = bold, face = align });
        }

        void Key(string name, string label, int x, int y, int w, int h, BoardTap tap, int index = 0, bool main = false)
        {
            if (recording)
            {
                Write(name,label,x,y,w,h,32,Text,true);
                return;
            }
            items.Add(new BoardItem { name = name, value = label, x = x, y = y, w = w, h = h,
                size = 32, bold = true, face = BoardFace.Action, ink = main ? Accent : Button, command = tap, index = index });
        }

        void Meter(string label, int value, int x, int y, int w)
        {
            string number = value + "%";
            Write(label, label, x, y, w - 119, 51, 32, Text, true);
            Write(label + " value", number, x + w - 119, y, 119, 51, 36, Accent, true, BoardFace.Right);
            Block(label + " range", x, y + 59, w, 9, Fine);
            Block(label + " mark", x, y + 59, (int)Math.Round(w * Math.Min(100, Math.Max(0, value)) / 100d), 9, Accent);
        }

        void Count(string name, string number, int x, int y, int w, BoardInk color = Text)
        {
            Write(name, name, x, y, w, 40, 30, Muted);
            Write(name + " value", number, x, y + 43, w, 54, 41, color, true);
        }

        static string Outcome(CaseResult r) => r.escalated ? "Escalated" : r.timedOut ? "Timed out" :
            !r.patientStabilized ? "Unstable" : !r.completed ? "Incomplete" :
            r.mistakes > 0 ? "Review" : "Complete";

        string Result => totals.Title(certification);

        void Summary()
        {
            var t = totals;
            Write("Assessment result", Result, 48, 130, 820, 83, 63, t.practicePass ? Accent : Attention, true);
            string scope = recording ? "Simulated responses only. No learner credit or medical qualification." :
                !certification || t.practicePass ? "Practice only. No medical credential is issued." :
                !t.assessmentComplete ? "Complete five different cases for a result." :
                t.timeouts > 0 ? "Review the timed-out cases and their missed steps." :
                t.critical > 0 ? "Check the incident timelines for critical errors." :
                t.incorrect > 0 ? "Open a case to review your decisions and corrections." :
                "Check each handover for missing care or stabilization.";
            Write("Scope", scope, 50, 216, 1169, 48, 30, Muted);
            Write("Elapsed", "Total time   " + Time(t.elapsed), 917, 129, 502, 80, 37, Text, true, BoardFace.Right);
            Write("Overall", t.caseCount > 0 ? t.overall + "%" : "—", 1444, 121, 328, 92, 80, Accent, true, BoardFace.Right);
            Write("Overall label", "OVERALL SCORE", 1419, 213, 353, 47, 29, Muted, true, BoardFace.Right);

            Meter("Prioritization", t.prioritization, 48, 294, 394);
            Meter("Diagnosis", t.identification, 494, 294, 378);
            Meter("Treatment quality", t.quality, 924, 294, 439);
            Meter("Efficiency", t.efficiency, 1414, 294, 358);

            Write("Case list heading", "OPEN A CASE", 48, 405, 418, 42, 28, Muted, true);
            Write("Case status heading", "OUTCOME", 494, 405, 194, 42, 28, Muted, true);
            Write("Skill heading", "SKILL", 698, 405, 108, 42, 28, Muted, true, BoardFace.Right);
            Write("Score heading", "SCORE", 816, 405, 117, 42, 28, Muted, true, BoardFace.Right);
            for (int i = 0; i < cases.Count; ++i)
            {
                var r = cases[i];
                int y = 460 + i * 91;
                Key(i == 0 ? "Review first case" : "Review case " + (i + 1), ScenarioCatalog.All[r.scenario].title,
                    48, y, 429, 79, BoardTap.Case, i + 1);
                Write("Outcome " + i, Outcome(r), 494, y, 194, 79, 30,
                    r.completed && r.mistakes == 0 ? Accent : Attention, true);
                Write("Skill " + i, r.precision < 0 ? "—" : r.precision + "%", 698, y, 108, 79, 31, Muted, true, BoardFace.Right);
                Write("Case score " + i, r.score + "%", 816, y, 117, 79, 35, Text, true, BoardFace.Right);
                if (i < cases.Count - 1) Block("Case rule " + i, 490, y + 84, 443, 2, Fine);
            }
            if (cases.Count == 0) Write("Empty", "No cases recorded.", 48, 462, 843, 90, 42, Text, true);

            Block("Stats divider", 979, 412, 2, 483, Fine);
            Count("Stabilized", t.stabilized + " / " + t.caseCount, 1029, 408, 231);
            Count("Worsened", "" + t.worsened, 1290, 408, 224);
            Count("Calls made", "" + t.calls, 1546, 408, 221);
            Count("Correct actions", "" + t.correct, 1029, 526, 239);
            Count("Incorrect", "" + t.incorrect, 1290, 526, 224);
            Count("Critical errors", "" + t.critical, 1546, 526, 221, t.critical > 0 ? Attention : Text);
            Block("Mean rule", 1029, 650, 743, 2, Fine);
            Write("Means header", "AVERAGE FROM ONSET", 1029, 665, 537, 46, 28, Muted, true);
            Write("Samples header", "CASES", 1580, 665, 192, 46, 28, Muted, true, BoardFace.Right);
            Mean("First response", t.meanResponse, t.responses, 720);
            Mean("Recognition", t.meanRecognition, t.recognitions, 778);
            Mean("First intervention", t.meanIntervention, t.interventions, 836);
        }

        void Mean(string name, float seconds, int count, int y)
        {
            Write(name, name, 1029, y, 329, 53);
            Write(name + " time", Time(seconds), 1370, y, 208, 53, 34, Text, true, BoardFace.Right);
            Write(name + " count", count + " / " + totals.caseCount, 1590, y, 182, 53, 31, Muted, false, BoardFace.Right);
        }

        void Footer(string status)
        {
            Block("Footer rule", 48, 927, 1724, 2, Fine);
            if (recording)
            {
                Write("Source", "Four cases ran in preparation. Relay Hall ran during the presentation.",
                    48,949,1724,85,31,Muted);
                return;
            }
            if (page == 0 && !guide)
                Key("How scoring works", "How scoring works", 48, 949, 397, 85, BoardTap.ScoreGuide);
            else Key("Back to summary", "Summary", 48, 949, 305, 85, BoardTap.Case);
            if (!guide && page > 0 && !timeline)
            {
                Key("Incident timeline", "Incident timeline", 370, 949, 378, 85, BoardTap.Log, 0, true);
                if (page < cases.Count)
                    Key("Review next case", "Next case", 765, 949, 315, 85, BoardTap.Case, page + 1);
            }
            else if (timeline) Key("Case details", "Case details", 370, 949, 378, 85, BoardTap.Case, page);
            else Write("Save state", status, 470, 948, 615, 84, 30, Muted);
            Key("Export analytics", "Save report", 1115, 949, 316, 85, BoardTap.Save);
            Key("Return to hub", "Return to hub", 1448, 949, 324, 85, BoardTap.Exit);
        }
    }
}
