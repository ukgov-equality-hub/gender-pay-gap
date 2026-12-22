using GenderPayGap.Database;

namespace GenderPayGap.WebUI.Models.CheckReportingYear
{
    public class CheckReportingYearViewModel
    {
        public Organisation Organisation { get; set; }
        public int ReportingYear { get; set; }
        public int PreviousReportingYear => ReportingYear - 1;

        public string ReportForPreviousYearUrl { get; set; }
        public string ContinueWithThisYearUrl { get; set; }
    }
}
