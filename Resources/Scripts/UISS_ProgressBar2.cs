using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
    [GLSLGen]
    public partial class UISS_ProgressBar2 : UIShaderScript
    {
        [ColorEP]
        [ssbo, instance] public vec4 BEGIN_COLOR = vec4(0.0f, 0.3f, 0.8f, 1.0f); // 起始色（如蓝色）

        [ColorEP]
        [ssbo, instance] public vec4 MID_COLOR = vec4(0.9f, 0.6f, 0.1f, 1.0f);   // 中间色（如金黄色）

        [ColorEP]
        [ssbo, instance] public vec4 END_COLOR = vec4(0.8f, 0.1f, 0.1f, 1.0f);   // 结束色（如暗红色）

        [RangeEP]
        [ssbo, instance] public float MID_POINT = 0.5f; // 中间颜色所处的位置（默认居中 0.5）

        [RangeEP]
        [ssbo, instance] public float PROGRESS;

        [RangeEP]
        [ubo] public float NOISE_RATE = 0.86f;

        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            // 三色插值：以 MID_POINT 为界分段 mix
            vec4 c;
            if (UV.x < MID_POINT)
            {
                float t = clamp(UV.x / MID_POINT, 0.0f, 1.0f);
                c = mix(BEGIN_COLOR, MID_COLOR, t);
            }
            else
            {
                float t = clamp((UV.x - MID_POINT) / (1.0f - MID_POINT), 0.0f, 1.0f);
                c = mix(MID_COLOR, END_COLOR, t);
            }

            vec2 screen_uv = gl_FragCoord.xy / UI_BASIC.view_size;
            vec2 noise_uv = UV + screen_uv;
            noise_uv.x += UI_BASIC.time;

            float noise = PerlinNoise2D(noise_uv);

            c.rgb *= (1.0f - NOISE_RATE) + (NOISE_RATE * noise);

            // 进度裁剪
            c.a *= (UV.x > PROGRESS ? 0f : 1f);

            FRAG_COLOR = c;
        }
    }
}
