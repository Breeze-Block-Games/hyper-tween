using BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Systems;
using Unity.Collections;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Systems
{
    // Unlink successors before the stop events that would otherwise launch them.
    [UpdateInGroup(typeof(TweenStructuralChangeSystemGroup))]
    [UpdateBefore(typeof(ProcessTweenCancelRequestsSystem))]
    internal partial struct StopSequenceChildrenSystem : ISystem
    {
        private EntityQuery _stoppedSequences;
        private EntityQuery _joinLinks;

        public void OnCreate(ref SystemState state)
        {
            // Additional queries are alternatives: explicit cancel/discard, or removal of play from a running root.
            _stoppedSequences = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TweenStopOnJoin>().WithAny<TweenRequestCancel, TweenRequestDestroy>()
                .AddAdditionalQuery().WithAll<TweenStopOnJoin, TweenPlaying>().WithNone<TweenRequestPlaying>()
                .Build(ref state);
            _joinLinks = new EntityQueryBuilder(Allocator.Temp).WithAll<TweenSignalJoinOnStop>().Build(ref state);
            state.RequireForUpdate(_stoppedSequences);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            using var roots = _stoppedSequences.ToEntityArray(Allocator.Temp);
            using var pending = new NativeList<Entity>(roots.Length, Allocator.Temp);
            foreach (var root in roots)
            {
                var join = manager.GetComponentData<TweenStopOnJoin>(root);
                if (join.CurrentSignals < join.RequiredSignals)
                {
                    pending.Add(root);
                }
            }
            if (pending.IsEmpty)
            {
                return;
            }

            // Every live member points back to its immediate sequence. A serial predecessor may
            // already be gone. Build the reverse index only for an interrupted sequence.
            using var members = _joinLinks.ToEntityArray(Allocator.Temp);
            using var children = new NativeParallelMultiHashMap<Entity, Entity>(members.Length, Allocator.Temp);
            foreach (var member in members)
            {
                children.Add(manager.GetComponentData<TweenSignalJoinOnStop>(member).Target, member);
            }

            while (!pending.IsEmpty)
            {
                var index = pending.Length - 1;
                var parent = pending[index];
                pending.RemoveAt(index);
                foreach (var child in children.GetValuesForKey(parent))
                {
                    if (!manager.HasComponent<TweenSignalJoinOnStop>(child))
                    {
                        continue;
                    }
                    manager.RemoveComponent<TweenSignalJoinOnStop>(child);
                    manager.RemoveComponent<TweenPlayOnStop>(child);
                    manager.AddComponent<TweenRequestCancel>(child);
                    if (manager.HasComponent<TweenStopOnJoin>(child))
                    {
                        pending.Add(child);
                    }
                }
            }
        }
    }
}
