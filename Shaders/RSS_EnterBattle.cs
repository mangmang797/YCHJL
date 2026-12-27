using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
    [GLSLGen]
    public partial class RSS_EnterBattle : RenderShaderScript
    {
        [vao(0)] public vec3 _V_VERTEX;
        [vao(1)] public vec2 _V_UV;
        [vao(2)] public vec2 _V_UV2;
        [vao(3)] public vec3 _V_NORMAL;
        [vao(4)] public vec3 _V_TANGENT;
        [vao(5)] public vec4 _V_COLOR;

        [varying] public vec2 UV;
        [varying] public vec3 NORMAL;
        [varying] public vec3 WORLD_POS;

        [uniform] public sampler2D COLOR_COPY;

        // --- 破碎控制参数 ---
        [ubo] public float BEGIN_TIME;         // 遇敌后经过的秒数（从 0 开始递增）
        [ubo] public float DELAY_RANGE = 0.12f;  // 碎片错开启动的最大延迟（推荐 0.12f，0 表示同时碎）
        [ubo] public float BURST_SPEED = 0.5f;  // 向四周爆破炸开的力度（推荐 0.5f）
        [ubo] public float ROT_SPEED = 5f;    // 碎片翻滚自转的速度（推荐 5.0f）
        [ubo] public float GRAVITY = 2.5f;      // 下坠重力加速度（推荐 2.5f）
        [ubo] public float DEPTH_SPREAD = 0.8f; // 前后景深飞出幅度/Z轴散开力度（推荐 0.8f）

        [RangeEP(0.1f,3f)]
        [ubo] public float SPEED = 1; // 前后景深飞出幅度/Z轴散开力度（推荐 0.8f）

        [ubo] public int TEST = 1;

        protected override void vert_main(out vec4 gl_Position)
        {
            UV = _V_UV;
            UV.y = 1.0f - UV.y;

            mat4 m4 = MODEL_MATRIX[gl_InstanceID];

            // 1. 错开每块碎片的启动时间
            float delay = _V_COLOR.x * DELAY_RANGE;

            float t = TEST == 1 ? max(0f, BEGIN_TIME - delay) : max(0f, BASIC.time - BEGIN_TIME - delay);
            t *= SPEED;

            // 2. 转换到世界空间
            vec3 worldVert = (m4 * vec4(_V_VERTEX, 1.0f)).xyz;
            vec3 worldCenter = (m4 * vec4(_V_UV2.x, _V_UV2.y, 0.0f, 1.0f)).xyz;
            vec3 quadCenter = (m4 * vec4(0.0f, 0.0f, 0.0f, 1.0f)).xyz;
            vec3 baseNormal = normalize((m4 * vec4(_V_NORMAL, 0.0f)).xyz);

            // 3. 3D 局部自转（罗德里格斯旋转公式）
            vec3 localPos = worldVert - worldCenter;
            vec3 axis = normalize(vec3(_V_COLOR.y, _V_COLOR.z, _V_COLOR.w) * 2.0f - 1.0f + vec3(0.001f, 0.002f, 0.003f));
            float angle = t * ROT_SPEED * (0.5f + _V_COLOR.x);
            float c = cos(angle);
            float s = sin(angle);

            vec3 rotatedPos = localPos * c + cross(axis, localPos) * s + axis * dot(axis, localPos) * (1.0f - c);
            NORMAL = normalize(baseNormal * c + cross(axis, baseNormal) * s + axis * dot(axis, baseNormal) * (1.0f - c));

            // 4. 计算世界空间下的爆破方向、屏幕下方重力方向、前后景深方向
            vec3 quadUpVec = (m4 * vec4(0.0f, 1.0f, 0.0f, 0.0f)).xyz;
            float scaleRef = length(quadUpVec); // 自动适配物体在世界空间中的大小
            vec3 quadUp = quadUpVec / max(scaleRef, 0.0001f);
            vec3 quadForward = normalize((m4 * vec4(0.0f, 0.0f, 1.0f, 0.0f)).xyz);
            vec3 radialDir = normalize(worldCenter - quadCenter + vec3(0.0001f, 0.0001f, 0.0f));

            // 5. 应用速度与重力
            float burst = BURST_SPEED * (0.5f + _V_COLOR.y) * scaleRef;
            float gravity = GRAVITY * scaleRef;
            float velZ = (_V_COLOR.w - 0.3f) * DEPTH_SPREAD * scaleRef;

            WORLD_POS = worldCenter + rotatedPos
                      + radialDir * (burst * t)
                      + quadForward * (velZ * t)
                      - quadUp * (0.5f * gravity * t * t);

            gl_Position = BASIC.pv_matrix * vec4(WORLD_POS, 1.0f);
        }

        protected override void frag_main(out vec4 _OUT_FRAG_COLOR, out vec4 _OUT_NORMAL, out vec4 _OUT_MOTION, out vec4 _OUT_REACTIVE, out vec4 _OUT_ROUGHNESS)
        {
            // 采样每个顶点各自携带的原始 UV，画面才会跟着碎片走
            _OUT_FRAG_COLOR = texture(COLOR_COPY, UV);

            _OUT_NORMAL = vec4(NORMAL * 0.5f + 0.5f, 1.0f);
            _OUT_MOTION = vec4(0);
            _OUT_REACTIVE = vec4(0);
            _OUT_ROUGHNESS = vec4(0);
        }

        [shaderfunction]
        protected override vec4 FragColor(FragData frag_coord)
        {
            return vec4(0);
        }
    }
}