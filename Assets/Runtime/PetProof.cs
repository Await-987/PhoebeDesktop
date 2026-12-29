#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Phoebe
{
    public static class PetProof
    {
        [MenuItem("Phoebe/Check Motion")]
        public static void CheckMotion()
        {
            var state=Random.state;
            try { Random.InitState(99); Verify(); }
            finally { Random.state=state; }
        }
        static void Verify()
        {
            var test=new PetMotor(new DesktopSurfaces(false),1,_=>{});
            void require(bool ok,string message){if(!ok) throw new System.Exception(message);}
            void advance(int steps){for(int j=0;j<steps;j++)test.Tick(.02f);}
            test.Command(1);advance(200);require(test.Paused&&test.Action==Act.Idle,"pause");
            test.Command(3);advance(200);require(!test.OnFloor&&test.Feet.y==420,"climb");
            test.Command(2);advance(25);require(test.Action==Act.Jump&&test.Feet.y<300,"hop");
            advance(70);require(!test.OnFloor&&test.Feet.y==420,"land");
            test.Drag(new Vector2(760,215));require(test.Held,"drag");test.Drop();advance(70);
            require(!test.OnFloor&&test.Feet.y==240,"top window");
            test.Command(2);advance(100);require(test.OnFloor&&test.Feet.y==640,"down");
            test.Pat(true);require(test.Action==Act.Pout,"pout");advance(68);require(test.Action==Act.Love,"love");
            test.Command(4);advance(100);require(test.Action==Act.Doze,"sleep");
            test.Command(5);require(test.Action==Act.Wave,"wave");
            test.Command(6);advance(50);
            test.Resize(.75f);advance(50);test.Resize(1.25f);advance(50);
            require(test.Zoom==1.25f&&test.Feet.y==640,"size");
            test.Command(1);advance(12000);
            Debug.Log("PET TESTS PASSED");
        }
    }
}
#endif
