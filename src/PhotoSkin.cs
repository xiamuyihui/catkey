using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal static class PhotoSkin
    {
        internal static readonly string[] Names = { "灰白猫", "黑猫 · 黄绿眼" };

        internal static BitmapSource Key(BitmapSource image, int skin, int pose)
        {
            if (skin == 0) return image;
            Point[] rest = { new Point(25,281),new Point(100,295),new Point(160,300),
                new Point(187,298),new Point(217,286),new Point(265,291),new Point(313,284) };
            var contact = PhotoScene.ContactLine(pose == 0 ? rest : PhotoScene.KeyContacts[pose - 1]);
            return Recolor(image, (x,y) => {
                double lid = 330 - .271 * Math.Max(0, y - 146);
                return IdleMotion.Ease((contact[(int)x] - y) / 2) * IdleMotion.Ease((lid - x) / 3);
            }, false, 512, 349);
        }

        internal static BitmapSource Asset(string name, int minAlpha, int fullAlpha, int skin)
        {
            var photo = PetCostume.Asset(name, minAlpha, fullAlpha);
            if (skin == 0) return photo;
            int cw = name == "MouseInbetweens" ? 512 : 768;
            int ch = 512;
            return Recolor(photo, (x,y) => {
                int frame = (int)x / cw + ((int)y / ch) * (photo.PixelWidth / cw);
                x %= cw; y %= ch;
                if (name == "MouseInbetweens")
                {
                    x -= 22; y -= 117;
                    double shift = new double[]{-37,-19,0,13,27,38}[frame];
                    double bottom = 298 - .15 * Math.Max(0,x - 165 - shift);
                    return IdleMotion.Ease((bottom-y)/3);
                }
                // Atlas coordinates for the cat/table boundary. The blue ceramic cup stays blue.
                double table = 430 - .065 * Math.Max(0,x-150);
                double edge = 438 - .15 * Math.Max(0,y-270);
                if (name == "FramesCoffee")
                {
                    // The mug has a pale rim and blue body, so exclude its entire contour.
                    Rect[] cups = {new Rect(127,394,116,91),new Rect(213,314,99,88),
                        new Rect(274,266,98,94),new Rect(300,245,96,96)};
                    Rect cup=cups[frame];
                    if(x>cup.X+15 && x<cup.Right && y>cup.Y && y<cup.Y+13)return 0;
                }
                return IdleMotion.Ease((table-y)/3) * IdleMotion.Ease((edge-x)/4);
            }, name == "FramesYawn", cw, ch);
        }

        private static BitmapSource Recolor(BitmapSource image, Func<double,double,double> mask, bool yawning, int cellWidth, int cellHeight)
        {
            int w=image.PixelWidth,h=image.PixelHeight,stride=w*4;
            var pixels=new byte[stride*h];image.CopyPixels(pixels,stride,0);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int p=y*stride+x*4;if(pixels[p+3]==0)continue;
                double amount=mask(x,y);if(amount<=0)continue;
                double b=pixels[p],g=pixels[p+1],r=pixels[p+2];
                // Preserve mouth, tongue and teeth in the open-yawn photographs.
                double saturation=Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b));
                double localX=x%cellWidth,localY=y%cellHeight;
                if(yawning && localY>185 && r>g*1.30 && r>b*1.30)continue;
                if(b>g*1.1 && b>r*1.15)continue;
                double luma=.2126*r+.7152*g+.0722*b;
                double dark=10 + 55*Math.Pow(luma/255,1.35);
                double blue=dark*1.06,green=dark*1.02,red=dark*.97;
                // Amber irises become the yellow-green seen in the reference cat.
                bool iris = cellWidth==512 ? localX>210 && localX<300 && localY>105 && localY<155
                    : localX>290 && localX<420 && localY>90 && localY<222;
                if(iris && r>g*1.16 && g>b*1.16 && saturation>28 && luma<150)
                { red=luma*.86; green=luma*1.18; blue=luma*.53; }
                for(int c=0;c<3;c++){
                    double value=c==0?blue:c==1?green:red;
                    pixels[p+c]=(byte)Math.Max(0,Math.Min(255,Math.Round(pixels[p+c]+(value-pixels[p+c])*amount)));
                }
            }
            var result=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,stride);
            result.Freeze();return result;
        }
    }
}
