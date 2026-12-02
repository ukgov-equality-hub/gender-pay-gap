using GenderPayGap.Core;
using GenderPayGap.Database;
using GenderPayGap.WebUI.Models.Search;
using GenderPayGap.WebUI.Search;
using GenderPayGap.WebUI.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace GenderPayGap.WebUI.Tests.Search;

[TestFixture]
public class ActionPlanSearchTests
{
    [Test]
    public void Search_FiltersBySubmittedActionPlanYears()
    {
        var organisation = new Organisation
        {
            OrganisationId = 1,
            OrganisationName = "Test organisation",
            Status = OrganisationStatuses.Active,
            SectorType = SectorTypes.Private,
            Returns = new List<Return> {new Return {Status = ReturnStatuses.Submitted}},
            ActionPlans = new List<ActionPlan>
            {
                new ActionPlan {ActionPlanId = 1, ReportingYear = 2026, Status = ActionPlanStatus.Submitted},
                new ActionPlan {ActionPlanId = 2, ReportingYear = 2027, Status = ActionPlanStatus.Draft},
                new ActionPlan {ActionPlanId = 3, ReportingYear = 2028, Status = ActionPlanStatus.Deleted}
            }
        };
        Program.DependencyInjectionServiceProvider = UiTestHelper.BuildContainerIoC(organisation);
        using var scope = Program.DependencyInjectionServiceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ViewingSearchService>();
        SearchRepository.LoadSearchDataIntoCache();

        Assert.That(service.Search(new SearchPageViewModel()).NumberOfEmployers, Is.EqualTo(1));
        Assert.That(service.Search(new SearchPageViewModel {ActionPlanYear = new List<string> {"2026"}}).NumberOfEmployers, Is.EqualTo(1));
        Assert.That(service.Search(new SearchPageViewModel {ActionPlanYear = new List<string> {"2027", "2028"}}).NumberOfEmployers, Is.EqualTo(0));
        Assert.That(service.Search(new SearchPageViewModel {ActionPlanYear = new List<string> {"2027", "2026"}}).NumberOfEmployers, Is.EqualTo(1));
        Assert.That(service.Search(new SearchPageViewModel {ActionPlanYear = new List<string> {"invalid"}}).NumberOfEmployers, Is.EqualTo(1));
    }
}