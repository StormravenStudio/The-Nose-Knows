using System.Collections.Generic;
using Verse.AI;

namespace TheNoseKnows
{
    /// <summary>The examination job. Empty until T027; nothing starts it yet.</summary>
    public class JobDriver_ExamineAfterAlert : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield break;
        }
    }
}
