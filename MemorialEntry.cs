using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MemorialScreen
{
    public class MemorialEntry
    {
        /// <summary>
        /// The possible values of the round end type as used in the game's endsequence proc.
        /// </summary>
        public enum eRunEndType 
        {
            Deceased = 0,
            Biopod = 1,
            Escape = 2,
            Merc = 3,
        };

        /// <summary>
        /// The available moodranges used to pict the mood flavor text in the text localization file.
        /// </summary>
        public enum eMoodRanges
        {
            Suicidal = -10,
            Hopeless = -9,
            Miserable = -8,
            Horrified = -7,
            Terrified = -6,
            Depressed = -5,
            Dejected = -4,
            Upset = -3,
            Scared = -2,
            Troubled = -1,
            Steady = 0,
            Composed = 1, 
            Content = 2,
            Satisfied = 3,
            Upbeat = 4,
            Excited = 5,
            Happy = 6,
            Delighted = 7,
            Overjoyed = 8,
            Gleeful = 9,
            Ecstatic = 10,
        }

        /// <summary>
        /// How a run ended. Should ideally match the flavor text in "cargoMissionStatus".
        /// </summary>
        public eRunEndType runEndType = eRunEndType.Deceased;

        public int subjectId;
        public string subjectNickname;
        public string subjectSpecies;
        public int subjectAge;
        public int subjectHeight;
        public float subjectWeight;
        public bool subjectChipped;
        public int subjectStrength;
        public int subjectResilience;
        public int subjectIntelligence;
        public string subjectMentalStatus;
        public string subjectPhysicalStatus;
        public int subjectLastLocationId;
        public bool subjectIsHollow = false;
        public bool subjectHadLastStand = false;
        public eMoodRanges subjectLastMoodIndex = eMoodRanges.Steady;

        //Cargo Mission Stats
        public string cargoMissionReportDate;
        public string cargoMissionStatus;
        public string cargoMissionTime;
        public int cargoMissionCalories;
        public string cargoMissionDepth;

        /// <summary>
        /// List of all moodles that are actively displayed at the end of the run
        /// </summary>
        public MoodleSaveState[] moodleState;

        /// <summary>
        /// List of all the limb's states at the end of the run
        /// </summary>
        public LimbSaveState[] limbState;


    }
}
