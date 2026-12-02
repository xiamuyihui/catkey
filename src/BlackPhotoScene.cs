using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class BlackPhotoScene
    {
        private const int Width = 640, Height = 427, Stride = Width * 4;
        private static readonly Rect Stage = new Rect(0, 0, Width, Height);
        private readonly BitmapSource[] keys, yawns, coffee, mouse, head;
        private BitmapSource neutral;
        private readonly BitmapSource cup;
        private readonly BitmapSource equipment;
        private readonly BitmapSource mouseSprite;
        private static readonly Transform Placement = new MatrixTransform(1.88,0,0,1.88,25,224);
        private readonly PhotoEyelids eyes;
        private readonly Dictionary<string, BlackFrameBlend> blends = new Dictionary<string, BlackFrameBlend>();

        internal BlackPhotoScene()
        {
            keys = Read("BlackKeys", 3, 3);
            neutral = keys[0];
            yawns = Read("BlackYawn", 2, 2);
            coffee = Read("BlackCoffee", 2, 2);
            mouse = Read("BlackMouseFour", 2, 2);
            head = Read("BlackHead", 2, 2);
            cup = ExtractCup(coffee[0]);
            equipment = MakeEquipment(keys[2]);
            mouseSprite = Cut(keys[0], PetTheme.Shape("M 113,393 Q 130,373 166,375 C 195,375 227,380 239,395 Q 244,407 221,410 C 181,414 137,402 113,398 Z"));
            keys = Foregrounds(keys, false);
            yawns = Foregrounds(yawns, false);
            coffee = Foregrounds(coffee, true);
            mouse = Foregrounds(mouse, false);
            head = Foregrounds(head, false);
            neutral = keys[0];
            Warm("head", new[]{neutral,keys[1],keys[2],keys[3],keys[4]});
            Warm("left", new[]{keys[4],keys[5],keys[6]});
            Warm("right", new[]{keys[4],keys[7],keys[8]});
            Warm("coffee", new[]{neutral,coffee[0],coffee[1],coffee[2],coffee[3]});
            Warm("mouse", mouse);
            Warm("yawn", new[]{neutral,yawns[0],yawns[1],yawns[2],yawns[3]});
            // Eyelid coordinates are adapted to this character's own eyes.
            eyes = new PhotoEyelids(neutral, 285, 136, 344, 135);
        }

        internal void Draw(DrawingContext d, PetPose pose, double reach, double left, double right,
            double movement, double dx, double dy, double press)
        {
            d.PushTransform(Placement);
            d.DrawImage(equipment,Stage);
            double slide=Math.Max(-13,Math.Min(13,dx))*movement;
            d.DrawImage(mouseSprite,new Rect(90+slide,dy*movement*.25,Width,Height));
            bool drinking = pose.CupGrip > .002 || pose.CupLift > .002;
            if (pose.Yawn > .003)
                Transition(d,"yawn",new[]{neutral,yawns[0],yawns[1],yawns[2],yawns[3]},pose.Yawn);
            else if (drinking)
                Transition(d,"coffee",new[]{neutral,coffee[0],coffee[1],coffee[2],coffee[3]},
                    .25 * pose.CupGrip + .75 * pose.CupLift);
            else if (reach > .025)
            {
                if(reach<.94) Transition(d,"head",new[]{neutral,keys[1],keys[3],keys[4]},reach/.94);
                else if(left>=right) Transition(d,"left",new[]{keys[4],keys[5],keys[6]},left);
                else Transition(d,"right",new[]{keys[4],keys[7],keys[8]},right);
            }
            else if(movement>.045 || Math.Abs(dx)+Math.Abs(dy)>.25 || press>.06)
                Transition(d,"mouse",mouse,Math.Max(0,Math.Min(1,.35+(dx-.5*dy)/39)));
            else d.DrawImage(neutral,Stage);
            if(!drinking) d.DrawImage(cup,Stage);
            if(!drinking && pose.Yawn<=.003 && reach<.025) eyes.Draw(d,pose.Eyelids);
            d.Pop();
        }

        private void Warm(string group, BitmapSource[] frames)
        {
            for(int i=0;i<frames.Length-1;i++)
                blends[group+i]=new BlackFrameBlend(frames[i],frames[i+1]);
        }

        private static BitmapSource Cut(BitmapSource photo,Geometry outline)
        {
            var v=new DrawingVisual();using(var d=v.RenderOpen()){
                d.PushClip(outline);d.DrawImage(photo,Stage);d.Pop();}
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
        }

        private static BitmapSource MakeEquipment(BitmapSource photo)
        {
            var v=new DrawingVisual();
            using(var d=v.RenderOpen()){
                var table=PetTheme.Shape("M 27,374 Q 320,348 611,374 C 637,378 640,400 613,409 Q 320,444 29,411 C 3,406 2,381 27,374 Z");
                var shade=new LinearGradientBrush(Color.FromRgb(204,201,195),Color.FromRgb(175,172,166),90);
                d.DrawGeometry(shade,null,table);
                var stone=new CroppedBitmap(photo,new Int32Rect(575,387,33,18));
                var texture=new ImageBrush(stone){ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,33,18),TileMode=TileMode.FlipXY};
                d.PushOpacity(.32);d.DrawGeometry(texture,null,table);d.Pop();
                var laptop=PetTheme.Shape("M 416,175 Q 417,171 423,170 L 604,163 Q 619,160 616,178 L 565,375 Q 563,382 555,385 L 382,409 Q 374,412 368,408 L 231,389 L 231,374 367,355 Z");
                d.PushClip(laptop);d.DrawImage(photo,Stage);d.Pop();
            }
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
        }

        private static BitmapSource[] Foregrounds(BitmapSource[] frames,bool withCup)
        {
            var result=new BitmapSource[frames.Length];
            for(int i=0;i<frames.Length;i++){
                var data=Pixels(frames[i]);
                var mask=new bool[Width*Height];
                for(int y=0;y<Height;y++)for(int x=0;x<Width;x++){
                    int p=(y*Width+x)*4;
                    double edge=409-.245*Math.Max(0,y-170);
                    double light=(data[p]+data[p+1]+data[p+2])/3.0;
                    bool region=x<edge && y<376 && data[p+3]>0;
                    double nearX=(x-246)/61.0,nearY=(y-335)/36.0;
                    double farX=(x-341)/51.0,farY=(y-328)/28.0;
                    bool limb=x<223 || nearX*nearX+nearY*nearY<1 || farX*farX+farY*farY<1;
                    bool body=y<312 || (light<100 && limb);
                    // Include complete blue mug and handle along with the same photographed foreleg.
                    bool ceramic=withCup && x<342 && y<407 && data[p]>data[p+2]*1.18 && data[p]>data[p+1]*1.04;
                    mask[y*Width+x]=region&&body || ceramic;
                }
                // Fill tiny bright fur, claws and rim highlights within the subject boundary.
                for(int y=1;y<Height-1;y++)for(int x=1;x<Width-1;x++){
                    int at=y*Width+x;
                    if(!mask[at] && mask[at-1]&&mask[at+1]&&mask[at-Width]&&mask[at+Width])mask[at]=true;
                }
                for(int k=0;k<mask.Length;k++)if(!mask[k])Array.Clear(data,k*4,4);
                result[i]=Frozen(data);
            }
            return result;
        }

        private static BitmapSource Frozen(byte[] pixels)
        {
            var frame=BitmapSource.Create(Width,Height,96,96,PixelFormats.Pbgra32,null,pixels,Stride);
            frame.Freeze();return frame;
        }

        private void Transition(DrawingContext d,string group,BitmapSource[] frames,double phase)
        {
            double at=Math.Max(0,Math.Min(1,phase))*(frames.Length-1);
            int index=Math.Min(frames.Length-2,(int)at);
            string id=group+index;
            BlackFrameBlend blend;
            if(!blends.TryGetValue(id,out blend))
            {blend=new BlackFrameBlend(frames[index],frames[index+1]);blends.Add(id,blend);}
            blend.Draw(d,at-index);
        }

        private BitmapSource[] Read(string name,int columns,int rows)
        {
            var atlas=PetCostume.Asset(name);
            int cw=atlas.PixelWidth/columns,ch=atlas.PixelHeight/rows;
            var result=new BitmapSource[columns*rows];
            for(int i=0;i<result.Length;i++)
            {
                var crop=new CroppedBitmap(atlas,new Int32Rect(i%columns*cw,i/columns*ch,cw,ch));
                var visual=new DrawingVisual();
                using(var d=visual.RenderOpen())
                    d.DrawImage(crop,new Rect(0,0,Width,ch*Width/(double)cw));
                var bitmap=new RenderTargetBitmap(Width,Math.Max(Height,ch*Width/cw),96,96,PixelFormats.Pbgra32);
                bitmap.Render(visual);
                var pixels=Pixels(bitmap);
                RemoveBackground(pixels,bitmap.PixelWidth,bitmap.PixelHeight);
                var cut=BitmapSource.Create(bitmap.PixelWidth,bitmap.PixelHeight,96,96,PixelFormats.Pbgra32,null,pixels,Stride);
                int offsetX=0,offsetY=0;
                if(neutral!=null) Align(cut,neutral,out offsetX,out offsetY);
                visual=new DrawingVisual();
                using(var d=visual.RenderOpen())
                {

                    d.DrawImage(cut,new Rect(offsetX,offsetY,cut.PixelWidth,cut.PixelHeight));
                }
                var aligned=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);aligned.Render(visual);
                result[i]=Hardware(aligned);
                if(neutral==null && i==0) neutral=result[0];
            }
            return result;
        }

        private static BitmapSource Hardware(BitmapSource image)
        {
            var moving=Pixels(image);
            var v=new DrawingVisual();
            using(var d=v.RenderOpen())
            {
                d.DrawImage(BitmapSource.Create(Width,Height,96,96,PixelFormats.Pbgra32,null,moving,Stride),Stage);
                d.PushTransform(new MatrixTransform(.48,-.058,-.157,.57,488-623.5*.48+838.5*.157,277+623.5*.058-838.5*.57));
                d.DrawGeometry(PetTheme.Solid(0x424245),null,DeskEquipment.Badge);d.Pop();
            }
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
        }

        private static BitmapSource ExtractCup(BitmapSource frame)
        {
            var v=new DrawingVisual();using(var d=v.RenderOpen())
            {
                d.PushClip(PetTheme.Shape("M 116,338 C 119,326 179,326 197,337 L 194,374 Q 187,406 159,406 L 137,401 130,381 C 103,381 100,354 116,345 Z"));
                d.DrawImage(frame,Stage);d.Pop();
            }
            var cup=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);cup.Render(v);cup.Freeze();return cup;
        }

        private static byte[] Pixels(BitmapSource image)
        {
            var converted=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
            var data=new byte[converted.PixelWidth*converted.PixelHeight*4];converted.CopyPixels(data,converted.PixelWidth*4,0);return data;
        }

        private static void RemoveBackground(byte[] p,int width,int height)
        {
            var seen=new bool[width*height];var queue=new int[seen.Length];int head=0,tail=0;
            for(int x=0;x<width;x++){Visit(p,seen,queue,ref tail,x);Visit(p,seen,queue,ref tail,(height-1)*width+x);}
            for(int y=0;y<height;y++){Visit(p,seen,queue,ref tail,y*width);Visit(p,seen,queue,ref tail,y*width+width-1);}
            while(head<tail){int k=queue[head++],x=k%width,y=k/width;
                if(x>0)Visit(p,seen,queue,ref tail,k-1);if(x<width-1)Visit(p,seen,queue,ref tail,k+1);
                if(y>0)Visit(p,seen,queue,ref tail,k-width);if(y<height-1)Visit(p,seen,queue,ref tail,k+width);}
            for(int i=0;i<seen.Length;i++)if(seen[i])Array.Clear(p,i*4,4);
        }
        private static void Visit(byte[] p,bool[] seen,int[] q,ref int tail,int k)
        {
            int a=k*4;if(seen[k] || (p[a+3]>0 && Math.Min(p[a],Math.Min(p[a+1],p[a+2]))<220))return;
            seen[k]=true;q[tail++]=k;
        }

        private static void Align(BitmapSource frame,BitmapSource reference,out int dx,out int dy)
        {
            var a=Pixels(frame);var b=Pixels(reference);long best=long.MaxValue;dx=dy=0;
            // Register the fixed lid and hinge using both high-contrast edges and the silver surface.
            for(int y=-145;y<=25;y+=2)for(int x=-32;x<=32;x+=2)
            {
                long error=0;
                for(int row=170;row<402;row+=8)for(int col=400;col<615;col+=8)
                {int sx=col-x,sy=row-y;if(sx<0||sx>=frame.PixelWidth||sy<0||sy>=frame.PixelHeight){error+=80000;continue;}
                    int p=(sy*frame.PixelWidth+sx)*4,q=(row*Width+col)*4;
                    for(int c=0;c<4;c++){int diff=a[p+c]-b[q+c];error+=diff*diff;}}
                if(error<best){best=error;dx=x;dy=y;}
            }
        }
    }
}
