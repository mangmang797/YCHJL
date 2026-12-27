using ExampleYCHJL.Battle;
using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class BattleCompassScript : YScript
    {
        public BattleCompassScript(NewObjectContext noc) : base(noc)
        {
            
        }

        Material mat;

        protected override void Init()
        {
            mat = Node.GetComponentInTree<UIImage>().Material;
        }

        [EP]
        [NeedSerialize]
        public float FPS { get; set; } = 8;

        public override void OnUpdate()
        {
            float fps = FPS * (BattleManager.Instance.LoopState.Phase == LoopPhase.AtbCharging ? 1 : 0);
            mat.SetPara(nameof(UISS_FrameAnimation.FPS), fps);
        }

    }
}
