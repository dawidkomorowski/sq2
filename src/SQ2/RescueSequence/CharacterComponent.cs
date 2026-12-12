using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;

namespace SQ2.RescueSequence;

internal sealed class CharacterComponent : BehaviorComponent
{
    public CharacterComponent(Entity entity) : base(entity)
    {
    }
}

internal sealed class CharacterComponentFactory : ComponentFactory<CharacterComponent>
{
    protected override CharacterComponent CreateComponent(Entity entity) => new(entity);
}