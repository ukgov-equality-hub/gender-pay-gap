using GenderPayGap.Core.Helpers;
using GenderPayGap.Database;

namespace GenderPayGap.WebUI.Models.ActionPlans;

public class CustomActionIntroViewModel
{
    public Organisation Organisation { get; set; }
    public int ReportingYear { get; set; }
    public ActionTag ActionTag { get; set; }
}
