using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Runtime.UI
{
    [CreateAssetMenu(
        fileName = "InstructionContentConfig",
        menuName = "XR Historical Site/Instruction Content Config",
        order = 3)]
    public sealed class InstructionContentConfig : ScriptableObject
    {
        public string siteDisplayName = "Historical Site Walkthrough";

        [TextArea(4, 10)]
        public string mobileControlsBody =
            "Left Joystick<pos=260>: Move Forward, Back, Left, Right\n" +
            "Screen Drag<pos=260>: Look & Aim Around\n" +
            "Sprint Button<pos=260>: Toggle to Sprint\n" +
            "Jump Button<pos=260>: Tap to Jump";

        [TextArea(4, 10)]
        public string mobileLayersBody =
            "Historical Reconstruction Layers\n\n" +
            "Top Bar Buttons<pos=280>: Tap to Toggle Layers\n" +
            "Layer 1 & 2<pos=280>: Extant Ruins & Documented Data\n" +
            "Layer 3 & 4<pos=280>: Probable & Hypothetical Parts";

        public string BuildMobileControlsText()
        {
            return $"Welcome to the {siteDisplayName}\n\n{mobileControlsBody}";
        }
    }
}
