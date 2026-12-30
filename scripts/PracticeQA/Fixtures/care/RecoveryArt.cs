// Calibration fixtures from the reimported case. The original deck is at .895 m.
using UnityEngine;

namespace First180.Practice
{
    public class RecoveryArt : MonoBehaviour
    {
        public readonly Transform LidGrip, LidPivot, WrapGrip, SealGrip, Parcel, Bay, CoolantGrip;
        public bool Valid = true, wrapped, bagged, cooled, packed;
        public float lid;
        readonly Vector3 home = new(-.381f,.035f,0);
        public RecoveryArt()
        {
            Transform Part(float x, float y, float z) => new Transform { parent=transform,localPosition=new(x,y,z) };
            transform.position = new(.187f,.895f,.77f);
            LidPivot = Part(0,.093f,.095f);
            LidGrip = Part(0,0,0);
            LidGrip.parent=LidPivot;
            LidGrip.localPosition=new(0,.058f,-.157f);
            WrapGrip=Part(-.381f,.032f,.104f);
            SealGrip=Part(-.263f,.014f,-.126f);
            Parcel=Part(-.381f,.035f,0);
            Bay=Part(0,.0545f,.029f);
            CoolantGrip=Part(0,.0659f,-.14f);
        }
        public void Set(bool w,bool s,bool p,bool c,float o)
        {
            wrapped=w; bagged=s; packed=p; cooled=c; lid=o;
            LidPivot.localRotation=Quaternion.Euler(100*o,0,0);
            CoolantGrip.localPosition=c ? new Vector3(0,.0853f,-.054f) : new Vector3(0,.0659f,-.14f);
        }
        public void SetParcelOffset(Vector3 here, Quaternion turn) => Parcel.SetLocalPositionAndRotation(here,turn);
        public void ResetParcelOffset() => Parcel.localPosition = packed ? Bay.localPosition : home;
    }
}
