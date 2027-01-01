using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Drawn in world space, depth-tested against the environment, with no input targets.
    internal sealed class ScoutBeacon : MonoBehaviour
    {
        Material gold;
        Transform anchor, badge;
        GameObject ring, diamond, pulse;

        void Awake()
        {
            gold=new Material(Resources.Load<Shader>("PracticePanelSurface")) { color=new Color32(255,183,36,255) };
            anchor=new GameObject("Scout route").transform;
            anchor.SetParent(transform,false);
            badge=new GameObject("Bearing").transform;
            badge.SetParent(anchor,false);
            var circle=new Vector3[56];
            for (int i=0;i<circle.Length;i++)
            {
                float a=i*2*Mathf.PI/circle.Length;
                circle[i]=new Vector3(.86f*Mathf.Cos(a),.035f,.86f*Mathf.Sin(a));
            }
            ring=Stroke("Stop",anchor,.068f,true,circle);
            diamond=Stroke("Stamp",badge,.031f,true,new Vector3(0,.29f),new Vector3(.29f,0),
                new Vector3(0,-.29f),new Vector3(-.29f,0));
            pulse=Stroke("Pulse",badge,.021f,false,new Vector3(-.16f,0),new Vector3(-.08f,0),
                new Vector3(-.033f,.1f),new Vector3(.032f,-.1f),new Vector3(.075f,0),new Vector3(.16f,0));
            Stroke("Via",badge,.049f,false,new Vector3(-.17f,-.36f), new Vector3(0,-.47f),new Vector3(.17f,-.36f));
            Hide();
        }

        GameObject Stroke(string title,Transform parent,float width,bool loop,params Vector3[] points)
        {
            var line=new GameObject(title).AddComponent<LineRenderer>();
            line.transform.SetParent(parent,false);
            line.useWorldSpace=false;
            line.sharedMaterial=gold;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.widthMultiplier=width;
            line.loop=loop;
            line.numCornerVertices=3;
            line.numCapVertices=2;
            line.positionCount=points.Length;
            line.SetPositions(points);
            return line.gameObject;
        }

        internal void Hide() => anchor.gameObject.SetActive(false);
        internal void Show(Vector3 point,Transform eye,bool still,bool via)
        {
            if (!anchor.gameObject.activeSelf) anchor.gameObject.SetActive(true);
            if (ring.activeSelf==via)
            {
                ring.SetActive(!via);
                diamond.SetActive(!via);
                pulse.SetActive(!via);
            }
            anchor.position=point;
            var toward=Vector3.ProjectOnPlane(eye.position-point,Vector3.up);
            if (toward.sqrMagnitude>.001f) badge.rotation=Quaternion.LookRotation(toward);
            badge.localPosition=Vector3.up*((via ? 1.1f : 1.43f)+(still?0:.042f*Mathf.Sin(Time.time*2.65f)));
        }

        void OnDestroy()
        {
            if (gold) Destroy(gold);
        }
    }
}
