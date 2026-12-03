using System.Threading;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components
{
    public sealed class TweenPlaybackCancellation : IComponentData
    {
        public CancellationToken Token;
    }

    public struct TweenCanceled : IComponentData { }
}
