using ExampleYCHJL.Scripts;
using LazyCat.Core;
using LazyCat.Graphic;

namespace ExampleYCHJL
{
    [ActivePipelineHook]
    public class YHook : PipelineHook
    {

        public static bool Shoot = false;

        public override void AfterDrawTransparent(PipelineHookContext context)
        {
            if (GameShared.ColorCopy == null)
            {
                var size = EngineMethods.GetWindowsSize();
                GameShared.ColorCopy = RenderTexture.Create(TextureFormat.Rgba8, (ushort)size.X, (ushort)size.Y);
            }

            if (Shoot)
            {
                Shoot = false;
                Blit(context.view, GameShared.ColorCopy, context.gi);
            }
        }

        public override void AfterSuperResolution(PipelineHookContextSR context)
        {
          
        }

        public override void BeforeDrawCutout(PipelineHookContext context)
        {
           
        }

        public override void BeforeDrawOpaque(PipelineHookContext context)
        {
           
        }

        public override void BeforeDrawTransparent(PipelineHookContext context)
        {
            
        }

        public override void BeforeSuperResolution(PipelineHookContextSR context)
        {
            
        }
    }
}
