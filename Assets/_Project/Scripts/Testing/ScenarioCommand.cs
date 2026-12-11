namespace KeelAndCrown.Testing
{
    public enum ScenarioAction { Notch, Rudder, Climb, Damage, Speed, Sail, Place, Face, Move, Sprint, Jump, Fire, Restore, Repair, Press, Look, Aim, Board }

    [System.Serializable]
    public struct ScenarioCommand
    {
        public float time;
        public int vehicle;
        public ScenarioAction action;
        public float value;
        public string socket;
        public int copy;
    }
}
