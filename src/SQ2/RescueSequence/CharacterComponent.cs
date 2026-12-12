using System;
using System.Collections.Generic;
using Geisha.Engine.Animation.Components;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Physics;
using Geisha.Engine.Physics.Components;
using SQ2.GamePlay.Common;

namespace SQ2.RescueSequence;

internal sealed class CharacterComponent : BehaviorComponent
{
    private KinematicRigidBody2DComponent _kinematicBodyComponent = null!;
    private RectangleColliderComponent _rectangleColliderComponent = null!;
    private SpriteAnimationComponent _spriteAnimationComponent = null!;
    private readonly List<Contact2D> _contacts = new();
    private TimeSpan _jumpTimer = TimeSpan.Zero;

    public CharacterComponent(Entity entity) : base(entity)
    {
    }

    public bool CycleJumping { get; set; } = false;

    public override void OnStart()
    {
        _kinematicBodyComponent = Entity.GetComponent<KinematicRigidBody2DComponent>();
        _rectangleColliderComponent = Entity.GetComponent<RectangleColliderComponent>();
        _spriteAnimationComponent = Entity.Children[0].GetComponent<SpriteAnimationComponent>();
    }

    public override void OnFixedUpdate()
    {
        var contacts = _rectangleColliderComponent.GetContactsAsSpan(_contacts);
        var isOnGround = false;
        foreach (var contact in contacts)
        {
            if (contact.CollisionNormal.Y > 0)
            {
                isOnGround = true;
            }
        }

        Movement.ApplyGravity(_kinematicBodyComponent);

        if (CycleJumping)
        {
            if (isOnGround)
            {
                _jumpTimer += TimeStep.FixedDeltaTime;

                if (_jumpTimer > TimeSpan.FromMilliseconds(400))
                {
                    _kinematicBodyComponent.LinearVelocity = new Vector2(0, 150);
                }
            }
            else
            {
                _jumpTimer = TimeSpan.Zero;
            }
        }

        if (isOnGround)
        {
            _spriteAnimationComponent.Position = 0d;
        }
        else
        {
            _spriteAnimationComponent.Position = 0.5d;
        }
    }
}

internal sealed class CharacterComponentFactory : ComponentFactory<CharacterComponent>
{
    protected override CharacterComponent CreateComponent(Entity entity) => new(entity);
}