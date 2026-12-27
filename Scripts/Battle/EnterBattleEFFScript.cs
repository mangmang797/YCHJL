using ExampleYCHJL.Battle;
using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class EnterBattleEFFScript:YScript,
        IEventHandler<StartBattleEvent>
    {
        public EnterBattleEFFScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        [EP]
        [NeedSerialize]
        public float DUR { get; set; } = 10;

        double end;

        MeshRender mr;

        long actve_frame;

        protected override void Init()
        {
            mr = Node.GetComponent<MeshRender>();
        }

        public void Handle(StartBattleEvent e)
        {
            mr.Material.SetPara(nameof(RSS_EnterBattle.COLOR_COPY), GameShared.ColorCopy);
            mr.Material.SetPara(nameof(RSS_EnterBattle.BEGIN_TIME), (float)Time.RenderBegin);

            actve_frame = Time.Frames + 2;

            end = Time.RenderBegin + DUR;

            YHook.Shoot = true;
        }

        public override void OnUpdate()
        {
            bool act = false;

            if (Time.Frames >= actve_frame)
            {
                act = true;
            }

            if (Time.RenderBegin > end)
            {
                act = false;
            }

            Node.ActiveSelf = act;
        }
    }
}
