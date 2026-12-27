using ExampleYCHJL.Systems;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;
using System.Numerics;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class ItemScript : YScript
    {
        public ItemScript(NewObjectContext noc) : base(noc)
        {
        }

        [EP]
        [NeedSerialize]
        public int Item { get; set; }

        [EP]
        [NeedSerialize]
        public int Quantity { get; set; }

        [EP]
        [NeedSerialize]
        public string Group { get; set; } = "Item";

        [EP]
        public int Index { get; set; }


        [EP]
        public bool Useable { get; set; }


        static Vector4 useless_color = Colors.Red;


        Vector4 ori_color;

        static readonly Dictionary<string,int> selected= [];

        public override void OnUpdate()
        {
            if (btn == null)
            {
                btn = Node.GetComponentInTree<UIButton>();
                btn?.OnClick += Select;
            }

            Hint ??= Node.GetAllChildren().FirstOrDefault(t => t.Name == "Hint");
            Hint?.ActiveSelf = IsSelected();

            var item = ItemSystem.Instance.GetItem(new ItemID(Item));

            if (tex_name == null)
            {
                var _tex_name = Node.GetAllChildren().FirstOrDefault(t => t.Name == "Name")?.GetComponentInTree<UIText>();

                if (_tex_name != null)
                {
                    ori_color = _tex_name.Color;
                    tex_name = _tex_name;
                }
            }

            tex_qua ??= Node.GetAllChildren().FirstOrDefault(t => t.Name == "Quantity")?.GetComponentInTree<UIText>();

            tex_qua?.Text = EM.ToCn(Quantity);

            if(tex_name!= null)
            {
                tex_name.Text = item.Name;
                tex_name.Color = Useable ? ori_color : useless_color;
            }

        }

        bool IsSelected()
        {
            if (string.IsNullOrEmpty(Group)) return false;

            if (selected.TryGetValue(Group,out var i))
            {
                return i == Index;
            }

            return false;
        }

        void Select()
        {
            if (string.IsNullOrEmpty(Group)) return;

            if (selected.TryGetValue(Group, out var i))
            {
                if (i == Index)
                {
                    // Publish(new EquipEvent { item=new ItemID(Item) });

                    GameCore.Instance.Equip(GameCore.Instance.ui_opeartion_chara, new ItemID(Item));
                }
            }

            selected[Group] = Index;
        }



        UIText tex_name;

        UIText tex_qua;

        UIButton btn;

        Node Hint;

        [FunCallEP]
        internal string Test
        {
            get => "Test";

            set
            {
                if (!string.IsNullOrEmpty(Group)) selected.TryAdd(Group,0);
                OnUpdate();
            }
        }


        public static int GetSelectedIndex(string group)
        {
            if (!string.IsNullOrEmpty(group) && selected.TryGetValue(group, out var i))
            {
                return i;
            }
            return -1;
        }

        public static void SetSelectedIndex(string group, int index)
        {
            if (!string.IsNullOrEmpty(group))
            {
                selected[group] = index;
            }
        }
    }

}
