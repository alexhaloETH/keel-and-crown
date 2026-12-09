namespace Alexhalo.Worktrees
{
    public enum LabState { None, Ready, Open, Preparing }

    public class Worktree
    {
        public string Root;
        public string Name;
        public string Project;
        public string Branch;
        public string Head;
        public string Subject;
        public string When;
        public string Lab;
        public bool LabOpen;
        public bool IsMain;
        public bool IsCurrent;

        public LabState State =>
            Labs.IsPreparing(this) ? LabState.Preparing :
            Lab == null ? LabState.None :
            LabOpen ? LabState.Open : LabState.Ready;
    }
}
