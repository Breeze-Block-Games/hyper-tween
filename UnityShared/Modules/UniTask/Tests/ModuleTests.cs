#if UNITY_INCLUDE_TESTS
using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.TweenBuilders;
using NUnit.Framework;
using System.Threading;
using BreezeBlockGames.HyperTween.UnityShared.Auto.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using Unity.Core;
using Unity.Entities;
using UnityEngine;
using BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.API;
using BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Systems;
using Cysharp.Threading.Tasks;

namespace BreezeBlockGames.HyperTween.UnityShared.Modules.UniTask.Tests
{
    public class ModuleTests
    {
        private World _world = null!;
        private World _previousWorld = null!;
        private TweenFactory<EntityManagerTweenBuilder> _factory;
        private double _elapsed;
        [SetUp] public void SetUp()
        {
            _previousWorld = World.DefaultGameObjectInjectionWorld;
            try
            {
                _world = DefaultWorldInitialization.Initialize("ModuleTweenTests");
                _world.GetExistingSystemManaged<UpdateWorldTimeSystem>().Enabled = false;
                _factory = _world.EntityManager.CreateTweenFactory();
                _elapsed = 0;
            }
            catch
            {
                TearDown();
                throw;
            }
        }
        [TearDown] public void TearDown()
        {
            try
            {
                if (_world != null && _world.IsCreated && !ReferenceEquals(_world, _previousWorld))
                {
                    try { ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(_world); }
                    finally { _world.Dispose(); }
                }
            }
            finally
            {
                World.DefaultGameObjectInjectionWorld = _previousWorld != null && _previousWorld.IsCreated ? _previousWorld : null;
                _world = null!;
            }
        }
        private void Tick(float delta) { _elapsed += delta; _world.SetTime(new TimeData(_elapsed, delta)); _world.Update(); _world.EntityManager.CompleteAllTrackedJobs(); }
        private void Drain() { for (var i=0;i<8;i++) Tick(0); }
        [Test]
        public void StopSerialHideRunsActiveStopAndDiscardsSuccessor()
        {
            using var cancellation = new CancellationTokenSource();
            var first = _factory.CreateTween().WithDuration(1);
            var second = _factory.CreateTween().WithDuration(1);
            var firstStop = new UniTaskCompletionSource();
            var secondStop = new UniTaskCompletionSource();
            first.TweenBuilder.AddComponentObject(first.Entity, new TweenCompleteTaskOnStop { TaskCompletionSource = firstStop });
            second.TweenBuilder.AddComponentObject(second.Entity, new TweenCompleteTaskOnStop { TaskCompletionSource = secondStop });
            TweenHandle sequence = _factory.Serial("Hide").Append(first).Append(second).Build();

            var playback = sequence.PlayAsync(cancellation.Token);
            Tick(.1f);
            Drain();
            Assert.That(_world.EntityManager.HasComponent<TweenPlaying>(first.Entity), Is.True);
            Assert.That(_world.EntityManager.HasComponent<TweenPlaying>(second.Entity), Is.False);

            cancellation.Cancel();
            Tick(.1f);
            Drain();
            Assert.That(playback.Status, Is.EqualTo(UniTaskStatus.Canceled));
            Tick(3f);
            Drain();
            Assert.That(firstStop.Task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(secondStop.Task.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(_world.EntityManager.Exists(first.Entity), Is.False);
            Assert.That(_world.EntityManager.Exists(second.Entity), Is.False);
        }

        [Test]
        public void StopDuringLaterParallelStepStillFindsBothBranches()
        {
            using var cancellation = new CancellationTokenSource();
            var finished = _factory.CreateTween().WithDuration(.1f);
            var left = _factory.CreateTween().WithDuration(2);
            var right = _factory.CreateTween().WithDuration(3);
            var successor = _factory.CreateTween().WithDuration(.2f);
            var leftStop = new UniTaskCompletionSource();
            var rightStop = new UniTaskCompletionSource();
            var successorStop = new UniTaskCompletionSource();
            left.TweenBuilder.AddComponentObject(left.Entity, new TweenCompleteTaskOnStop { TaskCompletionSource = leftStop });
            right.TweenBuilder.AddComponentObject(right.Entity, new TweenCompleteTaskOnStop { TaskCompletionSource = rightStop });
            successor.TweenBuilder.AddComponentObject(successor.Entity, new TweenCompleteTaskOnStop { TaskCompletionSource = successorStop });
            var parallel = _factory.Parallel("Together").Append(left).Append(right).Build();
            TweenHandle sequence = _factory.Serial("Hide").Append(finished).Append(parallel).Append(successor).Build();
            var task = sequence.PlayAsync(cancellation.Token);

            Drain();
            Tick(.2f);
            Drain();
            Assert.That(_world.EntityManager.Exists(finished.Entity), Is.False);
            Assert.That(_world.EntityManager.HasComponent<TweenPlaying>(left.Entity), Is.True);
            Assert.That(_world.EntityManager.HasComponent<TweenPlaying>(right.Entity), Is.True);

            cancellation.Cancel();
            Drain();
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Canceled));
            Assert.That(leftStop.Task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(rightStop.Task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Tick(4f);
            Drain();
            Assert.That(successorStop.Task.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(_world.EntityManager.Exists(successor.Entity), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeferredCollectionPlaybackSettlesAndReleasesEveryMember(bool cancelBeforePlayback)
        {
            using var collection = TweenCollection.Create();
            using var cancellation = new CancellationTokenSource();
            var factory = collection.CreateTweenFactory();
            var group = factory.Parallel("Together")
                .Append(factory.CreateTween().WithDuration(.1f))
                .Append(factory.CreateTween().WithDuration(.2f))
                .Build();
            if (cancelBeforePlayback)
            {
                cancellation.Cancel();
            }
            var playback = ((TweenHandle)group).PlayAsync(cancellation.Token);

            Drain();
            Tick(.3f);
            Drain();
            Assert.That(playback.Status, Is.EqualTo(cancelBeforePlayback ? UniTaskStatus.Canceled : UniTaskStatus.Succeeded));
            using var tweens = _world.EntityManager.CreateEntityQuery(typeof(ECS.Update.Components.TweenDurationOverflow));
            Assert.That(tweens.CalculateEntityCount(), Is.Zero);
        }

        [Test]
        public void WorldDisposalSettlesPlayBeforeDeferredCommandsMaterialize()
        {
            using var cancellation = new CancellationTokenSource();
            var factory = _world.CreateTweenFactory();
            var task = factory.CreateTween().WithDuration(1).PlayAsync(cancellation.Token);
            TearDown();
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Canceled));
        }

        [Test]
        public void CompletingOneAwaiterCanQueueAnotherCompletion()
        {
            var buffer = _world.GetExistingSystemManaged<TweenCompleteTaskBufferSystem>();
            var first = new UniTaskCompletionSource();
            var next = new UniTaskCompletionSource();
            first.Task.GetAwaiter().OnCompleted(() => buffer.CompleteTask(next));
            buffer.CompleteTask(first);
            Drain();
            Assert.That(next.Task.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        }

        [Test]
        public void CancellationAtNaturalStopWinsBeforeCompletionDelivery()
        {
            using var cancellation = new CancellationTokenSource();
            var tween = _factory.CreateTween().WithDuration(.1f);
            var task = tween.PlayAsync(cancellation.Token);
            Drain();
            Tick(.2f);
            cancellation.Cancel();
            Drain();
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Canceled));
        }

        [Test] public void PlayAsync_CompletesAfterStopAndNullCompletesImmediately()
        {
            var task = _factory.CreateTween().WithDuration(.1f).PlayAsync();
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Pending)); Tick(.2f); Drain();
            Assert.That(task.Status, Is.EqualTo(UniTaskStatus.Succeeded)); task.GetAwaiter().GetResult();
            Assert.That(_factory.CreateNullTween().PlayAsync().Status, Is.EqualTo(UniTaskStatus.Succeeded));
        }
    }
}
#endif
