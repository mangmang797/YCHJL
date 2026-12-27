using ExampleYCHJL.Battle;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class BattleSettlementPanelScript : YScript
        ,IEventHandler<BattleEndEvent>
        ,IEventHandler<StartBattleEvent>
    {
        public BattleSettlementPanelScript(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        UIText Exp;

        UIText Money;

        protected override void Init()
        {
            Exp = Node.GetChild("Exp").GetComponentInTree<UIText>();

            Money= Node.GetChild("Money").GetComponentInTree<UIText>();
        }

        public override void OnUpdate()
        {
            
        }

        void IEventHandler<BattleEndEvent>.Handle(BattleEndEvent e)
        {
            const string exp_f = "获得经验值 <color=red>{0}</color>";

            const string money_f = "获得金钱 <color=red>{0}</color> 两";

            Exp.Text = string.Format(exp_f, e.exp);

            Money.Text = string.Format(money_f, e.money);

            Node.ActiveSelf = true;
        }

        public void Handle(StartBattleEvent e)
        {
            Node.ActiveSelf = false;
        }
    }
}
