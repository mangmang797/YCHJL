using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
    [GLSLGen]
    public partial class UISS_ProgressBar:UIShaderScript
    {
        [ColorEP]
        [ssbo, instance] public vec4 BEGIN_COLOR = vec4(0.5f);

        [ColorEP]
        [ssbo, instance] public vec4 END_COLOR = vec4(1);

        [RangeEP]
        [ssbo, instance] public float PROGRESS;

        [RangeEP]
        [ubo] public float NOISE_RATE = 0.86f;



        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            vec4 c = mix(BEGIN_COLOR, END_COLOR, UV.x);

            vec2 screen_uv = gl_FragCoord.xy / UI_BASIC.view_size;

            vec2 noise_uv = UV + screen_uv;

            noise_uv.x += UI_BASIC.time;

            float noise = PerlinNoise2D(noise_uv);

            // c.a *= (1.0f- NOISE_RATE) + (NOISE_RATE * noise);
            c.rgb *= (1.0f - NOISE_RATE) + (NOISE_RATE * noise);

            c.a *= (UV.x > PROGRESS ? 0f : 1f);

            FRAG_COLOR = c;
        }

    }

}
