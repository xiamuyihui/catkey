using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class BlackPhotoScene
    {
        private const int Width = 640, Height = 427;
        private static readonly Rect Stage = new Rect(0, 0, Width, Height);
        private readonly BitmapSource mouseDesk, keyboardDesk, lid, lidWithCup, mouseContact;
        private readonly BlackFrameBlend[] head, leftKey, rightKey, yawn, drink;

        private static readonly Transform Placement = new MatrixTransform(1.88,0,0,1.88,25,224);
        private readonly BlackRasterCache raster = new BlackRasterCache();
        private const double MouseHome = 30;
        private readonly PhotoEyelids eyes;

        internal BlackPhotoScene()
        {
            var keys = Read("BlackKeys", 3, 3, 0, new int[]{0,0, 0,1, 2,1, 0,7, 2,7, 2,7, 0,11, 2,11, 2,9});
            var mouse = Read("BlackMouseFour", 2, 2, 1, new int[]{2,1})[0];
            var yawns = Read("BlackYawn", 2, 2, 0, new int[]{6,5, 8,-1, 6,9, 8,5});
            var coffee = Read("BlackCoffee", 2, 2, 0, new int[]{0,5, 2,3, 2,1, 4,3});
            var cupOutline = PetTheme.Shape("M 126,344 C 127,336 190,334 197,343 L 197,361 Q 195,386 181,401 Q 160,406 141,401 L 135,388 Q 111,388 108,370 Q 104,346 126,351 Z M 125,358 Q 112,353 114,368 Q 115,378 132,380 Z");
            var cup = Cut(coffee[0], cupOutline);
            var mouseOutline = PetTheme.Shape("M 127,390 Q 141,377 162,374 L 217,373 Q 245,377 253,390 Q 258,400 240,404 Q 223,411 196,405 L 141,398 Q 128,395 127,393 Z");
            var mouseCat = BlackMatte.Subject(mouse, BlackMatte.Mouse);
            var foreleg = PetTheme.Shape("M 68,331 Q 76,304 99,290 Q 122,277 143,298 C 167,318 204,323 228,345 L 260,369 263,417 55,417 Q 60,365 68,331 Z");
            var cutout = PetTheme.Shape("M 78,346 Q 86,321 108,311 Q 124,300 144,314 C 166,329 202,335 229,351 L 269,368 270,421 66,421 Q 68,374 78,346 Z");
            var torso = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(Stage), cutout);
            var fixedCat = Cut(mouseCat, torso);
            mouseContact = Composite(Cut(mouse,mouseOutline), Cut(mouseCat,foreleg), 0);
            var idleCat = Composite(null, mouseCat, MouseHome);
            var looseMouse = Cut(keys[0], PetTheme.Shape("M 114,393 C 133,373 172,372 202,379 Q 230,383 238,396 Q 242,406 222,409 Q 203,414 177,407 L 123,400 Q 113,398 114,393 Z"));
            var equipment = MakeEquipment(keys[0]);
            mouseDesk = Composite(equipment,fixedCat,MouseHome);
            lid = BrandedLid(keys[0], PetTheme.Shape("M 428,180 L 605,165 Q 614,164 612,174 L 565,365 Q 563,374 556,376 L 379,403 Q 366,406 369,394 L 416,197 Q 419,182 428,180 Z"));
            keyboardDesk = Composite(equipment, looseMouse, 43, -3);
            lidWithCup = Composite(lid, cup, 0);
            for (int i=0;i<keys.Length;i++) keys[i]=BlackMatte.Subject(keys[i], BlackMatte.Keys);
            for (int i=0;i<yawns.Length;i++) yawns[i]=BlackMatte.Subject(yawns[i], BlackMatte.Yawn);
            // Keep the glossy white ceramic and the rim where it meets the cat's lips.
            var rim = PetTheme.Shape("M 271,216 Q 299,204 320,205 Q 324,205 325,218 L 312,227 279,232 Z");
            for (int i=0;i<coffee.Length;i++)
            {
                var subject=BlackMatte.Subject(coffee[i], BlackMatte.Coffee);
                coffee[i]=i<2 ? subject : Composite(Cut(coffee[i],rim),subject,0);
            }
            head = Track("head",idleCat,keys[0],keys[1],keys[3],keys[4]);
            leftKey = Track("leftKey",keys[4],keys[5],keys[6]);
            rightKey = Track("rightKey",keys[4],keys[7],keys[8]);
            yawn = Track("yawn",idleCat,yawns[0],yawns[1],yawns[2],yawns[3]);
            // Each selectable exposure owns exactly one mug, including both sides of pickup.
            drink = Track("drink",Composite(idleCat,cup,0),Composite(coffee[0],cup,0),coffee[1],coffee[2],coffee[3]);
            raster.Register(mouseDesk,keyboardDesk,lid,lidWithCup,mouseContact);
            eyes = new PhotoEyelids(mouseCat,266,155,318,152);

        }

        internal void SetDisplayWidth(double pixels) { raster.SetDisplayWidth(pixels); }

        internal void Draw(DrawingContext d, PetPose pose, double reach, double left, double right,
            double movement, double dx, double dy, double press)
        {
            d.PushTransform(Placement);

            bool drinking = pose.Yawn <= .003 && (pose.CupGrip > .002 || pose.CupLift > .002);
            bool atMouse = pose.Yawn <= .003 && !drinking && reach <= .025;
            d.DrawImage(raster.Get(atMouse ? mouseDesk : keyboardDesk),Stage);
            if (atMouse)
            {
                // Wrist and device share the original contact pixels and the very same displacement.
                double x = MouseHome + .75 * dx * movement;
                double y = .32 * dy * movement + .9 * press;
                d.DrawImage(raster.Get(mouseContact),new Rect(x,y,Width,Height));
                if (pose.Eyelids > .02)
                {
                    d.PushTransform(new TranslateTransform(MouseHome,0));
                    eyes.Draw(d,pose.Eyelids);
                    d.Pop();
                }
            }
            else
            {

                if (drinking) DrawTrack(d,drink,.25*pose.CupGrip+.75*pose.CupLift);
                else if (pose.Yawn>.003) DrawTrack(d,yawn,pose.Yawn);
                else if (reach<.94) DrawTrack(d,head,reach/.94);
                else if (left>=right) DrawTrack(d,leftKey,left);
                else DrawTrack(d,rightKey,right);
            }
            d.DrawImage(raster.Get(drinking ? lid : lidWithCup),Stage);

            d.Pop();
        }

        private BlackFrameBlend[] Track(string name, params BitmapSource[] endpoints)
        {
            var atlas = PetCostume.Asset("Between-" + name, 0);
            const int cropWidth = 416;
            const int subdivisions = 4;
            var frames = new BitmapSource[(endpoints.Length - 1) * subdivisions + 1];
            for (int i = 0; i < endpoints.Length - 1; i++)
            {
                frames[i * subdivisions] = endpoints[i];
                for (int step = 1; step < subdivisions; step++)
                {
                    var bounds = new Int32Rect((step - 1) * cropWidth, i * Height, cropWidth, Height);
                    var slice = new CroppedBitmap(atlas, bounds);
                    var visual = new DrawingVisual();
                    using (var context = visual.RenderOpen())
                        context.DrawImage(slice, new Rect(0, 0, cropWidth, Height));
                    var frame = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
                    frame.Render(visual);
                    frame.Freeze();
                    frames[i * subdivisions + step] = frame;
                }
            }
            frames[frames.Length - 1] = endpoints[endpoints.Length - 1];
            raster.Register(frames);
            var track = new BlackFrameBlend[frames.Length-1];
            for(int i=0;i<track.Length;i++) track[i]=new BlackFrameBlend(frames[i],frames[i+1]);
            return track;
        }

        private void DrawTrack(DrawingContext d, BlackFrameBlend[] track, double phase)
        {
            double at = Math.Max(0,Math.Min(1,phase))*track.Length;
            int index = Math.Min(track.Length-1,(int)at);
            track[index].Draw(d,at-index,raster);
        }

        private static BitmapSource Composite(BitmapSource back, BitmapSource front, double offset, double top = 0)
        {
            var v=new DrawingVisual();
            using(var d=v.RenderOpen())
            {
                if(back!=null) d.DrawImage(back,Stage);
                d.DrawImage(front,new Rect(offset,top,Width,Height));
            }
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            b.Render(v);b.Freeze();return b;
        }
        private static BitmapSource BrandedLid(BitmapSource photo, Geometry outline)
        {
            var v=new DrawingVisual();
            using(var d=v.RenderOpen())
            {
                d.PushClip(outline);d.DrawImage(photo,Stage);d.Pop();
                d.PushTransform(new MatrixTransform(.48,-.058,-.157,.57,488-623.5*.48+838.5*.157,277+623.5*.058-838.5*.57));
                d.DrawGeometry(PetTheme.Solid(0x424245),null,DeskEquipment.Badge);d.Pop();
            }
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            b.Render(v);b.Freeze();return b;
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
                var stone=new CroppedBitmap(photo,new Int32Rect(548,386,24,10));
                var texture=new ImageBrush(stone){ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,24,10),TileMode=TileMode.FlipXY};
                d.PushOpacity(.14);d.DrawGeometry(texture,null,table);d.Pop();
                var basePlate=PetTheme.Shape("M 183,371 L 385,337 567,367 374,407 183,386 Z");
                d.DrawGeometry(PetTheme.Solid(0xB9B9B9),null,basePlate);
                // Only the exposed keyboard, front edge and hinge enter the fixed plate.
                var deck=PetTheme.Shape("M 239,380 L 308,365 374,357 558,369 559,381 378,408 237,390 Z");
                d.PushClip(deck);d.DrawImage(photo,Stage);d.Pop();
            }
            var b=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
        }

        // Pixel registrations of the supplied atlas cells, measured against the first keyboard exposure.
        private static BitmapSource[] Read(string name,int columns,int rows,int first,int[] offsets)
        {
            var atlas=PetCostume.Asset(name);
            int width=atlas.PixelWidth/columns, height=atlas.PixelHeight/rows;
            var result=new BitmapSource[offsets.Length/2];
            for(int i=0;i<result.Length;i++)
            {
                int cell=first+i;
                var crop=new CroppedBitmap(atlas,new Int32Rect(cell%columns*width,cell/columns*height,width,height));
                var visual=new DrawingVisual();
                using(var d=visual.RenderOpen())
                    d.DrawImage(crop,new Rect(offsets[2*i],offsets[2*i+1],Width,height*Width/(double)width));
                var aligned=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
                aligned.Render(visual);aligned.Freeze();result[i]=aligned;
            }
            return result;
        }
    }
}
