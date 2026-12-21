using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MemorialScreen
{
    /// <summary>
    /// Helper for storing serialization data when saving data about a run.
    /// Stores information about the Moodles displayed at the time the run ended.
    /// </summary>
    public class MoodleSaveState
    {
        public string name;
        public string type;
        public int intensity;
    }
}
