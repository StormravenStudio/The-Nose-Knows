using System.Collections.Generic;
using Verse;

namespace TheNoseKnows
{
    /// <summary>
    /// Where a pawn is during one scan. A dog or patient is one of many pairs, so its cell and room are looked
    /// up once, and the room only when a pair needs it. Reused from scan to scan; nothing in it outlives one.
    /// </summary>
    internal class ScanSpot
    {
        private Room room;
        private bool roomLookedUp;
        private bool? outdoors;

        public Pawn Pawn { get; private set; }

        public int Id { get; private set; }

        public IntVec3 Cell { get; private set; }

        public Room Room
        {
            get
            {
                if (!roomLookedUp)
                {
                    room = Pawn.GetRoom();
                    roomLookedUp = true;
                }

                return room;
            }
        }

        /// <summary>Only to be asked when there is a room.</summary>
        public bool Outdoors => outdoors ?? (outdoors = Room.PsychologicallyOutdoors).Value;

        public void Set(Pawn pawn)
        {
            Pawn = pawn;
            Id = pawn?.thingIDNumber ?? 0;
            Cell = pawn?.Position ?? default(IntVec3);
            room = null;
            roomLookedUp = false;
            outdoors = null;
        }
    }

    /// <summary>A patient with listed conditions no dog has reported.</summary>
    internal sealed class ScanCarrier : ScanSpot
    {
        public readonly List<HediffDef> Conditions = new List<HediffDef>();
    }
}
