using System;
using System.Collections.Generic;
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
    private List<SpriteRendererComponent> _inputPromptRenderers = new();
    private Color _backgroundColor;
    private Color _textColor;
    private double _currentOpacity;
    private double _targetOpacity;

    public InteractiveHintComponent(Entity entity) : base(entity)
    {
    }

    public RectangleRendererComponent? BackgroundRenderer { get; set; }
    public TextRendererComponent? TextRenderer { get; set; }
    public Entity? InputPromptEntity { get; set; }
    public AABB2D TriggerArea { get; set; }

    public override void OnStart()
    {
        if (BackgroundRenderer is null) return;
        if (TextRenderer is null) return;

        _playerCollider = Query.GetPlayerColliderComponent(Scene);
        _backgroundColor = BackgroundRenderer.Color;
        _textColor = TextRenderer.Color;

        if (InputPromptEntity is not null)
        {
            foreach (var entity in InputPromptEntity.GetChildrenRecursivelyIncludingRoot())
            {
                if (entity.HasComponent<SpriteRendererComponent>())
                {
                    _inputPromptRenderers.Add(entity.GetComponent<SpriteRendererComponent>());
                }
            }
        }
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
        if (BackgroundRenderer is null) return;
        if (TextRenderer is null) return;

        BackgroundRenderer.Color = Color.FromArgb(
            opacity * _backgroundColor.DoubleA,
            _backgroundColor.DoubleR,
            _backgroundColor.DoubleG,
            _backgroundColor.DoubleB
        );

        TextRenderer.Color = Color.FromArgb(
            opacity * _textColor.DoubleA,
            _textColor.DoubleR,
            _textColor.DoubleG,
            _textColor.DoubleB
        );

        foreach (var spriteRenderer in _inputPromptRenderers)
        {
            spriteRenderer.Opacity = opacity;
        }
    }
}

internal sealed class InteractiveHintComponentFactory : ComponentFactory<InteractiveHintComponent>
{
    protected override InteractiveHintComponent CreateComponent(Entity entity) => new(entity);
}