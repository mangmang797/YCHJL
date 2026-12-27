using ExampleYCHJL.Shaders;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Scripts
{
    [AutoSerialize]
    public partial class MouseCursorTest : YScript
    {
        public MouseCursorTest(NewObjectContext noc) : base(noc)
        {

        }

        public override void OnUpdate()
        {
           
        }
 
        [EP]
        [NeedSerialize]
        public string Animtation
        {
            get => _Animtation;

            set
            {
                _Animtation = value;

                EM.UpdateMouserCursor(Mat, _Animtation);
            }
        }

        string _Animtation = "指向";


        [ResourceEP(ResourceType.Material)]
        [NeedSerialize]
        public Material Mat
        {
            get;

            set;
        }


        protected override void OnAfterLoad()
        {
            EM.UpdateMouserCursor(Mat, _Animtation);
        }


    }
}
