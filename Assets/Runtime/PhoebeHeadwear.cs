using UnityEngine;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        Bone frontClip,sideClip;
        // Column 0 hides the pin behind the head, 1 is the complete icon.
        // Columns 2..4 are the curved crops used in the intermediate views.
        readonly Sprite[,] clipArt=new Sprite[5,5];
        int clip=-1;
        internal Sprite ClipIcon(int index)=>clipArt[index,1];
        internal bool TomatoClip {get=>Clip==1;set=>Clip=value?1:0;}
        internal int Clip
        {
            get=>clip;
            set
            {
                int index=value>=1&&value<=4?value:0;
                if(index==clip)return;
                clip=index;
                void Apply(Bone pin)
                {
                    if(pin==null)return;
                    pin.Show(index!=0);
                    if(index!=0)pin.t.GetComponentInChildren<SpriteRenderer>(true).sprite=ClipIcon(index);
                }
                Apply(frontClip);Apply(sideClip);Apply(turnClip);
                oblique?.Dress(headwear,index);
            }
        }

        void SetupHairClip()
        {
            // The blue pin is baked into just two drawings in Phoebe.svg. Cover
            // its full footprint in those drawings, below the profile's brim.
            const string key="TomatoClip";
            var art=Resources.Load<Texture2D>(key);
            var sprite=Sprite.Create(art,new Rect(0,0,art.width,art.height),Vector2.one*.5f,.95f,0,SpriteMeshType.FullRect);
            sprite.name=key;
            sheet.Add(key,(sprite,Vector2.zero));
            clipArt[1,1]=sprite;
            var pins=Resources.Load<Texture2D>("MarketPins");
            for(int index=2;index<=4;index++)
            for(int view=1;view<=4;view++)
            {
                int inset=view==1?16:0,side=192-2*inset;
                var region=new Rect((view-1)*192+inset,(4-index)*192+inset,side,side);
                var piece=Sprite.Create(pins,region,Vector2.one*.5f,view==1?.95f:1,0,SpriteMeshType.FullRect);
                piece.name=$"Pin-{index}-{view}";
                sheet.Add(piece.name,(piece,Vector2.zero));
                clipArt[index,view]=piece;
            }
            frontClip=Part(face,key,0,0,9,604,291);
            sideClip=Part(leftSide.profile,key,0,0,7,252,305);
            Clip=0;
        }

        int headwear;
        static int HatStyle(int index)=>index>=1&&index<=2?index:0;
        internal Sprite HatIcon(int index)=>HatInk(HatStyle(index),"hat",0).sprite;

        internal int Headwear
        {
            get => headwear;
            set
            {
                int style=HatStyle(value);
                if(style==headwear)return;
                headwear=style;
                // Swap only the ink. Every pose, including a turn mid-spin, keeps
                // its animated pivot, hand targets, draw order and hit regions.
                Dress(hat,"hat",0);
                Dress(leftSide.brim,"sideHat",1);
                Dress(rightSide.brim,"rightHat",1,true);
                Dress(backHat,"backHat",2);
                oblique?.Dress(style,Clip);
            }
        }

        (Sprite sprite,Vector2 center) HatInk(int style,string original,int view)
        {
            // The original two profile drawings are distinct. Alternate hats
            // share one side drawing, mirrored about the sheet's x=440 axis.
            string key=style==0?original:$"Headwear-{style}-{view}";
            if(!sheet.TryGetValue(key,out var ink))
            {
                var atlas=Resources.Load<Texture2D>("Headwear");
                int w=atlas.width/3,h=atlas.height/2;
                var rect=new Rect(view*w,(2-style)*h,w,h);
                var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,w/1024f,0,SpriteMeshType.FullRect);
                sprite.name=key;
                ink=(sprite,new Vector2(440,176));
                sheet.Add(key,ink); // Disposed with the other rig sprites.
            }
            return ink;
        }

        void Dress(Bone brim,string original,int view,bool right=false)
        {
            var ink=HatInk(headwear,original,view);
            var renderer=brim.t.GetComponentInChildren<SpriteRenderer>(true);
            renderer.sprite=ink.sprite;
            renderer.flipX=right&&headwear!=0;
            var offset=ink.center-brim.origin;
            renderer.transform.localPosition=new Vector3(offset.x,-offset.y,0);
        }
    }
}
