using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class BlackRasterCache
    {
        private readonly Dictionary<BitmapSource,BitmapSource[]> levels =
            new Dictionary<BitmapSource,BitmapSource[]>();
        private int level;

        internal void Register(params BitmapSource[] frames)
        {
            foreach(var source in frames)
            {
                if(levels.ContainsKey(source)) continue;
                levels.Add(source,new[]{source,Downsample(source,320,214),Downsample(source,160,107)});
            }
        }

        // Filter the fur once at load time; on small windows each refresh samples fewer texels.
        // Mapping back to the full stage also retains subpixel cursor motion at all three scales.
        internal void SetDisplayWidth(double pixels)
        {
            level=pixels<=160 ? 2 : pixels<=320 ? 1 : 0;
        }

        internal BitmapSource Get(BitmapSource source) { return levels[source][level]; }

        private static BitmapSource Downsample(BitmapSource source,int width,int height)
        {
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var d=visual.RenderOpen()) d.DrawImage(source,new Rect(0,0,width,height));
            var frame=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            frame.Render(visual);
            frame.Freeze();
            return frame;
        }
    }
}
