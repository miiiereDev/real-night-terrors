using System;
using UnityEngine;

namespace RealNightTerrors.UI
{
    [Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 5)] public string text;
        public bool showFourFingerCallout;

        public DialogueLine(string speakerName, string text, bool showFourFingerCallout = false)
        {
            this.speakerName = speakerName;
            this.text = text;
            this.showFourFingerCallout = showFourFingerCallout;
        }
    }
}
