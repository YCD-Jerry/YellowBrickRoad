using System;
using System.Collections.Generic;
using UnityEngine;

namespace YBR.UI
{
    /// <summary>One placed thing on the map page: its centre in the page's design space (px from the top-left, y down), its box, and a scale.</summary>
    [Serializable]
    public class MapBox
    {
        public float x, y, w, h, scale = 1f;
    }

    /// <summary>A chapter's round stop: centre, diameter, and where its name hangs (the name's centre, px from the stop's centre, y down).</summary>
    [Serializable]
    public class MapStop
    {
        public float x, y, size = 135f, nameX, nameY = 99.5f, nameScale = 1f;
    }

    /// <summary>
    /// Where the paper is in the backdrop picture (UI_MapBackdrop.png, N-210), all as fractions of the picture, measured from its top-left:
    /// the paper block, and inside it the safe box the controls stay in. Measure them once the painted picture is in.
    /// </summary>
    [Serializable]
    public class MapBackdropData
    {
        /// <summary>The paper's block (16:9) in the picture.</summary>
        public float paperX = 0.07f, paperY = 0.137f, paperW = 0.86f, paperH = 0.726f;
        /// <summary>The box the controls live in, inside the paper block (fractions of the block).</summary>
        public float safeX0 = 0.0853f, safeY0 = 0.1211f, safeX1 = 0.9141f, safeY1 = 0.8838f;
        /// <summary>Room kept round the paper when the picture is wide enough to give it (fraction of the screen's limiting side); below zero the paper is bigger than the screen and its torn edge runs off it (-0.056 is 10% over the old 0.04).</summary>
        public float margin = -0.056f;
    }

    /// <summary>Everything the journey map page lays out (N-206). Read from Resources/MapLayout.json; MapLayoutDefault.json is the fallback.</summary>
    [Serializable]
    public class MapLayoutData
    {
        public float designW = 1343f, designH = 824f;
        public MapStop[] stops;
        /// <summary>How far each stretch of road bows to one side (px, signed), one per pair of stops.</summary>
        public float[] bends;
        public float roadGap = 82f, roadStep = 20f;
        /// <summary>The stops' names in English (lettering pictures, long lines) stand this many times bigger than in Chinese; they grow downward from under the ring.</summary>
        public float nameScaleEnglish = 1.5f;
        public MapBox back, settings, header, number, name, ornament, line, go;
        public MapBackdropData backdrop = new MapBackdropData();
    }
}
