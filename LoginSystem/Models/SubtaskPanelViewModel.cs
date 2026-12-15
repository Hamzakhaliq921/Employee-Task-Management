namespace LoginSystem.Models
{
    public class SubtaskPanelViewModel
    {
        public int TaskId { get; set; }
        public bool TaskIsDone { get; set; }
        public bool CanEdit { get; set; }          // true only for the assigned employee
        public List<TaskSubtask> Items { get; set; } = new();

        public int Total => Items.Count;
        public int Done => Items.Count(i => i.IsDone);
        public int Percent => Total == 0 ? 0
            : (int)Math.Round(Done * 100.0 / Total, MidpointRounding.AwayFromZero);
    }
}