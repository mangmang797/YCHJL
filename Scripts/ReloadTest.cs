using LazyCat.Base;
using LazyCat.Core;

namespace ExampleYCHJL.Scripts
{
    [Obsolete]
    [AutoSerialize]
    public partial class ReloadTest:YScript
    {
        public ReloadTest(NewObjectContext noc) : base(noc)
        {

        }

        [FunCallEP]
        public string Animation
        {
            get => "Reload";

            set
            {
                AnnotatedSprtieAnimationSystem.Instance.ReloadData(true);
            }
        }

        public override void OnUpdate()
        {
           
        }
    }


    [AutoSerialize]
    public partial class TestScript : YScript
    {
        public TestScript(NewObjectContext noc) : base(noc)
        {

        }

        [FunCallEP]
        public string GenMesh
        {
            get => "Reload";

            set
            {
                var time = DateTime.Now.ToString("MMddHHmmss");

                IAssetManager.Instance.SaveAsMeshAsset(EM.CreateShatteredQuad(), $"{CONS.ResDir}/ShatteredQuad_{time}.res");
            }
        }

        public override void OnUpdate()
        {

        }

    }
}
