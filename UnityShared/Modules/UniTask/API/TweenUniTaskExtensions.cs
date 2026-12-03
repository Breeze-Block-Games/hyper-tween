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
        /// <summary>Plays a tween and completes cancellation after its sequence stops writing to its targets.</summary>
        /// <remarks>
        /// Stopping runs the normal stop callbacks of active tweens and discards unplayed successors.
        /// The returned task settles after the owned playback has stopped writing to its targets.
        /// This overload submits playback through the tween world's default structural command buffer.
        /// Use a live entity created by an EntityManager factory, or build a deferred handle with the
        /// default world factory or TweenCollection factory and call this method before that buffer plays back.
        /// A deferred entity ID belongs to its creating buffer, so handles created by a separate custom
        /// command buffer are unsupported by this overload, even within the same frame.
        /// </remarks>
        public static Cysharp.Threading.Tasks.UniTask PlayAsync(this TweenHandle handle, CancellationToken cancellationToken)
        {
            if (handle.IsNull)
                return cancellationToken.IsCancellationRequested
                    ? Cysharp.Threading.Tasks.UniTask.FromCanceled(cancellationToken)
                    : Cysharp.Threading.Tasks.UniTask.CompletedTask;

            var system = handle.World.EntityManager.World.GetExistingSystemManaged<AwaitableTweenPlaybackSystem>();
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