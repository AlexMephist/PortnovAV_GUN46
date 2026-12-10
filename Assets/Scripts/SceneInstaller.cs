using UnityEngine;
using Zenject;

public class SceneInstaller : MonoInstaller
{
    [SerializeField] private CellPaletteSettings _palette;

    public override void InstallBindings()
    {
        // п. 3 ТЗ: InputActionAsset создаётся один раз на сцену
        var controls = new Controls();

        Container.BindInstance(controls);
        Container.BindInstance(controls.Game);
        Container.BindInstance(_palette);

        Container.Bind<PlayerController>().AsSingle();

        Container.Bind<Battlefield>()
            .FromComponentInHierarchy()
            .AsSingle()
            .NonLazy();

        Container.Bind<MoveCommand>().AsSingle();

        Container.Bind<GameOverChecker>().AsSingle();

        Container.Bind<SelectCommand>().AsSingle();
        Container.Bind<IGameplayCommand>().To<SelectCommand>().FromResolve();
    }
}
