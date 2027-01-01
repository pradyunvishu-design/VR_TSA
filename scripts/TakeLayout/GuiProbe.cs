// Capture draw calls only. There is no renderer, texture allocation or input device.
// Width-sensitive CalcHeight requests go to the local Python font probe.
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace UnityEngine
{
    public enum HideFlags { HideAndDontSave }
    public enum FontStyle { Normal, Bold }
    public enum TextAnchor { UpperLeft, UpperCenter, MiddleLeft, MiddleCenter }
    public enum TextClipping { Clip }
    public enum ScaleMode { ScaleToFit }
    public enum EventType { Repaint }
    public class Event { public static Event current=new(); public EventType type=EventType.Repaint; }
    public class Camera { public static Camera main=new(); }
    public static class Time { public const float unscaledTime=20; }
    public static class Screen { public static int width,height; }
    public static class Mathf
    {
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float Clamp01(float n)=>Math.Clamp(n,0,1);
    }
    public record Color32(byte red,byte green,byte blue,byte alpha)
    {
        public static implicit operator Color(Color32 c)=>new(c.red/255f,c.green/255f,c.blue/255f,c.alpha/255f);
    }
    public record Color(float r,float g,float b,float a=1) { public static Color white=new(1,1,1); }
    public record Rect(float x,float y,float w,float h);
    public record Vector3(float x,float y,float z=0);
    public record Quaternion { public static Quaternion identity=new(); }
    public record Matrix4x4(Vector3 offset,Vector3 scale)
    {
        public static Matrix4x4 TRS(Vector3 t,Quaternion rotation,Vector3 s)=>new(t,s);
    }
    public class Texture2D
    {
        public HideFlags hideFlags;
        public static Texture2D whiteTexture=new(1,1);
        public Texture2D(int w,int h) {}
        public void SetPixel(int x,int y,Color color) {}
        public void Apply(bool a,bool b) {}
        public static implicit operator bool(Texture2D t)=>t!=null;
    }
    public class RenderTexture:Texture2D
    {
        public RenderTexture():base(1,1){}
        public bool IsCreated()=>true;
    }
    public static class Resources
    {
        public static bool present;
        public static T Load<T>(string name) where T:class=>present ? new Texture2D(1,1) as T : null;
    }
    public record RectOffset(int l=0,int r=0,int t=0,int b=0);
    public class GUIStyleState { public Texture2D background; public Color textColor; }
    public class GUIContent { public string text; }
    public class GUIStyle
    {
        public GUIStyleState normal=new(),hover=new(),focused=new(),active=new();
        public bool wordWrap,richText;
        public RectOffset padding=new(4,4,2,2),border;
        public TextAnchor alignment;
        public TextClipping clipping;
        public FontStyle fontStyle;
        public int fontSize;
        internal int requested;
        public GUIStyle() {}
        public GUIStyle(GUIStyle other)
        {
            fontSize=other.fontSize; fontStyle=other.fontStyle; alignment=other.alignment;
            wordWrap=other.wordWrap; padding=other.padding;
        }
        static readonly Dictionary<string,int> heights=new();
        public float CalcHeight(GUIContent value,float width)
        {
            requested=Math.Max(requested,fontSize);
            string q=JsonSerializer.Serialize(new { measure=value.text,width,fontSize,bold=fontStyle==FontStyle.Bold,wordWrap,padding });
            if (!heights.TryGetValue(q,out int answer))
            {
                Console.WriteLine(q);
                Console.Out.Flush();
                heights[q]=answer=int.Parse(Console.ReadLine());
            }
            return answer;
        }
    }
    public class Skin { public GUIStyle label=new(),button=new(); }
    static class GUI
    {
        public static Skin skin=new();
        public static Matrix4x4 matrix;
        public static Color color=Color.white;
        public static bool enabled=true;
        public static int depth;
        static readonly List<object> trace=new();
        public static void Frame(string name,Action draw,string rook="")
        {
            trace.Clear();
            matrix=new(new(0,0),new(1,1,1));
            draw();
            if (matrix.scale.x!=1 || matrix.scale.y!=1 || matrix.offset.x!=0 || matrix.offset.y!=0 ||
                depth!=0 || color!=Color.white || !enabled) throw new Exception("GUI state leaked: "+name);
            Console.WriteLine(JsonSerializer.Serialize(new { name,rook,Screen.width,Screen.height,trace }));
        }
        public static void DrawTexture(Rect rect,Texture2D image,ScaleMode mode=ScaleMode.ScaleToFit)
        {
            string kind=image==Texture2D.whiteTexture?"fill":image is RenderTexture?"still":"logo";
            trace.Add(new {kind,rect,matrix});
        }
        static void Text(string kind,Rect rect,string value,GUIStyle style)
        {
            if (!string.IsNullOrWhiteSpace(value))
                trace.Add(new {kind,rect,matrix,value,style.fontSize,style.wordWrap,style.padding,
                    align=style.alignment.ToString(),bold=style.fontStyle==FontStyle.Bold,
                    requested=Math.Max(style.fontSize,style.requested)});
            style.requested=0;
        }
        public static void Label(Rect rect,GUIContent value,GUIStyle style)=>Text("label",rect,value.text,style);
        public static void Label(Rect rect,string value,GUIStyle style)=>Text("label",rect,value,style);
        public static bool Button(Rect rect,string value,GUIStyle style)
        {
            Text("button",rect,value,style);
            return false;
        }
    }
}
