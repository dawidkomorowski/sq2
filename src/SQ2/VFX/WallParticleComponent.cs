using System;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using SQ2.GamePlay.Common;

namespace SQ2.VFX;

internal sealed class WallParticleComponent : BehaviorComponent, IRespawnable
{
    private Transform2DComponent _transform2DComponent = null!;
    private TimeSpan _lifeTime = TimeSpan.FromSeconds(10);
    private Vector2 _velocity = Vector2.Zero;
    private double _angularVelocity = 0;

    public WallParticleComponent(Entity entity) : base(entity)
    {
    }

    public override void OnStart()
    {
        _transform2DComponent = Entity.GetComponent<Transform2DComponent>();
        _velocity = new Vector2(Random.Shared.NextDouble() * 200 - 100, Random.Shared.NextDouble() * 100 + 50);
        _angularVelocity = (Random.Shared.NextDouble() * 2 - 1) * 10;
    }

    public override void OnUpdate(in TimeStep timeStep)
    {
        _velocity += new Vector2(0, -300) * timeStep.DeltaTimeSeconds; // gravity

        var translation = _transform2DComponent.Translation;
        translation += _velocity * timeStep.DeltaTimeSeconds;
        _transform2DComponent.Translation = translation;

        _transform2DComponent.Rotation += _angularVelocity * timeStep.DeltaTimeSeconds;

        if (_lifeTime < TimeSpan.Zero)
        {
            Entity.RemoveAfterFullFrame();
        }

        _lifeTime -= timeStep.DeltaTime;
    }

    public void Respawn()
    {
        Entity.RemoveAfterFixedTimeStep();
    }
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class WallParticleComponentFactory : ComponentFactory<WallParticleComponent>
{
    protected override WallParticleComponent CreateComponent(Entity entity) => new(entity);
}