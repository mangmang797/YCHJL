using LazyCat.Base;
using LazyCat.Core;
using System.Numerics;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class BulletScript : YScript
    {
        public BulletScript(NewObjectContext noc) : base(noc)
        {
        }

        /// <summary>
        /// 目标世界坐标（由 SpawnBullet 赋值）
        /// </summary>
        public Vector3 target_pos;

        /// <summary>
        /// 到达目标后，所有烟火播放完毕再等待多久销毁
        /// </summary>
        [NeedSerialize]
        [EP]
        public float Delay { get; set; } = 0.4f;

        /// <summary>
        /// 飞行速度（单位/秒）
        /// </summary>
        [NeedSerialize]
        [EP]
        public float Speed { get; set; } = 18f;

        /// <summary>
        /// 烟火依次激活的时间间隔
        /// </summary>
        [NeedSerialize]
        [EP]
        public float FireworkInterval { get; set; } = 0.07f;


        MeshRender mr;
        AnnotatedSprtieProxy bullet;
        List<AnnotatedSprtieProxy> fireworks = new();

        List<double> ends= new();

        // 运行时状态
        Vector3 _startPos;
        float _progress;
        bool _reached;
        int _fireworkIndex;
        float _fireworkTimer;
        float _destroyTimer;
        bool _inited;

        protected override void Init()
        {
            var Bullet_node = Node.GetChild("Bullet");

            if(Bullet_node!=null)
            {
                bullet = Bullet_node.GetComponent<AnnotatedSprtieProxy>();
                mr = Bullet_node.GetComponent<MeshRender>();
                {
                    Vector3 dir = target_pos - Node.Position;   // 或者用你现有的速度/方向向量
                                                                // 如果已经有归一化的方向也可以直接用
                    int flipX = 0;
                    int flipY = 0;

                    // 主要向左时翻转（覆盖左、左上、左下）
                    if (dir.X < 0) flipX = 1;
                    if (dir.Y > 0) flipY = 1;

                    mr.SetInstanceData(nameof(RSS_AnnotatedSprtieAnimation.FLIP), new FlipData { x=flipX, y=flipY });
                }
            }

            var fireworksRoot = Node.GetChild("Fireworks");
            if (fireworksRoot != null)
            {
                foreach (var c in fireworksRoot.Children)
                {
                    var f = c.GetComponent<AnnotatedSprtieProxy>();
                    if (f != null)
                    {
                        f.Node.ActiveSelf = false;   // 初始全部隐藏
                        fireworks.Add(f);
                    }
                }
            }

            _startPos = Node.Position;
            _progress = 0f;
            _reached = false;
            _fireworkIndex = 0;
            _fireworkTimer = 0f;
            _destroyTimer = 0f;
            _inited = true;

            // 开始播放弹丸动画
            if (bullet != null)
            {
                bullet.Node.ActiveSelf = true;
                bullet.PlayAnimation(true);
            }
        }

        double GetEndTime(AnnotatedSprtieProxy p)
        {
           var info= p.GetAnimaInfo();

            return Time.RenderBegin + info.frame_count * info.fps;
        }

        public override void OnUpdate()
        {
            if (!_inited) return;

            float dt = (float)Time.RenderDelta;   // 如果引擎是其它写法，改成对应的 deltaTime

            if (!_reached)
            {
                // ---------- 飞行阶段 ----------
                float dist = Vector3.Distance(_startPos, target_pos);
                if (dist < 0.001f)
                {
                    // 几乎重叠，直接到达
                    _progress = 1f;
                }
                else
                {
                    _progress += (Speed * dt) / dist;
                }

                _progress = Math.Clamp(_progress, 0f, 1f);
                Node.Position = Vector3.Lerp(_startPos, target_pos, _progress);

                if (_progress >= 1f)
                {
                    _reached = true;
                    Node.Position = target_pos;

                    // 隐藏弹丸本体
                    if (bullet != null)
                    {
                        bullet.Node.ActiveSelf = false;
                    }

                    // 立即激活第一颗烟火
                    if (fireworks.Count > 0)
                    {
                        ends.Add(GetEndTime(fireworks[0]));
                        Play(fireworks[0]);
                        _fireworkIndex = 1;
                        _fireworkTimer = 0f;
                    }
                }

            }
            else
            {
                for(var i = 0; i < ends.Count; i++)
                {
                    if (Time.RenderBegin >= ends[i])
                    {
                        fireworks[i].Node.ActiveSelf = false;
                    }
                }

                // ---------- 击中烟火阶段 ----------
                if (_fireworkIndex < fireworks.Count)
                {
                    _fireworkTimer += dt;
                    if (_fireworkTimer >= FireworkInterval)
                    {
                        ends.Add(GetEndTime(fireworks[_fireworkIndex]));
                        Play(fireworks[_fireworkIndex]);
                        _fireworkIndex++;
                        _fireworkTimer = 0f;
                    }
                }
                else
                {
                    // 所有烟火已激活，等待 Delay 后销毁
                    _destroyTimer += dt;
                    if (_destroyTimer >= Delay)
                    {
                        Node.Dispose();
                    }
                }
            }
        }

        static void Play(AnnotatedSprtieProxy f)
        {
            if (f == null) return;
            f.Node.ActiveSelf = true;
            f.PlayAnimation(true);
        }
    }
}