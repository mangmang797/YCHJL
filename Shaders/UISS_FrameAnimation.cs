using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
   

    [GLSLGen]
    public partial class UISS_FrameAnimation : UIShaderScript
    {
        [uniform, af, filter(TextureFilter.Linear), wrap(TextureWrap.ClampToEdge)] public sampler2DArray ALBEDO_TEX;

        [ubo] public float FPS;

        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            ivec3 tex_size = textureSize(ALBEDO_TEX,0);

            int current_frame = @int(UI_BASIC.time * FPS);

            int frame_index = current_frame % tex_size.z;

            vec4 color = uint2color(UI_EXDATA[INSTANCE_ID].color);

            FRAG_COLOR = texture(ALBEDO_TEX, vec3(UV, frame_index))* color;
        }

    }


}
