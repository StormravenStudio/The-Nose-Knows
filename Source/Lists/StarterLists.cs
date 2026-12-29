using System;
using System.Collections.Generic;

namespace TheNoseKnows
{
    /// <summary>
    /// What is on the lists before the player changes anything, by def name. A name whose mod isn't loaded does
    /// nothing.
    /// </summary>
    internal static class StarterLists
    {
        public static readonly IReadOnlyList<string> Conditions = Array.AsReadOnly(new[]
        {
            // Aliens: Xenomorph
            "AvP_XenomorphImpregnation",
            "AvP_NeomorphImpregnation",
            "AvP_ParasiteFever",
            // Necroa Archovirus
            "USH_Necroa",
            // The Army Of Fetid Corpses (Continued)
            "Necronoid_Infection",
            "Necronoid_InfectionOne",
            // Gloria A Las Plagas
            "CCDevelopment_LasPlagas_Infection_Subordinate",
            "CCDevelopment_LasPlagas_Infection_Superior",
            "CCDevelopment_LasPlagas_Infection_Dominant",
        });

        public static readonly IReadOnlyList<string> Animals = Array.AsReadOnly(new[]
        {
            "Husky",
            "LabradorRetriever",
            "YorkshireTerrier",
        });
    }
}
