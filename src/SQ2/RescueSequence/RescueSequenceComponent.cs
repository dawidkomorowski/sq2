using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;
using SQ2.GamePlay.Common;

namespace SQ2.RescueSequence;

internal sealed class RescueSequenceComponent : BehaviorComponent
{
    private bool _started;

    public RescueSequenceComponent(Entity entity) : base(entity)
    {
    }

    public override void OnStart()
    {
    }

    public override void OnFixedUpdate()
    {
        if (!_started)
        {
            var cinematicCamera = Query.GetCinematicCameraComponent(Scene);
            cinematicCamera.Show();
            _started = true;
        }
    }
}

internal sealed class RescueSequenceComponentFactory : ComponentFactory<RescueSequenceComponent>
{
    protected override RescueSequenceComponent CreateComponent(Entity entity) => new(entity);
}