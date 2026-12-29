using Verse;

namespace TheNoseKnows
{
    /// <summary>When one dog last noticed something, saved with the game as plain values.</summary>
    internal sealed class DogRecord : IExposable
    {
        /// <summary>The dog's <c>thingIDNumber</c>.</summary>
        public int pawnId;

        /// <summary>The dog's cooldown counts from here.</summary>
        public int lastFoundTick = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId");
            Scribe_Values.Look(ref lastFoundTick, "lastFoundTick", -1);
        }
    }
}
