using System;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Physics.Components;
using Geisha.Engine.Rendering.Components;
using SQ2.GamePlay.Common;

namespace SQ2.GamePlay.Hints;

internal sealed class InteractiveHintComponent : BehaviorComponent
{
    private RectangleColliderComponent _playerCollider = null!;
    private RectangleRendererComponent _backgroundRenderer = null!;
    private TextRendererComponent _textRenderer = null!;
    private Color _backgroundColor;
    private Color _textColor;
    private double _currentOpacity;
    private double _targetOpacity;

    public InteractiveHintComponent(Entity entity) : base(entity)
    {
    }

    public AABB2D TriggerArea { get; set; }

    public override void OnStart()
    {
        _playerCollider = Query.GetPlayerColliderComponent(Scene);
        _backgroundRenderer = Entity.Children[0].GetComponent<RectangleRendererComponent>();
        _textRenderer = Entity.Children[1].GetComponent<TextRendererComponent>();
        _backgroundColor = _backgroundRenderer.Color;
        _textColor = _textRenderer.Color;
    }

    public override void OnUpdate(in TimeStep timeStep)
    {
        _targetOpacity = _playerCollider.Overlaps(TriggerArea) ? 1d : 0d;

        const double animationSpeed = 2d;
        var opacityDiff = _targetOpacity - _currentOpacity;
        var opacityDelta = Math.Sign(opacityDiff) * animationSpeed * timeStep.DeltaTimeSeconds;

        if (Math.Abs(_targetOpacity - _currentOpacity) < Math.Abs(opacityDelta))
        {
            _currentOpacity = _targetOpacity;
        }
        else
        {
            _currentOpacity += opacityDelta;
        }

        SetOpacity(_currentOpacity);
    }

    private void SetOpacity(double opacity)
    {
        _backgroundRenderer.Color = Color.FromArgb(
            opacity * _backgroundColor.DoubleA,
            _backgroundColor.DoubleR,
            _backgroundColor.DoubleG,
            _backgroundColor.DoubleB
        );

        _textRenderer.Color = Color.FromArgb(
            opacity * _textColor.DoubleA,
            _textColor.DoubleR,
            _textColor.DoubleG,
            _textColor.DoubleB
        );
    }
}

internal sealed class InteractiveHintComponentFactory : ComponentFactory<InteractiveHintComponent>
{
    protected override InteractiveHintComponent CreateComponent(Entity entity) => new(entity);
}