using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.Auto.Components;
using BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems;
using BreezeBlockGames.HyperTween.UnityShared.TweenBuilders;
using Cysharp.Threading.Tasks;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.API
{
    public static class TweenUniTaskExtensions
    {
        public static Cysharp.Threading.Tasks.UniTask PlayAsync(this TweenHandle handle) => handle.PlayAsync(default);

        /// <summary>Plays in the world's current structural command buffer. Submit a deferred handle
        /// through its creating buffer before playback, or use a resolved handle.</summary>
        public static Cysharp.Threading.Tasks.UniTask PlayAsync(this TweenHandle handle, CancellationToken cancellationToken)
        {
            if (handle.IsNull)
            {
                return cancellationToken.IsCancellationRequested
                    ? Cysharp.Threading.Tasks.UniTask.FromCanceled(cancellationToken)
                    : Cysharp.Threading.Tasks.UniTask.CompletedTask;
            }
            return handle.GetBuilder().PlayAsync(cancellationToken);
        }

        public static Cysharp.Threading.Tasks.UniTask PlayAsync<TBuilder>(this TweenHandle<TBuilder> handle)
            where TBuilder : unmanaged, ITweenBuilder => handle.PlayAsync(default);

        public static Cysharp.Threading.Tasks.UniTask PlayAsync<TBuilder>(this TweenHandle<TBuilder> handle, CancellationToken cancellationToken)
            where TBuilder : unmanaged, ITweenBuilder
        {
            if (handle.IsNull)
            {
                return cancellationToken.IsCancellationRequested
                    ? Cysharp.Threading.Tasks.UniTask.FromCanceled(cancellationToken)
                    : Cysharp.Threading.Tasks.UniTask.CompletedTask;
            }

            var source = new UniTaskCompletionSource();
            var system = handle.TweenBuilder.WorldUnmanaged.EntityManager.World.GetExistingSystemManaged<TweenCompleteTaskBufferSystem>();
            handle.Play().TweenBuilder.AddComponentObject(handle.Entity, new TweenCompleteTaskOnStop
            {
                TaskCompletionSource = source,
                CancellationToken = cancellationToken,
                AwaitPlayback = true
            });
            return source.Task.AttachExternalCancellation(system.WorldLifetime);
        }
    }
}
