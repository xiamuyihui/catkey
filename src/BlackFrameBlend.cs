using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    // Match small photographic patches between real poses, then interpolate their travel.
    // Hardware that is already registered never enters the motion search.
    internal sealed class BlackFrameBlend
    {
        private const int W=640,H=427,Stride=W*4,Step=16,Cols=41,Rows=28;
        private readonly byte[] a,b,result;
        private readonly Vector[] flow=new Vector[Cols*Rows];
        private readonly WriteableBitmap image;
        private double previous=-1;
        internal BlackFrameBlend(BitmapSource first,BitmapSource second)
        {
            a=Read(first);b=Read(second);result=(byte[])a.Clone();
            image=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
            for(int gy=0;gy<Rows;gy++)for(int gx=0;gx<Cols;gx++){
                int x=Math.Min(W-1,gx*Step),y=Math.Min(H-1,gy*Step);
                if(x>380||y>409||Equal(x,y))continue;
                int bestX=0,bestY=0;double best=double.MaxValue;
                for(int dy=-40;dy<=40;dy+=4)for(int dx=-32;dx<=32;dx+=4){
                    double score=Score(x,y,dx,dy);
                    if(score<best){best=score;bestX=dx;bestY=dy;}}
                int cx=bestX,cy=bestY;
                for(int dy=cy-3;dy<=cy+3;dy++)for(int dx=cx-3;dx<=cx+3;dx++){
                    double score=Score(x,y,dx,dy);
                    if(score<best){best=score;bestX=dx;bestY=dy;}}
                flow[gy*Cols+gx]=new Vector(bestX,bestY);
            }
        }
        private bool Equal(int x,int y){
            for(int yy=Math.Max(0,y-4);yy<=Math.Min(H-1,y+4);yy+=4)
                for(int xx=Math.Max(0,x-4);xx<=Math.Min(W-1,x+4);xx+=4){
                    int p=yy*Stride+xx*4;for(int c=0;c<4;c++)if(a[p+c]!=b[p+c])return false;}
            return true;
        }
        private double Score(int x,int y,int dx,int dy){
            double score=.15*(dx*dx+dy*dy);
            for(int v=-8;v<=8;v+=4)for(int u=-8;u<=8;u+=4){
                int ax=x+u,ay=y+v,bx=ax+dx,by=ay+dy;
                if(ax<0||ax>=W||ay<0||ay>=H||bx<0||bx>=W||by<0||by>=H){score+=1500;continue;}
                int p=ay*Stride+ax*4,q=by*Stride+bx*4;
                score+=Math.Abs(a[p+3]-b[q+3])*2;
                score+=Math.Abs(a[p]-b[q])+Math.Abs(a[p+1]-b[q+1])+Math.Abs(a[p+2]-b[q+2]);
            }return score;
        }
        internal BitmapSource Frame(double t){
            t=Math.Max(0,Math.Min(1,t));if(previous==t)return image;
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                int p=y*Stride+x*4;
                if(x>380||y>409){Array.Copy(a,p,result,p,4);continue;}
                int gx=x/Step,gy=y/Step;double tx=(x%Step)/(double)Step,ty=(y%Step)/(double)Step;
                Vector v=flow[gy*Cols+gx]*(1-tx)*(1-ty)+flow[gy*Cols+gx+1]*tx*(1-ty)+
                    flow[(gy+1)*Cols+gx]*(1-tx)*ty+flow[(gy+1)*Cols+gx+1]*tx*ty;
                double ax=x-t*v.X,ay=y-t*v.Y,bx=x+(1-t)*v.X,by=y+(1-t)*v.Y;
                double alphaA=Sample(a,ax,ay,3),alphaB=Sample(b,bx,by,3);
                double weight=Math.Abs(alphaA-alphaB)>90 ? (t<.5?0:1) : t;
                for(int c=0;c<4;c++)result[p+c]=(byte)Math.Min(255,Math.Max(0,Math.Round(Sample(a,ax,ay,c)*(1-weight)+Sample(b,bx,by,c)*weight)));
            }
            image.WritePixels(new Int32Rect(0,0,W,H),result,Stride,0);previous=t;return image;
        }
        private static double Sample(byte[] p,double x,double y,int c){
            x=Math.Max(0,Math.Min(W-1.0001,x));y=Math.Max(0,Math.Min(H-1.0001,y));
            int ix=(int)x,iy=(int)y,at=iy*Stride+ix*4+c;double rx=x-ix,ry=y-iy;
            return p[at]*(1-rx)*(1-ry)+p[at+4]*rx*(1-ry)+p[at+Stride]*(1-rx)*ry+p[at+Stride+4]*rx*ry;
        }
        private static byte[] Read(BitmapSource source){
            var converted=new FormatConvertedBitmap(source,PixelFormats.Pbgra32,null,0);
            var p=new byte[Stride*H];converted.CopyPixels(p,Stride,0);return p;
        }
    }
}
