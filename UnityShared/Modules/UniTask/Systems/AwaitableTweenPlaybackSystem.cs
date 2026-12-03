using System;
using System.Collections.Generic;
using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Systems;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Update.Components;
using Cysharp.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems
{
    internal struct TweenPlaybackRequest : IComponentData
    {
        public int Id;
    }

    // Process requests between structural iterations, before play/stop triggers are dispatched.
    [UpdateInGroup(typeof(TweenStructuralChangeSystemGroup), OrderFirst = true)]
    public partial class AwaitableTweenPlaybackSystem : SystemBase
    {
        private sealed class Playback
        {
            public readonly CancellationToken Token;
            public readonly UniTaskCompletionSource Completion = new();
            public readonly List<Entity> Members = new();
            public bool Stopping;

            public Playback(CancellationToken token)
            {
                Token = token;
            }
        }

        private readonly Dictionary<int, Playback> _playbacks = new();
        private readonly List<int> _finished = new();
        private EntityQuery _requests;
        private int _nextId;
        private bool _closing;

        protected override void OnCreate()
        {
            _requests = GetEntityQuery(ComponentType.ReadOnly<TweenPlaybackRequest>());
        }

        internal Cysharp.Threading.Tasks.UniTask Play(TweenHandle handle, CancellationToken token)
        {
            if (_closing) throw new ObjectDisposedException(nameof(AwaitableTweenPlaybackSystem));
            var playback = new Playback(token);
            var id = ++_nextId;
            // The creating command buffer remaps deferred entity IDs, including all sequence edges.
            var builder = handle.GetBuilder();
            builder.TweenBuilder.AddComponent(builder.Entity, new TweenPlaybackRequest { Id = id });
            _playbacks.Add(id, playback);
            return playback.Completion.Task;
        }

        protected override void OnUpdate()
        {
            if (_playbacks.Count == 0) return;

            using (var roots = _requests.ToEntityArray(Allocator.Temp))
            {
                foreach (var root in roots)
                {
                    var id = EntityManager.GetComponentData<TweenPlaybackRequest>(root).Id;
                    EntityManager.RemoveComponent<TweenPlaybackRequest>(root);
                    StartPlayback(root, _playbacks[id]);
                }
            }

            foreach (var entry in _playbacks)
            {
                var playback = entry.Value;
                if (playback.Members.Count == 0) continue; // Creation has not played back yet.
                if (!playback.Stopping && playback.Token.IsCancellationRequested)
                    StopPlayback(playback);

                if (!playback.Members.Exists(EntityManager.Exists))
                    _finished.Add(entry.Key);
            }

            if (_finished.Count == 0) return;
            // A continuation can immediately re-lease the same Transform or CanvasGroup.
            EntityManager.CompleteAllTrackedJobs();
            foreach (var id in _finished)
            {
                var playback = _playbacks[id];
                _playbacks.Remove(id);
                if (playback.Token.IsCancellationRequested)
                    playback.Completion.TrySetCanceled(playback.Token);
                else
                    playback.Completion.TrySetResult();
            }
            _finished.Clear();
        }

        private void StartPlayback(Entity root, Playback playback)
        {
            // Capture the existing forward links before play. Earlier serial steps and their links
            // are destroyed as they finish. Join signals point back to a parent.
            var seen = new HashSet<Entity>();
            void Include(Entity entity)
            {
                if (seen.Add(entity)) playback.Members.Add(entity);
            }

            Include(root);
            for (var index = 0; index < playback.Members.Count; ++index)
            {
                var entity = playback.Members[index];
                if (EntityManager.HasComponent<TweenPlayOnPlay>(entity))
                    Include(EntityManager.GetComponentData<TweenPlayOnPlay>(entity).Target);
                if (EntityManager.HasComponent<TweenPlayOnStop>(entity))
                    Include(EntityManager.GetComponentData<TweenPlayOnStop>(entity).Target);
                if (EntityManager.HasBuffer<TweenForkOnPlay>(entity))
                    foreach (var fork in EntityManager.GetBuffer<TweenForkOnPlay>(entity, true))
                        Include(fork.Target);
            }

            if (!playback.Token.IsCancellationRequested)
                EntityManager.AddComponent<TweenRequestPlaying>(root);
        }

        private void StopPlayback(Playback playback)
        {
            playback.Stopping = true;
            foreach (var entity in playback.Members)
            {
                // A finished child can have already entered transform cleanup or disappeared.
                if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<TweenDurationOverflow>(entity))
                    continue;

                // Disconnect sequence advancement before the ordinary stop events are dispatched.
                EntityManager.RemoveComponent<TweenPlayOnStop>(entity);
                EntityManager.RemoveComponent<TweenSignalJoinOnStop>(entity);
                EntityManager.RemoveComponent<TweenRequestPlaying>(entity);
                EntityManager.RemoveComponent<TweenForceOutput>(entity);
                if (!EntityManager.HasComponent<TweenPlaying>(entity))
                    EntityManager.AddComponent<TweenRequestDestroy>(entity);
                // Active leaves take the normal stop path so conflict and Transform registrations retire.
            }
        }

        protected override void OnDestroy()
        {
            _closing = true;
            EntityManager.CompleteAllTrackedJobs();
            foreach (var playback in _playbacks.Values)
                playback.Completion.TrySetCanceled();
            _playbacks.Clear();
        }
    }
}
