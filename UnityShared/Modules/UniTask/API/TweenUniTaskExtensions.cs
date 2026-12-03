using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.Auto.Components;
using BreezeBlockGames.HyperTween.UnityShared.TweenBuilders;
using Cysharp.Threading.Tasks;
using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.API
{
    public static class TweenUniTaskExtensions
    {
        // Call in the same frame as construction for a command-buffer-backed handle.
        // Cancellation settles only after the whole sequence has stopped writing to its targets.
        public static Cysharp.Threading.Tasks.UniTask PlayAsync(this TweenHandle handle, CancellationToken cancellationToken)
        {
            if (handle.IsNull)
                return cancellationToken.IsCancellationRequested
                    ? Cysharp.Threading.Tasks.UniTask.FromCanceled(cancellationToken)
                    : Cysharp.Threading.Tasks.UniTask.CompletedTask;

            var system = handle.World.EntityManager.World.GetExistingSystemManaged<CancellableTweenPlaybackSystem>();
            return system.Play(handle, cancellationToken);
        }

        public static Cysharp.Threading.Tasks.UniTask PlayAsync(this TweenHandle tweenHandle)
        {
            if (tweenHandle.IsNull)
            {
                return Cysharp.Threading.Tasks.UniTask.CompletedTask;
            }
            
            return tweenHandle.GetBuilder().PlayAsync();
        }
        
        public static Cysharp.Threading.Tasks.UniTask PlayAsync<TBuilder>(this TweenHandle<TBuilder> tweenHandle) where TBuilder : unmanaged, ITweenBuilder
        {
            if (tweenHandle.IsNull)
            {
                return Cysharp.Threading.Tasks.UniTask.CompletedTask;
            }
            
            var tcs = new UniTaskCompletionSource();

            tweenHandle
                .Play()
                .TweenBuilder.AddComponentObject(tweenHandle.Entity, new TweenCompleteTaskOnStop()
                {
                    TaskCompletionSource = tcs
                });
            
            return tcs.Task;
        }
    }
}