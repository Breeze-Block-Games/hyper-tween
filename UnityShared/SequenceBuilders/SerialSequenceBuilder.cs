using BreezeBlockGames.HyperTween.UnityShared.API;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Update.Components;
using BreezeBlockGames.HyperTween.UnityShared.TweenBuilders;
using BreezeBlockGames.HyperTween.UnityShared.Journal.Systems;
using Unity.Collections;
using Unity.Transforms;

namespace BreezeBlockGames.HyperTween.UnityShared.SequenceBuilders
{
    public struct SerialSequenceBuilder<TTweenBuilder> : ISequenceBuilder<TTweenBuilder> where TTweenBuilder : unmanaged, ITweenBuilder
    {
        public TweenHandle<TTweenBuilder> Build(in FixedString64Bytes name, TweenFactory<TTweenBuilder> tweenFactory, NativeList<TweenHandle> subTweens, Allocator allocator)
        {
            var tweenHandle = tweenFactory.CreateTween(in name);

            var first = true;
            var previousTweenHandle = tweenHandle;
            
            foreach (var subTween in subTweens)
            {
                if (first)
                {
                    previousTweenHandle.PlayOnPlay(subTween);
                    first = false;
                }
                else
                {
                    previousTweenHandle.PlayOnStop(subTween);
                    // Keep a link to the sequence so Stop can find this step after predecessors retire.
                    // Only the final step signals normal completion.
                    previousTweenHandle.TweenBuilder.AddComponent(previousTweenHandle.Entity, new TweenSignalJoinOnStop
                    {
                        Target = tweenHandle.Entity
                    });
                }

                previousTweenHandle = tweenFactory.GetBuilder(subTween);
            }

            return tweenHandle.StopOnJoin(previousTweenHandle);
        }
    }
}