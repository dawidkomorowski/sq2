using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;

namespace SQ2.GamePlay.Hints;

internal sealed class InteractiveHintComponent : BehaviorComponent
{
    public InteractiveHintComponent(Entity entity) : base(entity)
    {
    }
}

internal sealed class InteractiveHintComponentFactory : ComponentFactory<InteractiveHintComponent>
{
    protected override InteractiveHintComponent CreateComponent(Entity entity) => new(entity);
}