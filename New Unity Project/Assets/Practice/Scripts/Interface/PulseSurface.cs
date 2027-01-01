using System;
using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    // One continuous silhouette for the glass, rim and antialiased outside edge.
    // Keep the normal Image API so focus changes only need to retint the face.
    internal sealed class RoundedFace : Image
    {
        internal float radius;
        internal float stroke;
        internal Color rim;
        const int Steps = 12;
        static readonly Vector2[] arc = QuarterCircle();

        static Vector2[] QuarterCircle()
        {
            var points = new Vector2[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * (.5f * Mathf.PI / Steps);
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return points;
        }

        internal bool Contains(Vector2 point)
        {
            Rect r = rectTransform.rect;
            float corner = Mathf.Min(radius, .5f * Mathf.Min(r.width, r.height));
            var delta = point - r.center;
            float x = Mathf.Max(0, Mathf.Abs(delta.x) - r.width * .5f + corner);
            float y = Mathf.Max(0, Mathf.Abs(delta.y) - r.height * .5f + corner);
            return x*x + y*y <= corner*corner;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float corner = Mathf.Min(radius, .5f * Mathf.Min(r.width, r.height));
            if (corner <= 0f || color.a <= 0f) return;

            float feather = Mathf.Min(1.6f, corner * .25f);
            float border = Mathf.Min(stroke, corner * .5f);
            Color32 fill = color;
            Color32 edge = border > 0 ? rim : color;
            Color32 clear = edge;
            clear.a = 0;
            int stride = border > 0 ? 4 : 2;
            int count = 4 * (Steps + 1);
            mesh.AddVert(r.center, fill, Vector2.zero);
            for (int quadrant = 0; quadrant < 4; ++quadrant)
            {
                float x = quadrant == 0 || quadrant == 3 ? r.xMax - corner : r.xMin + corner;
                float y = quadrant < 2 ? r.yMax - corner : r.yMin + corner;
                var centre = new Vector2(x, y);
                for (int i = 0; i <= Steps; ++i)
                {
                    Vector2 unit = arc[i];
                    if ((quadrant & 1) != 0) unit = new Vector2(-unit.y, unit.x);
                    if (quadrant >= 2) unit = -unit;
                    Vector2 p = centre + corner * unit;
                    if (border > 0)
                    {
                        mesh.AddVert(p - (border + feather) * unit, fill, Vector2.zero);
                        mesh.AddVert(p - border * unit, edge, Vector2.zero);
                    }
                    mesh.AddVert(p - feather * .5f * unit, edge, Vector2.zero);
                    mesh.AddVert(p + feather * .5f * unit, clear, Vector2.zero);
                }
            }

            for (int i = 0; i < count; ++i)
            {
                int a = 1 + i * stride, b = 1 + ((i + 1) % count) * stride;
                mesh.AddTriangle(0, b, a);
                for (int j = 1; j < stride; j++, a++, b++)
                {
                    mesh.AddTriangle(a, b, b + 1);
                    mesh.AddTriangle(a, b + 1, a + 1);
                }
            }
        }
    }

    /// <summary>Fixed world-space lettering shared by the gallery, tabletop and wrist.</summary>
    internal sealed class PulseSurface
    {
        internal static readonly Color Paper = new Color32(242,246,245,255);
        internal static readonly Color Dim = new Color32(188,202,207,255);
        internal static readonly Color Ink = new Color32(24,33,40,246);
        internal static readonly Color Sea = new Color32(44,55,64,255);
        internal static readonly Color Deep = new Color32(34,44,51,255);
        internal static readonly Color Mint = new Color32(140,218,199,255);
        internal static readonly Color Brass = new Color32(248,201,132,255);
        internal static readonly Color Hairline = new Color32(70,84,92,255);
        internal static readonly Color Rail = new Color32(18,26,32,255);
        internal static readonly Color RailPick = new Color32(47,78,76,255);
        internal static readonly Color Line = new Color32(59,73,80,255);
        internal readonly RoundedFace glass;
        internal readonly RectTransform root;
        internal readonly Canvas canvas;
        internal readonly Font type;
        internal readonly float width, height;

        internal PulseSurface(Transform parent,string name,Vector3 centre,float scale,float w,float h)
        {
            width=w;
            height=h;
            var entity=new GameObject(name,typeof(RectTransform),typeof(Canvas));
            entity.layer=parent.gameObject.layer;
            root=(RectTransform)entity.transform;
            root.SetParent(parent,false);
            root.sizeDelta=new Vector2(w,h);
            root.localPosition=centre;
            root.localScale=Vector3.one*scale;
            canvas=entity.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=Camera.main;
            type=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            glass=Tile("Glass",0,0,w,h,Ink,Mathf.Clamp(w*.045f,24,52));
            Frame();
        }

        RectTransform Region(string name,float x,float y,float w,float h)
        {
            var node=new GameObject(name,typeof(RectTransform));
            node.layer=root.gameObject.layer;
            var r=(RectTransform)node.transform;
            r.SetParent(root,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,-y);
            return r;
        }

        internal Image Strip(string name,float x,float y,float w,float h,Color color)
        {
            // Keep rules and live gauges rectangular so lengths stay exact.
            if (h>=42 && w>=42) return Tile(name,x,y,w,h,color,Mathf.Min(22,h*.24f));
            var image=Region(name,x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=color;
            return image;
        }

        RoundedFace Tile(string name,float x,float y,float w,float h,Color tint,float radius)
        {
            var face=Region(name,x,y,w,h).gameObject.AddComponent<RoundedFace>();
            face.raycastTarget=false;
            face.radius=radius;
            face.color=tint;
            return face;
        }

        internal RawImage Picture(string name,float x,float y,float w,float h,Texture graphic)
        {
            var image=Region(name,x,y,w,h).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            image.texture=graphic;
            image.enabled=graphic;
            return image;
        }

        internal Text Print(string name,string value,float x,float y,float w,float h,int pixels,
            Color tint,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
        {
            var field=Region(name,x,y,w,h).gameObject.AddComponent<Text>();
            field.raycastTarget=false;
            field.font=type;
            field.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            field.alignment=align;
            field.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            field.verticalOverflow=VerticalWrapMode.Truncate;
            field.supportRichText=false;
            field.fontSize=pixels;
            field.color=tint;
            field.text=value;
            return field;
        }

        internal SpatialButton Press(string name,float x,float y,float w,float h,Color tint,Action run)
        {
            bool compact=w<=h*1.2f && h<=100;
            var face=Tile(name,x,y,w,h,tint,compact?h*.5f:Mathf.Min(24,h*.28f));
            var collider=face.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger=true;
            collider.center=new Vector3(w*.5f,-h*.5f,-1.4f);
            collider.size=new Vector3(w,h,2.8f);
            var button=face.gameObject.AddComponent<SpatialButton>();
            // Keep the focus mark inside its target. The collider and hit
            // rectangle never move, even when both controllers point at it.
            float mark=Mathf.Min(64f,w*(compact?.29f:.42f));
            var edge=Strip("Focus edge",(w-mark)*.5f,h-(compact?8:5),mark,3,tint==Mint?Ink:Mint);
            edge.rectTransform.SetParent(face.rectTransform,false);
            button.BindFace(face,tint,edge);
            button.action=run;
            return button;
        }

        internal static void ResizeBar(Image fill,float measure)
        {
            var t=fill.rectTransform;
            t.sizeDelta=new Vector2(Mathf.Max(0f,measure),t.sizeDelta.y);
            fill.enabled=measure>0;
        }

        /// <summary>Thin frame around the panel edge. Keep the outline quieter than a focused control.</summary>
        internal void Frame(float thickness=1.8f,Color? color=null)
        {
            glass.rim=color??Hairline;
            glass.stroke=thickness;
            glass.SetVerticesDirty();
        }

        /// <summary>Optional vertical rail/background strip (e.g. settings sidebar).</summary>
        internal Image RailStrip(string name,float x,float y,float w,float h,Color? color=null)
        {
            return Strip(name,x,y,w,h,color??Rail);
        }
    }
}
