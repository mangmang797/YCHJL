using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
    public struct BreathingInfo
    {
        /// <summary>
        /// 0 x  1 y  2 scale
        /// </summary>
        [EP]
        public int mode;

        [EP]
        public float speed;

        [RangeEP]
        public float amp;
    }


    [GLSLGen]
    public partial class UISS_Breathing : UIShaderScript
    {
        [SimpleStructEP]
        [ssbo, instance]public BreathingInfo INFO;

        protected override void vert_main(out vec4 gl_Position)
        {
            vec3 v = _V_VERTEX;

            // 计算基于正弦曲线的周期变化值 [-amp, +amp]
            float wave = sin((UI_BASIC.time) * INFO.speed) * INFO.amp;

            if (INFO.mode == 0)
            {
                // 0: X轴呼吸位移
                v.x += wave;
            }
            else if (INFO.mode == 1)
            {
                // 1: Y轴呼吸位移
                v.y += wave;
            }
            else if (INFO.mode == 2)
            {
                vec2 center = vec2(0.5f, 0.5f);

                // 先平移到以中心为原点缩放，再移回原位置
                v.xy = (v.xy - center) * (1.0f + wave) + center;
            }

            UV = _V_UV;

            gl_Position = UI_BASIC.pv_matrix * MODEL_MATRIX[gl_InstanceID] * vec4(v, 1.0f);
        }
    }
}
