using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    // Original manikin, moving target and interval trace, all in the same plane as the
    // controls. The silhouette is stable as the viewer moves around the panel.
    internal sealed class RhythmGraphic : MaskableGraphic
    {
        internal enum Part { Manikin, Disc, Trace }
        Part part;
        CadenceRound course;
        VertexHelper mesh;
        static readonly Color Shell = new Color32(202, 223, 231, 255);
        static readonly Color Shade = new Color32(100, 132, 146, 255);
        static readonly Color Mark = new Color32(41, 133, 146, 255);

        internal static RhythmGraphic Place(PulseSurface board, Part part, float x, float y,
            float w, float h, CadenceRound course)
        {
            var node = new GameObject(part.ToString(), typeof(RectTransform), typeof(CanvasRenderer));
            node.layer = board.root.gameObject.layer;
            var r = (RectTransform)node.transform;
            r.SetParent(board.root, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            r.sizeDelta = new Vector2(w, h);
            var widget = node.AddComponent<RhythmGraphic>();
            widget.part = part;
            widget.course = course;
            widget.raycastTarget = false;
            return widget;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            if (part == Part.Manikin) Torso();
            else if (part == Part.Disc) Oval(40, 40, 39, 39, color);
            else if (course != null) Graph();
            mesh = null;
        }

        void Vertex(float x, float y, Color tint)
        {
            Rect r = rectTransform.rect;
            mesh.AddVert(new Vector3(x + r.xMin, r.yMax - y, 0), tint, Vector2.zero);
        }

        void Line(float a, float b, float x, float y, float width, Color tint)
        {
            Vector2 n = new Vector2(y - b, a - x).normalized * (.5f * width);
            int start = mesh.currentVertCount;
            Vertex(a - n.x, b - n.y, tint);
            Vertex(a + n.x, b + n.y, tint);
            Vertex(x + n.x, y + n.y, tint);
            Vertex(x - n.x, y - n.y, tint);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        void Oval(float x, float y, float a, float b, Color face, int steps = 32)
        {
            int center = mesh.currentVertCount;
            Vertex(x, y, face);
            for (int i = 0; i <= steps; i++)
            {
                float theta = Mathf.PI * 2f * i / steps;
                Vertex(x + a * Mathf.Cos(theta), y + b * Mathf.Sin(theta), face);
                if (i > 0) mesh.AddTriangle(center, center+i, center+i+1);
            }
        }

        // A lofted shell with shaded bevels. Reuse these fixed profiles between frames.
        static readonly Vector2[] Chest = {
            new(56,145),new(85,154),new(130,165),new(148,178),new(153,198),
            new(152,227),new(143,239),new(125,243),new(117,265),new(105,316),
            new(94,354),new(91,390),new(87,401),new(78,406),new(0,406)
        };
        static readonly Vector2[] Face = {
            new(4,17),new(24,20),new(37,26),new(48,38),new(53,53),new(54,77),
            new(51,99),new(44,118),new(32,134),new(18,143),new(4,145)
        };

        void Form(Vector2[] profile)
        {
            const int facets = 20;
            for (int j = 0; j < profile.Length; j++)
            for (int k = 0; k <= facets; k++)
            {
                float angle = -Mathf.PI*.5f + k * Mathf.PI / facets;
                float x = 180 + Mathf.Sin(angle) * profile[j].x;
                float shade = Mathf.Clamp01(.18f + .86f * Mathf.Cos(angle + .31f) - .1f * j / profile.Length);
                if (j == profile.Length-1) shade *= .5f;
                int n = mesh.currentVertCount;
                Vertex(x, profile[j].y, Color.Lerp(Shade, Shell, shade));
                if (j == 0 || k == 0) continue;
                mesh.AddTriangle(n-facets-2, n-facets-1, n);
                mesh.AddTriangle(n-facets-2, n, n-1);
            }
        }

        void Torso()
        {
            Color shadow = new Color32(6, 17, 26, 220);
            Oval(180,240,157,132,shadow,60);
            Oval(180,105,64,92,shadow,52);
            Line(86,396,274,396,32,shadow);
            Line(180,118,180,162,95,Shade);
            Line(180,124,180,162,76,Shell);
            Oval(180,158,61,20,Shade);
            Form(Chest);
            Oval(180,151,54,16,Shade);
            Oval(180,147,49,14,Shell);
            Oval(125,84,7,17,Shade);
            Oval(235,84,7,17,Shade);
            Form(Face);
            Line(144,77,165,79,4,Shade);
            Line(195,79,216,77,4,Shade);
            Line(181,78,175,96,3,Shade);
            Line(174,97,186,97,3,Shade);
            Oval(180,114,12,6,Shade);
            Oval(180,113,9,4,Sea);
            for (int side = -1; side <= 1; side += 2)
            {
                Line(180+side*12,194,180+side*78,177,4,Shade);
                Line(180+side*78,177,180+side*98,182,4,Shade);
                Line(180+side*117,194,180+side*128,242,4,Shade);
                Line(180+side*117,294,180+side*66,325,3,Shade);
                Line(180+side*66,325,180+side*48,327,3,Shade);
                Oval(180+side*73,385,4,4,Shade);
            }
            Oval(180,266,55,55,Shade,60);
            Oval(180,264,52,52,Paper,60);
            Oval(180,264,49,49,Mark,60);
            Oval(180,264,46,46,Deep,60);
            Line(158,264,202,264,11,Mint);
            Line(180,242,180,286,11,Mint);
        }

        void Graph()
        {
            float w = rectTransform.rect.width;
            float h = rectTransform.rect.height;
            float Y(double bpm) => (1f - Normalize(bpm)) * h;
            float X(double sec) => (float)(sec / CadenceRound.Duration) * w;
            Line(0, Y(110), w, Y(110), h / 5f, RailPick);
            Line(0, Y(100), w, Y(100), 1.5f, Mark);
            Line(0, Y(120), w, Y(120), 1.5f, Mark);
            for (int i = 1; i < 6; ++i)
                Line(w*i/6f, 0, w*i/6f, h, 1, LineTint);
            float prevX = 0, prevY = 0;
            for (int i = 0; i < course.Count; ++i)
            {
                double bpm = 60 / course.Intervals[i];
                float x = X(course.EndingAt[i]), y = Mathf.Clamp(Y(bpm), 4, h-4);
                if (i > 0 && course.EndingAt[i]-course.Intervals[i]-course.EndingAt[i-1] < .001)
                    Line(prevX, prevY, x, y, 2.5f, Dim);
                bool matched = CadenceRound.OnPace(bpm);
                if (matched) Oval(x,y,4,4,Mint,10);
                else
                {
                    Line(x-4,y-4,x+4,y+4,3,Brass);
                    Line(x+4,y-4,x-4,y+4,3,Brass);
                }
                prevX = x;
                prevY = y;
            }
        }

        static readonly Color LineTint = new Color32(76,98,118,150);
        internal static float Normalize(double bpm) => Mathf.Clamp01(((float)bpm - 60f) / 100f);
    }
}
