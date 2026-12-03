using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Components
{
    // Playback links can disappear as serial steps finish. Keep ownership on the sequence root.
    public struct TweenSequenceChild : IBufferElementData
    {
        public Entity Entity;
    }
}
