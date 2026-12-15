# HyperTween

HyperTween is a tweening framework for Unity built on Unity ECS. It provides a fluent API for animating Unity objects, as well as ECS-oriented builders for creating and running tweens at scale.

- Animate transforms and UI properties, or extend HyperTween with your own outputs.
- Compose tweens into serial, parallel, and staggered sequences.
- Use easing, callbacks, and optional integrations such as UniTask and R3.
- Inspect recorded tweens with the editor journal visualizers.

## Requirements

- Unity 6000.3.1f1 or later (the package targets Unity 6000.3).
- Unity Entities 1.4.3 and Burst 1.8.26, declared as package dependencies.

## Installation

In Unity's Package Manager, choose **Add package from git URL** and enter:

```text
https://github.com/Breeze-Block-Games/hyper-tween.git
```

If your scripts use assembly definitions, reference `BreezeBlockGames.HyperTween.UnityShared` and the assemblies for the modules you use. For the example below, add `BreezeBlockGames.HyperTween.UnityShared.Modules.Transforms` as well. See the [module documentation](https://docs.breezeblock.games/hyper-tween/latest/docs/modules.html) for details.

## Quick start

Add this component to a GameObject to move it to a local position over one second:

```csharp
using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.Modules.LocalTransforms.API;
using BreezeBlockGames.HyperTween.UnityShared.Modules.Transforms.API;
using UnityEngine;

public class MoveExample : MonoBehaviour
{
    private void Start()
    {
        HyperTweenFactory.CreateTween("MoveExample")
            .WithDuration(1f)
            .WithTransform(transform)
            .WithLocalPositionOutput(new Vector3(1, 2, 3))
            .Play();
    }
}
```

The package includes **Examples** and **Polyrhythm** samples, which can be imported from its Package Manager page.

## Documentation

See the [documentation](https://docs.breezeblock.games/hyper-tween/latest) for basic usage, sequencing, modules, ECS and jobified tween creation, and extending outputs. Report issues or suggest improvements on the [issue tracker](https://github.com/Breeze-Block-Games/hyper-tween/issues).

## License

HyperTween is available under the [MIT License](LICENSE.md).
