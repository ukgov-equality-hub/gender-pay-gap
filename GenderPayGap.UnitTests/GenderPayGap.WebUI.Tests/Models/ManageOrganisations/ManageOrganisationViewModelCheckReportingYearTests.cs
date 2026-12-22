using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Database;
using GenderPayGap.Database.Models;
using GenderPayGap.Extensions;
using GenderPayGap.WebUI.Models.ManageOrganisations;
using GenderPayGap.WebUI.Tests.Builders;
using NUnit.Framework;

namespace GenderPayGap.WebUI.Tests.Models.ManageOrganisations
{
    [TestFixture]
    [NonParallelizable] // These tests change VirtualDateTime, which is static
    public class ManageOrganisationViewModelCheckReportingYearTests
    {

        [TearDown]
        public void TearDown()
        {
            VirtualDateTime.Initialise(Global.OffsetCurrentDateTimeForSite);
        }

        private static void SetToday(DateTime today)
        {
            VirtualDateTime.Initialise(today - DateTime.Now);
        }

        private static Organisation BuildPrivateOrganisation()
        {
            return new OrganisationBuilder().WithSectorType(SectorTypes.Private).Build();
        }

        private static ManageOrganisationViewModel BuildViewModel(Organisation organisation, List<DraftReturn> draftReturns = null)
        {
            return new ManageOrganisationViewModel(organisation, new User(), draftReturns ?? new List<DraftReturn>());
        }

        private static void AddSubmittedReturn(Organisation organisation, int reportingYear)
        {
            organisation.Returns.Add(new Return
            {
                Organisation = organisation,
                AccountingDate = organisation.SectorType.GetAccountingStartDate(reportingYear),
                Status = ReturnStatuses.Submitted
            });
        }

        private static void AddActionPlan(Organisation organisation, int reportingYear, ActionPlanStatus status)
        {
            organisation.ActionPlans.Add(new ActionPlan
            {
                Organisation = organisation,
                ReportingYear = reportingYear,
                Status = status,
                DraftCreatedDate = VirtualDateTime.Now
            });
        }

        #region Gender pay gap report

        [Test]
        public void GpgReport_PreviousYearNotReported_ShouldCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.True);
        }

        [Test]
        public void GpgReport_PreviousYearOnlyHasDraft_ShouldCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);
            var drafts = new List<DraftReturn> {new DraftReturn {OrganisationId = organisation.OrganisationId, SnapshotYear = currentYear - 1}};

            Assert.That(BuildViewModel(organisation, drafts).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.True);
        }

        [Test]
        public void GpgReport_PreviousYearSubmitted_ShouldNotCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);
            AddSubmittedReturn(organisation, currentYear - 1);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.False);
        }

        [Test]
        public void GpgReport_PreviousYearOutOfScope_ShouldNotCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);
            organisation.OrganisationScopes.Add(new OrganisationScope
            {
                ReportingYear = currentYear - 1,
                ScopeStatus = ScopeStatuses.OutOfScope,
                Status = ScopeRowStatuses.Active,
                ScopeStatusDate = VirtualDateTime.Now
            });

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.False);
        }

        [Test]
        public void GpgReport_ThisYearAlreadyHasDraft_ShouldNotCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);
            var drafts = new List<DraftReturn> {new DraftReturn {OrganisationId = organisation.OrganisationId, SnapshotYear = currentYear}};

            Assert.That(BuildViewModel(organisation, drafts).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.False);
        }

        [Test]
        public void GpgReport_ThisYearAlreadySubmitted_ShouldNotCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();
            int currentYear = ReportingYearsHelper.GetCurrentReportingYear(organisation.SectorType);
            AddSubmittedReturn(organisation, currentYear);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingGpgReport(currentYear), Is.False);
        }

        [Test]
        public void GpgReport_FirstReportingYear_ShouldNotCheck()
        {
            Organisation organisation = BuildPrivateOrganisation();

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingGpgReport(Global.FirstReportingYear), Is.False);
        }

        #endregion

        #region Action plan

        [Test]
        public void ActionPlan_PreviousYearNotSubmitted_ShouldCheck()
        {
            SetToday(new DateTime(2028, 6, 1));
            Organisation organisation = BuildPrivateOrganisation();

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingActionPlan(2028), Is.True);
        }

        [Test]
        public void ActionPlan_PreviousYearOnlyHasDraft_ShouldCheck()
        {
            SetToday(new DateTime(2028, 6, 1));
            Organisation organisation = BuildPrivateOrganisation();
            AddActionPlan(organisation, 2027, ActionPlanStatus.Draft);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingActionPlan(2028), Is.True);
        }

        [Test]
        public void ActionPlan_PreviousYearSubmitted_ShouldNotCheck()
        {
            SetToday(new DateTime(2028, 6, 1));
            Organisation organisation = BuildPrivateOrganisation();
            AddActionPlan(organisation, 2027, ActionPlanStatus.Submitted);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingActionPlan(2028), Is.False);
        }

        [Test]
        public void ActionPlan_ThisYearAlreadyHasDraft_ShouldNotCheck()
        {
            SetToday(new DateTime(2028, 6, 1));
            Organisation organisation = BuildPrivateOrganisation();
            AddActionPlan(organisation, 2028, ActionPlanStatus.Draft);

            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingActionPlan(2028), Is.False);
        }

        [Test]
        public void ActionPlan_PreviousYearActionPlanWasOptional_ShouldNotCheck()
        {
            SetToday(new DateTime(2027, 6, 1));
            Organisation organisation = BuildPrivateOrganisation();

            // Action plans were optional for 2026 to 2027
            Assert.That(BuildViewModel(organisation).ShouldCheckReportingYearBeforeCreatingActionPlan(2027), Is.False);
        }

        #endregion

    }
}
