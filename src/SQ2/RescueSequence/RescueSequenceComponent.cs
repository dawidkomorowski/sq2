using System.Linq;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.PauseMenu;
using SQ2.GamePlay.Player;

namespace SQ2.RescueSequence;

internal sealed class RescueSequenceComponent : BehaviorComponent
{
    private bool _started;

    private CinematicCameraComponent _cinematicCamera = null!;
    private PauseMenuComponent _pauseMenu = null!;
    private PlayerComponent _playerComponent = null!;
    private KeyGateComponent _keyGate = null!;

    public RescueSequenceComponent(Entity entity) : base(entity)
    {
    }

    public override void OnStart()
    {
        _cinematicCamera = Query.GetCinematicCameraComponent(Scene);
        _pauseMenu = Query.GetPauseMenuComponent(Scene);
        _playerComponent = Query.GetPlayerComponent(Scene);
        _keyGate = Scene.RootEntities.Single(e => e.HasComponent<KeyGateComponent>()).GetComponent<KeyGateComponent>();
    }

    public override void OnFixedUpdate()
    {
        if (!_started)
        {
            _cinematicCamera.Show();
            _pauseMenu.Disable();
            _playerComponent.DisableInput();

            _playerComponent.ForceMoveLeft = false;
            _keyGate.Open();

            _started = true;
        }
    }
}

internal sealed class RescueSequenceComponentFactory : ComponentFactory<RescueSequenceComponent>
{
    protected override RescueSequenceComponent CreateComponent(Entity entity) => new(entity);
}