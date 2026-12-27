using ExampleYCHJL.Compontents;
using ExampleYCHJL.Scripts;
using LazyCat.Core;
using LazyCat.Core.GlobalSystem;
using LazyCat.Core.Physics;
using System.Numerics;

namespace ExampleYCHJL.Systems
{
    [ManagedSystem]
    internal class InteractiveSystem : YSceneSystem
    {
        public InteractiveSystem(SceneBase scene) : base(scene)
        {

        }


        static Material mouse_mat;

        const string MOUSE = @"res://Resources/UI/Mouse/MatMouseCursor.res";

        Camera camera;

        bool ini = false;

        void Init()
        {
            if (ini) return;

            ini = true;

            camera= Scene.GetNode("MainCamera")?.GetComponent<Camera>();

            mouse_mat= ResourceManager.Instance.Load<Material>(MOUSE);
        }

        const float MAX_DIS = 3f;

        public override void Update()
        {
            if (GameShared.UI)
            {
                EM.UpdateMouserCursor(mouse_mat, nameof(InterMouseCursor.指向));
                return;
            }

            Init();

            if (camera == null) return;

            Interactive inter = GetInteractive(camera, InteractionType.鼠标);   

            if (inter == null)
            {
                EM.UpdateMouserCursor(mouse_mat, nameof(InterMouseCursor.指向));

                return;
            }

            bool in_ranger = Vector3.Distance(inter.Node.Position, GameShared.PlayerPositon) <= MAX_DIS;

            if (!in_ranger)
            {
                var cursor = inter.MouseCursor switch
                {
                    InterMouseCursor.对话 => InterMouseCursor.无法对话,
                    _ => InterMouseCursor.无法拾取,
                };

                EM.UpdateMouserCursor(mouse_mat, Enum.GetName(cursor));
            }
            else
            {
                EM.UpdateMouserCursor(mouse_mat, Enum.GetName(inter.MouseCursor));
            }

            if (in_ranger && Input.GetMouseBtn(MouseButton.Left).keydown)
            {
                Publish(new GameEvent(inter));
            }
        }

        readonly List<RaycastHit> hits = [];

        Interactive GetInteractive(Camera camera, InteractionType type)
        {
            var ray = camera.GetRayFromMouse();

            Scene.RaycastAll(ray.Origin, ray.Direction, float.MaxValue, hits);

            hits.Sort((a, b) => Math.Sign(a.Distance - b.Distance));

            foreach (var hit in hits)
            {
                var inter = hit.Collider.Node.GetComponent<Interactive>();

                if (inter == null) continue;

                if (inter.IType != type) continue;

                if (inter.Limit == PlotEvent.Unknown || GameCore.Instance.GetPlotEvent(inter.Limit) == inter.LimitPlotValue)
                    return inter;
            }

            return null;
        }

    }
}
