using ExampleYCHJL.Battle;
using ExampleYCHJL.Shaders;
using LazyCat.Core;
using LazyCat.Graphic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace ExampleYCHJL
{


    public class EM
    {
        public static MeshData CreateShatteredQuad(int cols = 32, int rows = 18, float jitter = 0.7f, int seed = 42)
        {
            var rng = new Random(seed);
            jitter = Math.Clamp(jitter, 0f, 0.85f);

            float stepX = 1.0f / cols;
            float stepY = 1.0f / rows;

            // 1. 生成抖动网格控制点
            Vector2[,] grid = new Vector2[cols + 1, rows + 1];
            for (int y = 0; y <= rows; y++)
            {
                for (int x = 0; x <= cols; x++)
                {
                    float px = -0.5f + x * stepX;
                    float py = -0.5f + y * stepY;

                    if (x > 0 && x < cols)
                        px += ((float)rng.NextDouble() - 0.5f) * stepX * jitter;
                    if (y > 0 && y < rows)
                        py += ((float)rng.NextDouble() - 0.5f) * stepY * jitter;

                    grid[x, y] = new Vector2(px, py);
                }
            }

            int triCount = cols * rows * 2;
            Vector3[] vs = new Vector3[triCount * 3];
            int[] inds = new int[triCount * 3];
            MeshDataBlock[] exData = new MeshDataBlock[triCount * 3];

            int vIdx = 0;

            void AddTriangle(Vector2 a, Vector2 b, Vector2 c)
            {
                // 计算精确重心 & 该碎片的 4 个随机种子
                Vector2 center = (a + b + c) / 3f;
                Vector4 randData = new Vector4(
                    (float)rng.NextDouble(),
                    (float)rng.NextDouble(),
                    (float)rng.NextDouble(),
                    (float)rng.NextDouble()
                );

                Vector2[] pts = [a, b, c];
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = pts[i];
                    vs[vIdx + i] = new Vector3(p.X, p.Y, 0);
                    exData[vIdx + i] = new MeshDataBlock
                    {
                        uv = new Vector2(p.X + 0.5f, p.Y + 0.5f),
                        uv2 = center,
                        color = randData
                    };
                    inds[vIdx + i] = vIdx + i;
                }

                vIdx += 3;
            }

            // 2. 拆分三角形
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    Vector2 p00 = grid[x, y];
                    Vector2 p10 = grid[x + 1, y];
                    Vector2 p11 = grid[x + 1, y + 1];
                    Vector2 p01 = grid[x, y + 1];

                    if (rng.Next(2) == 0)
                    {
                        AddTriangle(p00, p10, p11);
                        AddTriangle(p00, p11, p01);
                    }
                    else
                    {
                        AddTriangle(p00, p10, p01);
                        AddTriangle(p10, p11, p01);
                    }
                }
            }

            // 3. 填充 MeshData（GenNormal/GenTangent 只会写 normal 和 tangent，不影响 uv2 和 color）
            MeshData md = new MeshData(true);
            md.vertex = [.. vs];
            md.index = [.. inds];
            md.ex_data = [.. exData];

            md.GenNormal();
            md.GenTangent();

            return md; 
        }


        /// <summary>
        /// 尝试解析，失败时返回 false，不抛异常
        /// </summary>
        public static bool TryParse(string text, out Vector3 result)
        {
            result = Vector3.Zero;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string[] parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length < 3)
                return false;

            if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
                !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                return false;
            }

            result = new Vector3(x, y, z);
            return true;
        }

        public static void UpdateMouserCursor(Material Mat, string Animtation)
        {
            var anim = AnnotatedSprtieAnimationSystem.Instance.Get("鼠标", Animtation);
            anim.start_time = (float)Time.RenderBegin;
            Mat?.SetPara(nameof(UISS_AnnotatedSprtieAnimation.CURR_ANIMATION), anim);
        }


        public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta)
        {
            Vector3 toVector = target - current;
            float dist = toVector.Length();

            if (dist <= maxDistanceDelta || dist < 0.0001f)
                return target;

            return current + (toVector / dist) * maxDistanceDelta;
        }

        public static string GetBattleAnimationName(string code, UnitBattleAnimationState state)
        {
            return $"{code}_{state}";
        }

        public static string GetBattleAnimationAtlas(string code)
        {
            return $"Battle_{code}";
        }

        public static string GetBattleAnimationMatUrl(string code)
        {
            return $"{CONS.ResDir}/Atlas/Mat_Battle_{code}.res";
        }


        public static string GetBattleAnimationName(CharaCode code, UnitBattleAnimationState state)
        {
            return $"{code}_{state}";
        }

        public static string GetBattleAnimationAtlas(CharaCode code)
        {
            return $"Battle_{code}";
        }


        public static string ToCn(float value)
        {
            int num = (int)Math.Floor(value);

            if (num == 0) return "零";
            if (num < 0) return "负" + ToCn(-num);

            string[] digits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
            string[] units = { "", "十", "百", "千", "万" };

            string str = num.ToString();
            int len = str.Length;
            var sb = new StringBuilder();
            bool isZero = false;

            for (int i = 0; i < len; i++)
            {
                int n = str[i] - '0';
                int unitIndex = len - 1 - i;

                if (n != 0)
                {
                    if (isZero)
                    {
                        sb.Append("零");
                        isZero = false;
                    }
                    // 如果是 10~19，首位为 "十" 而不是 "一十"
                    if (unitIndex == 1 && n == 1 && sb.Length == 0)
                    {
                        sb.Append("十");
                    }
                    else
                    {
                        sb.Append(digits[n]);
                        sb.Append(units[unitIndex]);
                    }
                }
                else
                {
                    isZero = true;
                }
            }

            return sb.ToString();
        }

    }
}
