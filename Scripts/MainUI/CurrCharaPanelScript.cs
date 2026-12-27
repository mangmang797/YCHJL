using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.MainUI
{

    
    [AutoSerialize]
    public partial class CurrCharaPanelScript : YScript
    {
        public CurrCharaPanelScript(NewObjectContext noc) : base(noc)
        {
            
        }

        UIImage 立绘;

        UIText 名字;

        protected override void Init()
        {
            立绘 = Node.GetChild("立绘")?.GetComponent<UIImage>();
            名字 = Node.GetChild("名字")?.GetComponent<UIText>();
        }

        static readonly Dictionary<CharaCode, (string img_url, string name)> dict = new()
        {
            { CharaCode.Xiahouyi, ("res://Resources/UI/Menu/MenusDir_3-4.res","夏侯仪") }
            ,{ CharaCode.Bingli, ("res://Resources/UI/Menu/MenusDir_3-2.res","冰璃") }
        };

        public override void OnUpdate()
        {
            var c = GameCore.Instance.ui_opeartion_chara;

            if(dict.TryGetValue(c,out var d))
            {
                立绘?.Image = ResourceManager.Instance.Load<Texture2D>(d.img_url);
                名字?.Text= d.name;
            }
        }
    }
}
