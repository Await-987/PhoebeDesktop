using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal enum TraceKind { None, Circling, Circle, Heart, Wiggle, Rise, Hover }

    // Short, distance-sampled strokes in design pixels relative to the feet.
    // Keep only the nearby stroke, never global screen coordinates or clicks.
    internal sealed class PointerTrace
    {
        const int Capacity=256;
        const float Lifetime=4.5f;
        static readonly Vector2 Head=new Vector2(0,-132);
        readonly Vector2[] points=new Vector2[Capacity];
        readonly float[] times=new float[Capacity];
        int count;
        float time,hover,stroke;
        Vector2 anchor;
        bool circling;
        internal bool Drawing => hover>0||count>0&&stroke>=40&&time-times[count-1]<.3f;

        internal void Reset()
        {
            count=0;time=hover=stroke=0;circling=false;
        }

        internal TraceKind Sample(Vector2 local,float dt)
        {
            if(Abs(local.x)>340||local.y< -470||local.y>120)
            {
                Reset();
                return TraceKind.None;
            }
            time+=dt;
            if(Abs(local.x)<=70&&local.y>=-295&&local.y<=-188)
            {
                if(hover==0||(anchor-local).sqrMagnitude>49){anchor=local;hover=0;}
                hover+=dt;
                if(hover>=1.1f)return TraceKind.Hover;
            }
            else hover=0;

            if(count>0)
            {
                float delay=time-times[count-1];
                float dist=(local-points[count-1]).sqrMagnitude;
                if(delay>.42f||dist>230*230){count=0;circling=false;}
                else if(dist<16)return circling&&delay<.20f?TraceKind.Circling:TraceKind.None;
            }
            if(count==0)time=stroke=0;
            else stroke+=(local-points[count-1]).magnitude;
            if(count==Capacity)
            {
                // Leave room for another batch without allocating a growing list.
                count-=32;
                System.Array.Copy(points,32,points,0,count);
                System.Array.Copy(times,32,times,0,count);
            }
            points[count]=local;times[count++]=time;
            return Classify(local);
        }

        TraceKind Classify(Vector2 tip)
        {
            // Work backwards so an approach to the first point of a gesture
            // doesn't invalidate an otherwise clean stroke.
            circling=false;
            Vector2 lo=tip,hi=tip;
            float length=0,area=0,turn=0,rotation=0,extreme=tip.x;
            int direction=0,swings=0;
            for(int i=count-2;i>=0;i--)
            {
                float span=time-times[i];
                if(span>Lifetime)break;
                var a=points[i];var b=points[i+1];
                lo=Vector2.Min(lo,a);hi=Vector2.Max(hi,a);
                float w=hi.x-lo.x,h=hi.y-lo.y;
                length+=(b-a).magnitude;
                if(span<=1.05f&&lo.y>=-320&&hi.y<=-10)
                {
                    // Count substantial alternating strokes; ignore small reversals.
                    float dx=a.x-extreme;
                    if(direction*dx>0)extreme=a.x;
                    else if(Abs(dx)>=74)
                    {
                        direction=dx>0?1:-1;swings++;extreme=a.x;
                    }
                    if(swings>=3&&lo.x<40&&hi.x> -40&&h<.35f*w+12&&length>span*335)
                        return TraceKind.Wiggle;
                }
                float rise=a.y-tip.y;
                if(span>=.60f&&span<=3&&tip.y<=-217&&a.y>=-176&&a.y<=-42&&
                    Abs(a.x)<=105&&rise>=90&&rise<=span*250&&length<rise*1.19f&&
                    w<Max(26,rise*.18f)&&Straight(i,a,tip))
                    return TraceKind.Rise;

                Vector2 u=a-Head,v=b-Head;
                float cross=u.x*v.y-u.y*v.x;
                area+=cross;
                float angle=Atan2(cross,Vector2.Dot(u,v));
                turn+=angle;rotation+=Abs(angle);
                if(Abs(turn)>1.55f&&Abs(turn)>.80f*rotation&&length>115&&span>.16f&&
                    Min(w,h)>42&&length>1.065f*(a-tip).magnitude&&
                    (lo-Head).sqrMagnitude<330*330&&(hi-Head).sqrMagnitude<330*330)
                    circling=true;

                if(span<.40f||count-i<11||w<74||h<74||w>h*1.85f||h>w*1.8f)continue;
                float gap=(a-tip).magnitude;
                if(gap>.14f*Min(w,h)||length+gap>2.14f*(w+h))continue;
                // Close the polygon back to its starting point, then compare
                // area against its bounding box regardless of drawing direction.
                var last=tip-Head;
                float fill=Abs(area+last.x*u.y-last.y*u.x)/(2*w*h);
                if(fill<.40f||fill>.90f)continue;
                if(HasNotch(i,lo,w,h))return TraceKind.Heart;
                if(w>=120&&h>=115&&fill>.67f&&Abs(turn)>5.7f&&rotation<7.7f&&
                    ((hi+lo)*.5f-Head).magnitude<Min(w,h)*.40f)return TraceKind.Circle;
            }
            return circling?TraceKind.Circling:TraceKind.None;
        }

        // A slow circle also has a near-vertical side. Check its curvature
        // against a straight lift, allowing a little hand tremor.
        bool Straight(int first,Vector2 a,Vector2 b)
        {
            for(int i=first+1;i<count-1;i++)
            {
                float x=Lerp(a.x,b.x,(a.y-points[i].y)/(a.y-b.y));
                if(Abs(points[i].x-x)>8)return false;
            }
            return true;
        }

        bool HasNotch(int first,Vector2 lo,float width,float height)
        {
            // Two high lobes on either side of a dip, tapering to one low tip.
            float left=1,right=1,dip=0,bottom=0;
            for(int i=first;i<count;i++)
            {
                var p=points[i]-lo;
                float x=p.x/width,y=p.y/height;
                if(x<.38f)left=Min(left,y);
                if(x>.62f)right=Min(right,y);
                if(x>=.34f&&x<=.66f&&y<.5f)dip=Max(dip,y);
                if(x<.25f||x>.75f)bottom=Max(bottom,y);
            }
            return dip>Max(left,right)+.085f&&bottom<.88f;
        }
    }
}
