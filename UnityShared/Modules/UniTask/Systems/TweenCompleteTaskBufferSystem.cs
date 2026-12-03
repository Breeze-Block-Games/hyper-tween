using System.Collections.Generic;
using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.Auto.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Systems;
using Cysharp.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems
{
    [UpdateInGroup(typeof(TweenStructuralChangeSystemGroup), OrderFirst = true)]
    public partial class TweenCompleteTaskBufferSystem : SystemBase
    {
        private readonly Queue<(Entity Entity, UniTaskCompletionSource Source, CancellationToken Token)> _completions = new();
        private readonly CancellationTokenSource _worldLifetime = new();
        private EntityQuery _awaiters;

        internal CancellationToken WorldLifetime => _worldLifetime.Token;

        protected override void OnCreate()
        {
            _awaiters = GetEntityQuery(ComponentType.ReadOnly<TweenCompleteTaskOnStop>());
        }

        public void CompleteTask(UniTaskCompletionSource source) => CompleteTask(Entity.Null, source, default);

        internal void CompleteTask(Entity entity, UniTaskCompletionSource source, CancellationToken token)
        {
            _completions.Enqueue((entity, source, token));
        }

        protected override void OnUpdate()
        {
            // Read tokens on the main thread after ECB entities have materialized and before play/stop dispatch.
            using var roots = _awaiters.ToEntityArray(Allocator.Temp);
            foreach (var root in roots)
            {
                var completion = EntityManager.GetComponentObject<TweenCompleteTaskOnStop>(root);
                if (!completion.AwaitPlayback || EntityManager.HasComponent<TweenRequestDestroy>(root))
                {
                    continue;
                }
                if (completion.CancellationToken.IsCancellationRequested)
                {
                    EntityManager.AddComponent<TweenRequestCancel>(root);
                }
                if (EntityManager.HasComponent<TweenRequestCancel>(root) && !EntityManager.HasComponent<TweenPlaying>(root))
                {
                    // A discarded, unplayed tween will never emit OnStop.
                    CompleteTask(root, completion.TaskCompletionSource, completion.CancellationToken);
                    EntityManager.RemoveComponent<TweenCompleteTaskOnStop>(root);
                }
            }

            bool jobsDrained = false;
            // Snapshot the count: completing a task can synchronously enqueue another completion.
            for (int remaining = _completions.Count; remaining > 0; remaining--)
            {
                var entry = _completions.Dequeue();
                if (entry.Entity != Entity.Null && EntityManager.Exists(entry.Entity))
                {
                    _completions.Enqueue(entry);
                    continue;
                }
                if (!jobsDrained)
                {
                    EntityManager.CompleteAllTrackedJobs();
                    jobsDrained = true;
                }
                if (entry.Token.IsCancellationRequested)
                {
                    entry.Source.TrySetCanceled(entry.Token);
                }
                else
                {
                    entry.Source.TrySetResult();
                }
            }
        }

        protected override void OnDestroy()
        {
            EntityManager.CompleteAllTrackedJobs();
            _worldLifetime.Cancel();
            _worldLifetime.Dispose();
            _completions.Clear();
        }
    }
}
