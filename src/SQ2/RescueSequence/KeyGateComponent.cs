using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;

namespace SQ2.RescueSequence;

internal sealed class KeyGateComponent : BehaviorComponent
{
    private Transform2DComponent _transform2DComponent = null!;
    private Vector2 _targetPosition;
    private bool _isOpening;

    public KeyGateComponent(Entity entity) : base(entity)
    {
    }

    public bool IsOpen { get; private set; }

    public void Open()
    {
        _isOpening = true;
    }

    public override void OnStart()
    {
        _transform2DComponent = Entity.GetComponent<Transform2DComponent>();
        _targetPosition = _transform2DComponent.Translation + new Vector2(0, 2 * 18);
    }

    public override void OnFixedUpdate()
    {
        if (IsOpen || !_isOpening)
        {
            return;
        }

        const double openSpeed = 0.1;
        _transform2DComponent.Translation += new Vector2(0, 1) * openSpeed;

        if (_transform2DComponent.Translation.Y >= _targetPosition.Y)
        {
            _transform2DComponent.Translation = _targetPosition;
            IsOpen = true;
        }
    }
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class KeyGateComponentFactory : ComponentFactory<KeyGateComponent>
{
    protected override KeyGateComponent CreateComponent(Entity entity) => new(entity);
}