namespace Pinball
{
    public enum Goal { Ramp, Bumper, Target, Lane }

    public class Mission
    {
        public string name, task;
        public Goal goal;
        public int needed, award;
    }

    /// <summary>The missions, flown in order. After the last one they start again for double the points.</summary>
    public class Missions
    {
        static readonly Mission[] All =
        {
            new Mission { name = "LIFT OFF", task = "Shoot the ramp", goal = Goal.Ramp, needed = 2, award = 10000 },
            new Mission { name = "ASTEROID FIELD", task = "Hit the bumpers", goal = Goal.Bumper, needed = 15, award = 15000 },
            new Mission { name = "COMET HUNT", task = "Knock down targets", goal = Goal.Target, needed = 3, award = 20000 },
            new Mission { name = "STAR GATE", task = "Roll the top lanes", goal = Goal.Lane, needed = 4, award = 25000 },
            new Mission { name = "SUPERNOVA", task = "Shoot the ramp", goal = Goal.Ramp, needed = 3, award = 50000 },
        };

        int index;
        public int Progress { get; private set; }
        public int Completed { get; private set; }

        public Mission Current => All[index];
        public int Number => Completed + 1;
        public int Award => Current.award * (1 + Completed / All.Length);
        /// <summary>True when the mission just finished was the last of a round.</summary>
        public bool RoundDone => Completed > 0 && Completed % All.Length == 0;

        public void Reset()
        {
            index = 0;
            Progress = 0;
            Completed = 0;
        }

        /// <summary>Counts an event. Returns the points won if it finished the mission, otherwise 0.</summary>
        public int Count(Goal goal)
        {
            if (goal != Current.goal || ++Progress < Current.needed) return 0;
            int award = Award;
            Progress = 0;
            Completed++;
            index = (index + 1) % All.Length;
            return award;
        }
    }
}
