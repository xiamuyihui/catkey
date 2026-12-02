using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    // A single photographed shoulder, foreleg, wrist and paw always travel together.
    // Both endpoint images keep their original dimensions. Only rigid translation is applied.
    internal sealed class BlackFrameBlend
    {
        private const int Width=640,Height=427,Stride=Width*4;
        private readonly BitmapSource first,second;
        private readonly byte[] a,b;
        private readonly int shiftX,shiftY;

        internal BlackFrameBlend(BitmapSource first,BitmapSource second)
        {
            this.first=first;this.second=second;
            a=Read(first);b=Read(second);
            int bestX=0,bestY=0;long best=long.MaxValue;
            // One displacement is estimated for the entire subject, with a bounded travel.
            for(int dy=-6;dy<=6;dy++)for(int dx=-6;dx<=6;dx++){
                long error=4*(dx*dx+dy*dy);
                for(int y=35;y<372;y+=7)for(int x=35;x<378;x+=7){
                    int p=(y*Width+x)*4,q=((y+dy)*Width+x+dx)*4;
                    if(a[p+3]<120 || b[q+3]<120)continue;
                    error+=Math.Abs(a[p]-b[q])+Math.Abs(a[p+1]-b[q+1])+Math.Abs(a[p+2]-b[q+2]);
                }
                if(error<best){best=error;bestX=dx;bestY=dy;}
            }
            shiftX=bestX;shiftY=bestY;
        }

        internal void Draw(DrawingContext drawing,double progress)
        {
            double t=Math.Max(0,Math.Min(1,progress));
            bool fromFirst=t<.5;
            // Hardware has its own fixed drawing. WPF translates this complete foreground
            // exposure, preserving the exact photographic proportions through the wrist.
            double x=fromFirst?t*shiftX:-(1-t)*shiftX;
            double y=fromFirst?t*shiftY:-(1-t)*shiftY;
            if(t==0||t==1){x=0;y=0;}
            drawing.PushTransform(new TranslateTransform(x,y));
            drawing.DrawImage(fromFirst?first:second,new Rect(0,0,Width,Height));
            drawing.Pop();
        }

        private static byte[] Read(BitmapSource source)
        {
            var p=new byte[Stride*Height];source.CopyPixels(p,Stride,0);return p;
        }
    }
}
