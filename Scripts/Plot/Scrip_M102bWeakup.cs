using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;

namespace ExampleYCHJL.Scripts.Plot
{
  


    [AutoSerialize]
    public partial class Scrip_M102bWeakup : YScript
    {
        public Scrip_M102bWeakup(NewObjectContext noc) : base(noc) { }

        Node PlotRoot;
        Node Xiahouyizhimu;
        Node Xiahouyi1;
        Node Xiahouyi2;
        Camera PlotCamera;
        Node Player;

        [NeedSerialize]
        [ResourceEP(ResourceType.Path)]
        public PathResource Path1 { get; set; }

        [NeedSerialize]
        [ResourceEP(ResourceType.Path)]
        public PathResource Path2 { get; set; }

        private PlotSequence _sequence;

        protected override void Init()
        {
            PlotRoot = Node.Scene.GetNode("剧情");
            Xiahouyizhimu = PlotRoot.GetChild("Xiahouyizhimu");
            Xiahouyi1 = PlotRoot.GetChild("起床");
            Xiahouyi2 = PlotRoot.GetChild("起床2");
            PlotCamera = PlotRoot.GetChild("剧情相机").GetComponent<Camera>();
            Player = Node.Scene.GetNode("Player");

            // 构建顺序剧情队列
            BuildPlotSequence();
        }

        void PlotState(bool v)
        {
            if (!v)
            {
                PlotRoot.ActiveSelf = false;
            }
            else
            {
                Player.ActiveSelf = false;
                PlotRoot.ActiveSelf = true;
                Xiahouyi1.ActiveSelf = true;
                Xiahouyi2.ActiveSelf = false;
                Xiahouyizhimu.ActiveSelf = true;
                PlotCamera.IsMainCamera = true;
            }
        }

        private void BuildPlotSequence()
        {
            _sequence = new PlotSequence();

            _sequence
                // 1. 初始化剧情场景 & 夏侯仪睡着
                .Add(new ActionCmd(() => PlotState(true)))
                .Add(new PlayAnimCmd(Xiahouyi1, "起床", "睡着"))

                // 2. 母亲走路径1到达床边
                .Add(new MovePathCmd(Xiahouyizhimu, Path1))

                // 3. 触发对话 2001，等待说完
                .Add(new DialogueCmd("102001", Node.SceneID, Publish))

                // 4. 夏侯仪播放醒来动画，等待播完
                .Add(new PlayAnimWaitCmd(Xiahouyi1, "起床", "醒过来"))

                // 5. 触发对话 2003，等待说完
                .Add(new DialogueCmd("102003", Node.SceneID, Publish))

                // 6. 母亲走路径2离开，走出后隐藏
                .Add(new MovePathCmd(Xiahouyizhimu, Path2))
                .Add(new SetActiveCmd(Xiahouyizhimu, false))
                .Add(new DialogueCmd("102013", Node.SceneID, Publish))

                // 7. 切换到下床角色节点，播放下床动画并等待
       
                .Add(new SetActiveCmd(Xiahouyi1, false))
                .Add(new SetActiveCmd(Xiahouyi2, true))
                .Add(new PlayAnimWaitCmd(Xiahouyi2, "起床", "下床"))

                // 8. 剧情结束收尾：记录事件、还原玩家控制
                .Add(new ActionCmd(() =>
                {
                    GameCore.Instance.SetPlotEvent(PlotEvent.mp102bWeakup, 1);
                    PlotState(false);
                    Player.ActiveSelf = true;
                    Player.Position = new System.Numerics.Vector3(2.4f, 1.08f, 0.65f);
                    Player.GetComponentInTree<Camera>().IsMainCamera = true;
                }));
        }

        public override void OnUpdate()
        {
            // 如果剧情已完成，保持关闭
            if (GameCore.Instance.GetPlotEvent(PlotEvent.mp102bWeakup) != 0)
            {
                PlotState(false);
                return;
            }

            // 一行驱动整个剧情队列向前推进
            _sequence.Update((float)Time.RenderDelta);
        }

        [FunCallEP]
        public string Test
        {
            get => "Replay";

            set
            {
                GameCore.Instance.SetPlotEvent(PlotEvent.mp102bWeakup, 0);

                BuildPlotSequence();
            }
        }
    }
}