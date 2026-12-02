using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal static class BlackMatte
    {
        private const int W=640, H=427;
        // Maximum contact line below the cat at 40-pixel intervals across the stage.
        // Dark keys beyond this line belong to the stationary keyboard.
        internal static readonly int[] Keys   = {379,379,375,376,378,376,377,375,360,359,345};
        internal static readonly int[] Mouse  = {378,376,376,385,385,384,368,360,358,355,338};
        internal static readonly int[] Yawn   = {391,389,386,399,399,399,389,366,363,362,352};
        internal static readonly int[] Coffee = {379,379,379,378,379,368,358,352,355,355,342};

        internal static BitmapSource Subject(BitmapSource frame,int[] limits)
        {
            var p=new byte[W*H*4];frame.CopyPixels(p,W*4,0);
            var mask=new bool[W*H];
            for(int x=0;x<400;x++)
            {
                int col=x/40;
                double floor=limits[col]+(limits[col+1]-limits[col])*(x%40)/40.0;
                for(int y=0;y<=floor;y++)
                {
                    int k=y*W+x, i=4*k;
                    if(p[i+3]<200 || x>416-.257*Math.Max(0,y-182)) continue;
                    int lo=Math.Min(p[i],Math.Min(p[i+1],p[i+2]));
                    int hi=Math.Max(p[i],Math.Max(p[i+1],p[i+2]));
                    bool below=y>307;
                    // Under the wrists the table is light neutral stone and the fur is dark.
                    // Threshold only the narrow contact zone. Preserve silver beads and eye reflections.
                    bool contact=below && (y>floor-13 || x>275);
                    bool fur=contact ? hi<120 : lo<205;
                    mask[k]=fur;
                }
            }

            KeepBody(mask);
            var clean=new byte[p.Length];
            for(int y=1;y<H-1;y++) for(int x=1;x<W-1;x++)
            {
                int k=y*W+x, i=k*4;
                if(!mask[k]) continue;
                int neighbours=(mask[k-1]?1:0)+(mask[k+1]?1:0)+(mask[k-W]?1:0)+(mask[k+W]?1:0);
                if(neighbours==0) continue;
                int alpha=neighbours>=3?255:neighbours==2?202:120;
                // Recover soft coverage at pale fur tips against the original white studio background.
                // Use adjacent interior fur as the color estimate. Ceramic glints keep their own alpha.
                int donor=i;
                if(neighbours<4 && y<311 && p[i]-p[i+2]<16)
                {
                    int darkest=p[i]+p[i+1]+p[i+2];
                    for(int sy=y-1;sy<=y+1;sy++) for(int sx=x-1;sx<=x+1;sx++)
                    {
                        int n=sy*W+sx, pos=n*4;
                        int light=p[pos]+p[pos+1]+p[pos+2];
                        if(mask[n] && light<darkest){darkest=light;donor=pos;}
                    }
                    int difference=p[i]+p[i+1]+p[i+2]-darkest;
                    if(difference>55) alpha=alpha*(765-darkest-difference)/Math.Max(1,765-darkest);
                    else donor=i;
                }
                bool chest=y>270 && y<335 && x>95 && x<260;
                for(int c=0;c<3;c++)
                {
                    int value=p[donor+c];
                    // Suppress isolated bright impulses in the fur, retaining edges and jewellery.
                    if(chest && value>130 && neighbours==4)
                    {
                        int max=Math.Max(Math.Max(p[i-4+c],p[i+4+c]),Math.Max(p[i-W*4+c],p[i+W*4+c]));
                        if(value-max>48) value=(p[i-4+c]+p[i+4+c]+p[i-W*4+c]+p[i+W*4+c])/4;
                    }
                    clean[i+c]=(byte)((value*alpha+127)/255);
                }
                clean[i+3]=(byte)alpha;
            }
            var b=BitmapSource.Create(W,H,96,96,PixelFormats.Pbgra32,null,clean,W*4);b.Freeze();return b;
        }

        private static void KeepBody(bool[] mask)
        {
            // Every registered exposure contains opaque torso at this point. Eight-connected
            // fine whiskers survive, while detached lid pixels and specks never join the subject.
            var body=new bool[mask.Length];var queue=new int[mask.Length];
            int first=285*W+150, tail=1;
            queue[0]=first;body[first]=true;
            for(int h=0;h<tail;h++)
            {
                int p=queue[h], x=p%W, y=p/W;
                for(int row=Math.Max(0,y-1);row<=Math.Min(H-1,y+1);row++)
                    for(int col=Math.Max(0,x-1);col<=Math.Min(W-1,x+1);col++)
                    {
                        int n=row*W+col;
                        if(mask[n]&&!body[n]){body[n]=true;queue[tail++]=n;}
                    }
            }
            // Restore small enclosed highlights on the face, chest, claws and ceramic.
            // Flood exterior holes separately so the space between ears and headphones stays open.
            Array.Copy(body,mask,mask.Length);
            Array.Clear(body,0,body.Length);tail=0;
            for(int k=0;k<mask.Length;k++) if(!mask[k] && !body[k])
            {
                int count=1;queue[0]=k;body[k]=true;
                for(int h=0;h<count;h++){
                    int p=queue[h],x=p%W;
                    if(x>0) Visit(p-1,mask,body,queue,ref count);
                    if(x<W-1) Visit(p+1,mask,body,queue,ref count);
                    if(p>=W) Visit(p-W,mask,body,queue,ref count);
                    if(p<mask.Length-W) Visit(p+W,mask,body,queue,ref count);
                }
                if(count<=32) for(int i=0;i<count;i++) mask[queue[i]]=true;
            }
        }
        private static void Visit(int p,bool[] mask,bool[] seen,int[] queue,ref int count)
        {
            if(seen[p]||mask[p])return;
            seen[p]=true;queue[count++]=p;
        }
    }
}
