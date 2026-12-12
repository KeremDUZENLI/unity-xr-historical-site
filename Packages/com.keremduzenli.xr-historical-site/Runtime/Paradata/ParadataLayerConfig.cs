using System;
using System.Collections.Generic;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Paradata
{
    [Serializable]
    public sealed class ParadataLayerDefinition
    {
        public string layerId;
        public string hierarchyNodeName;
        public string displayLabel;
        public Color activeColor = new Color(0.16f, 0.58f, 0.38f, 0.92f);
        public Color inactiveColor = new Color(0.18f, 0.18f, 0.18f, 0.80f);
        public bool defaultVisible = true;
    }

    [CreateAssetMenu(
        fileName = "ParadataLayerConfig",
        menuName = "XR Historical Site/Paradata Layer Config",
        order = 2)]
    public sealed class ParadataLayerConfig : ScriptableObject
    {
        public bool allowIndividualToggle = true;
        public List<ParadataLayerDefinition> layers = new List<ParadataLayerDefinition>
        {
            new ParadataLayerDefinition { layerId = "extant", hierarchyNodeName = "1_Extant", displayLabel = "1. Extant" },
            new ParadataLayerDefinition { layerId = "documented", hierarchyNodeName = "2_Documented", displayLabel = "2. Documented" },
            new ParadataLayerDefinition { layerId = "probable", hierarchyNodeName = "3_Probable", displayLabel = "3. Probable" },
            new ParadataLayerDefinition { layerId = "hypothetical", hierarchyNodeName = "4_Hypothetical", displayLabel = "4. Hypothetical" }
        };
    }
}
