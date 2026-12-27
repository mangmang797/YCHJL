using LazyCat.Base;
using LazyCat.Core;

namespace ExampleYCHJL
{
    [AutoSerialize]
    public partial class AnnotatedSprtieProxy : Component
    {
        public AnnotatedSprtieProxy(NewObjectContext noc) : base(noc)
        {

        }

        [EP]
        [NeedSerialize]
        public string AtlasName
        {
            get => _atlasName;
            set
            {
                _atlasName = value;
                PlayAnimation(true);
            }
        }

        private string _atlasName;

        [EP]
        [NeedSerialize]
        public string AnimationName
        {
            get => _animationName;
            set
            {
                _animationName = value;
                PlayAnimation(true);
            }
        }



        private string _animationName;

        public IASA GetAnimaInfo()=> AnnotatedSprtieAnimationSystem.Instance.Get(_atlasName, _animationName);

        public void PlayAnimation(bool froce = false)
        {
            if (string.IsNullOrEmpty(_atlasName) || string.IsNullOrEmpty(_animationName))
                return;

            if (!froce)
            {
                if (Time.RenderBegin < end_time) return;
            }

            // 找不到时会返回 0 号特殊 fallback 动画，Mesh 正常接收并显示显眼品红色
            var anim = AnnotatedSprtieAnimationSystem.Instance.Get(_atlasName, _animationName);
            anim.start_time = (float)Time.RenderBegin;

            end_time = Time.RenderBegin + anim.frame_count / anim.fps;

            var mr = Node?.GetComponent<MeshRender>();
            if (mr == null)
            {
                ILogger.GlobalLogger.Warning("no render");
                return;
            }

            mr.SetInstanceData(nameof(RSS_AnnotatedSprtieAnimation.CURR_ANIMATION), anim);
        }

        double end_time = 0;

        bool reged = false;

        protected override void Reg()
        {
            if (reged) return;
            reged = true;

            PlayAnimation(true);
        }

        [EP]
        public bool IsPlaying
        {
            get => Time.RenderBegin < end_time;
        }

        [FunCallEP]
        public bool Playonce
        {
            get => false;

            set
            {
                //AnnotatedSprtieAnimationSystem.Instance.ReloadData();

                PlayAnimation(false);

            }
        }

    }
}
