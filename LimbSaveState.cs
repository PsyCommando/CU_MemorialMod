using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MemorialScreen
{
    /// <summary>
    /// Helper to store limb state data when saving memorial data.
    /// </summary>
    public class LimbSaveState
    {
        public string fullname;
        public string prosthethic;
        public float skinHealth;
        public float muscleHealth;
        public float bleedAmount;
        public float painAmount;
        public float infectionAmount;


        public bool hasShrapnel;
        public bool isDislocated;
        public bool isBroken;
        public bool isSplinted;
        public bool isDismembered;
    }
}
