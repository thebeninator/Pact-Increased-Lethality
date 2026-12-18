using NWH.VehiclePhysics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PactIncreasedLethality
{
    internal class Transmissions
    {
        internal struct Trans
        {
            public List<float> ReverseGears { get; set; } // gear ratios

            public List<float> ForwardGears { get; set; }
            public List<float> Gears { get; set; } 

            public float overspeedBrakeIntensity { get; set; } // This also acts as a redundant reverse throttle limiter

            public float ReverseThrottleLimit { get; set; } 

            public float MaxForwardSpeed { get; set; } // Speed is in m/s

            public float MaxReverseSpeed { get; set; }


        }
        public static Dictionary<string, Trans> T72Transmissions = new Dictionary<string, Trans>()
        {
            ["Reverse"] = new Trans()
            {
                ReverseGears = new List<float> { -2.787f, -8.173f },

                ForwardGears = new List<float> { 8.173f, 4.4f, 3.485f, 2.787f, 2.027f, 1.467f, 1f },

                Gears = new List<float> { -2.787f, -8.173f, 0, 8.173f, 4.4f, 3.485f, 2.787f, 2.027f, 1.467f, 1f },

                MaxForwardSpeed = 16.7f,

                MaxReverseSpeed = 9f,

                overspeedBrakeIntensity = 0.65f, 

                ReverseThrottleLimit = 1
            },
            ["Super"] = new Trans()
            {
                ReverseGears = new List<float> { -1f, -1.35f, -1.98f, -2.787f, -4.5f, -6.173f },

                ForwardGears = new List<float> { 6.173f, 4.5f, 2.787f, 1.98f, 1.35f, 1f },

                Gears = new List<float> { -1f, -1.35f, -1.98f, -2.787f, -4.5f, -6.173f, 0, 6.173f, 4.5f, 2.787f, 1.98f, 1.35f, 1f },

                MaxForwardSpeed = 22f,

                MaxReverseSpeed = 22f,

                overspeedBrakeIntensity = 0.85f,

                ReverseThrottleLimit = 1
            },

        };
        public static Dictionary<string, Trans> T80Transmissions = new Dictionary<string, Trans>()
        {
            ["Reverse"] = new Trans()
            {
                ReverseGears = new List<float> {-2.16f, -6.36f},

                ForwardGears = new List<float> { 4.38f, 2.16f, 1.46f, 1f },

                Gears = new List<float> { -2.16f, -6.36f, 0, 4.38f, 2.16f, 1.46f, 1f },

                MaxForwardSpeed = 24f,

                MaxReverseSpeed = 12f,

                overspeedBrakeIntensity = 0.65f,

                ReverseThrottleLimit = 1
            },
            ["Super"] = new Trans()
            {
                ReverseGears = new List<float> { -0.85f, -1f, -1.46f, -2.16f, -4.38f },

                ForwardGears = new List<float> { 4.38f, 2.16f, 1.46f, 1f, 0.85f },

                Gears = new List<float> { -0.85f, -1f, -1.46f, -2.16f, -4.38f, 0, 4.38f, 2.16f, 1.46f, 1f, 0.85f },

                MaxForwardSpeed = 27f,

                MaxReverseSpeed = 27f,

                overspeedBrakeIntensity = 0.85f,

                ReverseThrottleLimit = 1
            },

        };
    }
}