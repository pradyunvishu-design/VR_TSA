using UnityEngine;
using UnityEngine.UI;
using Point3=System.Numerics.Vector3;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    internal sealed class FocusSurface : MonoBehaviour
    {
        PulseSurface face;
        Material ink;
        SpatialButton[] buttons;
        readonly RawImage[] cursors=new RawImage[2];
        Texture2D cursorTexture;
        static readonly Color ActiveTint=PulseSurface.Mint;
        static readonly Color IdleTint=new Color32(226,244,248,208);

        // An antialiased contact ring shared by both hands on this panel.
        // The dark keyline keeps the bright centre visible on pale controls.
        static Texture2D CursorTexture()
        {
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true)
            {
                name="PULSE | controller contact",
                hideFlags=HideFlags.DontSave,
                wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear
            };
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=x+.5f-size*.5f,dy=y+.5f-size*.5f;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                float ink=Mathf.Min(Mathf.Abs(r-24f)-3.1f,r-5f);
                float light=Mathf.Clamp01(.5f-ink);
                pixels[y*size+x]=new Color(light,light,light,Mathf.Clamp01(3.3f-ink));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        internal static FocusSurface Mount(PulseSurface surface,bool interactive)
        {
            var layer=surface.root.gameObject.AddComponent<FocusSurface>();
            layer.face=surface;
            if (interactive)
            {
                layer.buttons=surface.root.GetComponentsInChildren<SpatialButton>(true);
                layer.cursorTexture=CursorTexture();
                for(int i=0;i<2;i++)
                {
                    var dot=surface.Picture("Hand "+i,0,0,20,20,layer.cursorTexture);
                    layer.cursors[i]=dot;
                    dot.rectTransform.pivot=new Vector2(.5f,.5f);
                    dot.gameObject.SetActive(false);
                }
            }
            var canvas=surface.canvas;
            canvas.overrideSorting=true;
            canvas.sortingOrder=interactive ? 240:210;
            var shader=Resources.Load<Shader>("CommunicationSurface");
            if (!shader || !shader.isSupported) return layer;
            layer.ink=new Material(shader){name="PULSE | personal controls",hideFlags=HideFlags.DontSave};
            foreach (var g in surface.root.GetComponentsInChildren<Graphic>(true)) g.material=layer.ink;
            return layer;
        }

        internal SpatialButton Point(int index,Ray ray,out Vector3 end)
        {
            if (!Pick(ray,out var hit,out end,out var at))
            {
                Hide(index);
                return null;
            }
            var cursor=cursors[index];
            bool hot=hit && hit.Available;
            bool pressed=hot && hit.Pressed;
            float diameter=pressed ? 17f : hot ? 25f : 19f;
            var t=cursor.rectTransform;
            t.anchoredPosition=new Vector2(at.X+face.width*.5f,at.Y-face.root.rect.height*.5f);
            if (t.sizeDelta.x!=diameter) t.sizeDelta=new Vector2(diameter,diameter);
            cursor.color=pressed ? Color.white : hot ? ActiveTint : IdleTint;
            if (!cursor.gameObject.activeSelf) cursor.gameObject.SetActive(true);
            return hit;
        }

        // Desktop uses the system cursor, without toggling VR graphics every frame.
        internal SpatialButton MouseTarget(Ray ray) => Pick(ray,out var button,out _,out _) ? button : null;

        // A blank part of a panel still consumes the ray. Disabled buttons
        // block any larger row control underneath, without firing its action.
        bool Pick(Ray ray,out SpatialButton button,out Vector3 end,out System.Numerics.Vector2 at)
        {
            button=null;
            at=default;
            end=ray.origin+ray.direction*.56f;
            if (!isActiveAndEnabled || buttons==null) return false;
            var root=face.root;
            var from=root.InverseTransformPoint(ray.origin);
            var dir=root.InverseTransformVector(ray.direction);
            if (!PanelPoint.Hit(new Point3(from.x,from.y,from.z),new Point3(dir.x,dir.y,dir.z),
                face.width,root.rect.height,out at)) return false;
            Vector3 contact=root.TransformPoint(new Vector3(at.X,at.Y,0));
            if (!face.glass.Contains(face.glass.rectTransform.InverseTransformPoint(contact))) return false;
            end=contact;
            for(int i=buttons.Length-1;i>=0;i--)
            {
                var b=buttons[i];
                if (!b || !b.isActiveAndEnabled) continue;
                var t=b.transform as RectTransform;
                if (!t) continue;
                Vector2 local=t.InverseTransformPoint(end);
                if (!t.rect.Contains(local)) continue;
                if (b.TryGetComponent<RoundedFace>(out var tile) && !tile.Contains(local)) continue;
                button=b;
                break;
            }
            return true;
        }

        // Unlike Point, this test has no aiming or cursor side effects.
        internal static bool Between(RectTransform panel,Vector3 from,Vector3 target)
        {
            if (!panel || !panel.gameObject.activeInHierarchy) return false;
            var a = panel.InverseTransformPoint(from);
            var b = panel.InverseTransformPoint(target);
            if (a.z >= 0 || b.z <= 0) return false;
            return panel.rect.Contains(Vector3.Lerp(a, b, -a.z/(b.z-a.z)));
        }

        internal bool Contains(int index) => isActiveAndEnabled && cursors[index] && cursors[index].gameObject.activeSelf;
        internal void Hide(int index) { if (cursors[index] && cursors[index].gameObject.activeSelf) cursors[index].gameObject.SetActive(false); }
        // Fade only the ink. The ray plane stays fixed and usable from frame one.
        CanvasGroup reveal;
        void OnEnable()
        {
            var session=PracticeSession.Instance;
            if (!session || session.reducedMotion) return;
            if (!TryGetComponent(out reveal)) reveal=gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(Reveal());
        }

        System.Collections.IEnumerator Reveal()
        {
            float start=Time.unscaledTime;
            while (Time.unscaledTime-start<.12f)
            {
                reveal.alpha=Mathf.SmoothStep(.64f,1f,(Time.unscaledTime-start)/.12f);
                yield return null;
            }
            reveal.alpha=1f;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (reveal) reveal.alpha=1f;
            Hide(0);
            Hide(1);
        }
        void OnDestroy() { if (ink) Destroy(ink); if (cursorTexture) Destroy(cursorTexture); }
    }
}
