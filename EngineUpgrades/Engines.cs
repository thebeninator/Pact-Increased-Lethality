using NWH.VehiclePhysics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PactIncreasedLethality
{
    internal class Engines
    {
        internal struct Engine
        {
            public float MaxPower { get; set; }
            public bool Turbocharged { get; set; }
        }
        public static Dictionary<string, Engine> T72Engines = new Dictionary<string, Engine>()
        {
            ["V-84"] = new Engine()
            {
                MaxPower = 860,
                Turbocharged = false,

            },

            ["V-92S2"] = new Engine()
            {
                MaxPower = 1000,
                Turbocharged = true,
            },

            ["V-92S2F"] = new Engine()
            {
                MaxPower = 1100,
                Turbocharged = true,
            },
            ["Super"] = new Engine()
            {
                MaxPower = 2000,
                Turbocharged = true,
            },
        };
        public static Dictionary<string, Engine> T64Engines = new Dictionary<string, Engine>()
        {
            ["6TD"] = new Engine()
            {
                MaxPower = 1000,
                Turbocharged = true

            },

            ["Super"] = new Engine()
            {
                MaxPower = 2000,
                Turbocharged = true
            },
        };

        public static Dictionary<string, Engine> T80Engines = new Dictionary<string, Engine>()
        {
            ["GTD1250"] = new Engine()
            {
                MaxPower = 1250,
                Turbocharged = false

            },

            ["Super"] = new Engine()
            {
                MaxPower = 2000,
                Turbocharged = true
            },
        };
    };
}
