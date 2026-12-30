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
        readonly RectTransform[] cursors=new RectTransform[2];

        internal static FocusSurface Mount(PulseSurface surface,bool interactive)
        {
            var layer=surface.root.gameObject.AddComponent<FocusSurface>();
            layer.face=surface;
            if (interactive)
            {
                layer.buttons=surface.root.GetComponentsInChildren<SpatialButton>(true);
                for(int i=0;i<2;i++)
                {
                    var dot=surface.Strip("Hand "+i,0,0,13,13,i==0?PulseSurface.Brass:PulseSurface.Paper);
                    layer.cursors[i]=dot.rectTransform;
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
            end=ray.origin+ray.direction*.56f;
            if (!isActiveAndEnabled || buttons==null) return null;
            var root=face.root;
            var from=root.InverseTransformPoint(ray.origin);
            var dir=root.InverseTransformVector(ray.direction);
            if (!PanelPoint.Hit(new Point3(from.x,from.y,from.z),new Point3(dir.x,dir.y,dir.z),
                face.width,face.height,out var at))
            {
                Hide(index);
                return null;
            }
            end=root.TransformPoint(new Vector3(at.X,at.Y,0));
            var cursor=cursors[index];
            cursor.anchoredPosition=new Vector2(at.X+face.width*.5f-6.5f,at.Y-face.height*.5f+6.5f);
            cursor.gameObject.SetActive(true);
            for(int i=buttons.Length-1;i>=0;i--)
            {
                var b=buttons[i];
                if (!b || !b.isActiveAndEnabled) continue;
                var t=b.transform as RectTransform;
                if (t && t.rect.Contains(t.InverseTransformPoint(end))) return b;
            }
            return null;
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
        internal void Hide(int index) { if (cursors[index]) cursors[index].gameObject.SetActive(false); }
        void OnDisable() { Hide(0);Hide(1); }
        void OnDestroy() { if (ink) Destroy(ink); }
    }
}
