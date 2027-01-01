using System;
using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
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
            Strip("Glass",0,0,w,h,Ink);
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
            var image=Region(name,x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=color;
            return image;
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
            var face=Strip(name,x,y,w,h,tint);
            var collider=face.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger=true;
            collider.center=new Vector3(w*.5f,-h*.5f,-1.4f);
            collider.size=new Vector3(w,h,2.8f);
            var button=face.gameObject.AddComponent<SpatialButton>();
            // Keep the focus mark inside its target. The collider and hit
            // rectangle never move, even when both controllers point at it.
            float mark=Mathf.Min(64f,w*.42f);
            var edge=Strip("Focus edge",(w-mark)*.5f,h-4,mark,3,tint==Mint?Ink:Mint);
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
        internal void Frame(string name="Frame",float thickness=1.5f,Color? color=null)
        {
            Color c=color??Hairline;
            Strip(name+" top",0,0,width,thickness,c);
            Strip(name+" bottom",0,height-thickness,width,thickness,c);
            Strip(name+" left",0,0,thickness,height,c);
            Strip(name+" right",width-thickness,0,thickness,height,c);
        }

        /// <summary>Optional vertical rail/background strip (e.g. settings sidebar).</summary>
        internal Image RailStrip(string name,float x,float y,float w,float h,Color? color=null)
        {
            return Strip(name,x,y,w,h,color??Rail);
        }
    }
}
