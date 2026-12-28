using System.ComponentModel.DataAnnotations;

namespace API.Models
{
    // The quiet hours of a workspace (request and response).
    public class QuietHoursModel
    {
        public bool Enabled { get; set; }

        // Minutes after midnight in the workspace's own time (0-1439).
        [Range(0, 1439)]
        public int StartMinute { get; set; }

        [Range(0, 1439)]
        public int EndMinute { get; set; }

        // Minutes to add to UTC to get the workspace's time (for example 480 for UTC+8).
        [Range(-840, 840)]
        public int UtcOffsetMinutes { get; set; }
    }
}
