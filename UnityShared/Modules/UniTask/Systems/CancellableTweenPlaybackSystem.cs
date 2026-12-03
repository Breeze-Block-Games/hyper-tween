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
    public partial class CancellableTweenPlaybackSystem : SystemBase
    {
        private sealed class Playback
        {
            public readonly TweenPlaybackCancellation Cancellation;
            public readonly UniTaskCompletionSource Completion = new();
            public readonly List<Entity> Members = new();
            public bool Stopping;

            public Playback(CancellationToken token)
            {
                Cancellation = new TweenPlaybackCancellation { Token = token };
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
            if (_closing) throw new ObjectDisposedException(nameof(CancellableTweenPlaybackSystem));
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
                if (!playback.Stopping && playback.Cancellation.Token.IsCancellationRequested)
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
                if (playback.Cancellation.Token.IsCancellationRequested)
                    playback.Completion.TrySetCanceled(playback.Cancellation.Token);
                else
                    playback.Completion.TrySetResult();
            }
            _finished.Clear();
        }

        private void StartPlayback(Entity root, Playback playback)
        {
            var seen = new HashSet<Entity> { root };
            playback.Members.Add(root);
            for (var index = 0; index < playback.Members.Count; ++index)
            {
                var entity = playback.Members[index];
                EntityManager.AddComponentObject(entity, playback.Cancellation);
                if (!EntityManager.HasBuffer<TweenSequenceChild>(entity)) continue;
                foreach (var child in EntityManager.GetBuffer<TweenSequenceChild>(entity, true))
                    if (seen.Add(child.Entity)) playback.Members.Add(child.Entity);
            }

            if (!playback.Cancellation.Token.IsCancellationRequested)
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

                EntityManager.AddComponent<TweenCanceled>(entity);
                EntityManager.RemoveComponent<TweenPlayOnStop>(entity);
                EntityManager.RemoveComponent<TweenSignalJoinOnStop>(entity);
                EntityManager.RemoveComponent<TweenDestroyTargetOnStop>(entity);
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
