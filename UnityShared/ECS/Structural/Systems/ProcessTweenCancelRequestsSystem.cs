using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Update.Components;
using Unity.Collections;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Systems
{
    [UpdateInGroup(typeof(TweenStructuralChangeSystemGroup))]
    [UpdateBefore(typeof(AddTweenOnPlayStopSystem))]
    internal partial struct ProcessTweenCancelRequestsSystem : ISystem
    {
        private EntityQuery _requests;
        private EntityQuery _tweens;
        private EntityQuery _unplayed;

        public void OnCreate(ref SystemState state)
        {
            _requests = state.GetEntityQuery(ComponentType.ReadOnly<TweenRequestCancel>());
            _tweens = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TweenRequestCancel, TweenDurationOverflow>().Build(ref state);
            _unplayed = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<TweenRequestCancel, TweenDurationOverflow>().WithNone<TweenPlaying>().Build(ref state);
            state.RequireForUpdate(_requests);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            manager.AddComponent<TweenRequestDestroy>(_unplayed);
            manager.RemoveComponent<TweenRequestPlaying>(_tweens);
            manager.RemoveComponent<TweenForceOutput>(_tweens);
            manager.RemoveComponent<TweenRequestCancel>(_requests);
        }
    }
}
