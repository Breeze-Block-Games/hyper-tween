using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Invoke.Components;
using BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems;
using Cysharp.Threading.Tasks;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Components
{
    public class TweenCompleteTask : ITweenInvokeOnStop
    {
        public UniTaskCompletionSource TaskCompletionSource;
        public CancellationToken CancellationToken;
        public bool AwaitPlayback;

        public void Invoke(ref SystemState state, Entity tweenEntity)
        {
            state.World.GetExistingSystemManaged<TweenCompleteTaskBufferSystem>()
                .CompleteTask(tweenEntity, TaskCompletionSource, CancellationToken);
        }
    }
}
