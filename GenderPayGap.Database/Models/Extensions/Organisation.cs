using System.Diagnostics;
using GenderPayGap.Core;
using GenderPayGap.Core.Helpers;
using GenderPayGap.Extensions;

namespace GenderPayGap.Database
{

    [Serializable]
    [DebuggerDisplay("{OrganisationName},{Status}")]
    public partial class Organisation
    {

        public void SetStatus(OrganisationStatuses status, long? byUserId = null, string details = null)
        {
            if (status == Status && details == StatusDetails)
            {
                return;
            }

            OrganisationStatuses.Add(
                new OrganisationStatus {
                    OrganisationId = OrganisationId,
                    Status = status,
                    StatusDate = VirtualDateTime.Now,
                    StatusDetails = details,
                    ByUserId = byUserId
                });
            Status = status;
            StatusDate = VirtualDateTime.Now;
            StatusDetails = details;
        }

        /// <summary>
        ///     Returns true if organisation has been made an orphan and is in scope
        /// </summary>
        public bool GetIsOrphan()
        {
            DateTime pinExpiresDate = VirtualDateTime.Now.AddDays(0 - Global.PinInPostExpiryDays);
            return Status == Core.OrganisationStatuses.Active
                   && (GetCurrentScope().ScopeStatus == ScopeStatuses.InScope || GetCurrentScope().ScopeStatus == ScopeStatuses.PresumedInScope)
                   && (UserOrganisations == null
                       || !UserOrganisations.Any(
                           uo => uo.HasBeenActivated()
                                 || uo.Method == RegistrationMethods.Manual
                                 || uo.Method == RegistrationMethods.PinInPost
                                 && uo.PINSentDate.HasValue
                                 && uo.PINSentDate.Value > pinExpiresDate));
        }

        public string GetSicSectorsString(DateTime? maxDate = null, string delimiter = ", ")
        {
            IEnumerable<OrganisationSicCode> organisationSicCodes = GetSicCodes(maxDate);
            IOrderedEnumerable<string> sicSectionDescriptions = organisationSicCodes.Select(s => s.SicCode.SicSection.Description.Trim())
                .Distinct()
                .OrderBy(s => s);
            return string.Join(delimiter, sicSectionDescriptions);
        }

        /// <summary>
        ///     Returns the latest SIC Codes before specified date/time
        /// </summary>
        /// <param name="maxDate">Ignore SIC codes changes after this date/time - if empty returns the latest SIC codes</param>
        /// <returns>The employer SIC codes</returns>
        public IEnumerable<OrganisationSicCode> GetSicCodes(DateTime? maxDate = null)
        {
            if (maxDate == null || maxDate.Value == DateTime.MinValue)
            {
                maxDate = SectorType.GetAccountingStartDate().AddYears(1);
            }

            return OrganisationSicCodes.Where(s => s.Created < maxDate.Value && (s.Retired == null || s.Retired.Value > maxDate.Value));
        }

        public SortedSet<int> GetSicCodeIds(DateTime? maxDate = null)
        {
            IEnumerable<OrganisationSicCode> organisationSicCodes = GetSicCodes(maxDate);

            var codes = new SortedSet<int>();
            foreach (OrganisationSicCode sicCode in organisationSicCodes)
            {
                codes.Add(sicCode.SicCodeId);
            }

            return codes;
        }

        public string GetSicCodeIdsString(DateTime? maxDate = null, string delimiter = ", ")
        {
            IEnumerable<int> sicCodeIds = GetSicCodes(maxDate).OrderBy(s => s.SicCodeId).Select(s => s.SicCodeId);
            return string.Join(delimiter, sicCodeIds);
        }

        public string GetSicSectionIdsString(DateTime? maxDate = null, string delimiter = ", ")
        {
            IEnumerable<OrganisationSicCode> organisationSicCodes = GetSicCodes(maxDate);
            IOrderedEnumerable<string> sicSectionIds = organisationSicCodes.Select(s => s.SicCode.SicSectionId).Distinct().OrderBy(s => s);
            return string.Join(delimiter, sicSectionIds);
        }

        #region Scope

        public IEnumerable<OrganisationScope> GetAllScopesForYear(int reportingYear)
        {
            return OrganisationScopes
                .Where(s => s.ReportingYear == reportingYear);
        }

        public IEnumerable<OrganisationScope> GetActiveScopesForYear(int reportingYear)
        {
            return GetAllScopesForYear(reportingYear)
                .Where(s => s.Status == ScopeRowStatuses.Active);
        }

        public OrganisationScope GetScopeForYear(int reportingYear)
        {
            return GetAllScopesForYear(reportingYear)
                .Where(s => s.Status == ScopeRowStatuses.Active)
                .OrderByDescending(s => s.ScopeStatusDate)
                .FirstOrDefault();
        }

        public OrganisationScope GetScopeForYearAsOfDate(int reportingYear, DateTime asOfDate)
        {
            return GetAllScopesForYear(reportingYear)
                .Where(s => s.ScopeStatusDate.Date <= asOfDate.Date)  // Use "X.Date <= Y.Date" to make sure we're not comparing times of day
                .OrderByDescending(s => s.ScopeStatusDate)
                .FirstOrDefault();
        }

        public OrganisationScope GetInitialScopeForYear(int reportingYear)
        {
            return GetAllScopesForYear(reportingYear)
                .OrderBy(s => s.ScopeStatusDate)
                .FirstOrDefault();
        }

        public ScopeStatuses GetScopeStatusForYear(int reportingYear)
        {
            OrganisationScope scope = GetScopeForYear(reportingYear);
            return scope == null ? ScopeStatuses.Unknown : scope.ScopeStatus;
        }

        public ScopeStatuses GetScopeStatusForYearAsOfDate(int reportingYear, DateTime asOfDate)
        {
            OrganisationScope scope = GetScopeForYearAsOfDate(reportingYear, asOfDate);
            return scope == null ? ScopeStatuses.Unknown : scope.ScopeStatus;
        }

        public OrganisationScope GetCurrentScope()
        {
            var accountingStartDate = SectorType.GetAccountingStartDate();

            return GetScopeForYear(accountingStartDate.Year);
        }

        /// <summary>
        ///     Returns the organisation's Sector (declared or presumed) for the given reporting year.
        ///     If there isn't one for that year (e.g. there's no Sector, or they skipped the question),
        ///     falls back to the Sector for the latest reporting year that has one.
        ///     Pass null to just get the latest Sector.
        ///     Returns null if the organisation has no Sector for any year (or skipped the question every year).
        /// </summary>
        public Sectors? GetSectorForYearOrLatest(int? reportingYear = null)
        {
            if (reportingYear.HasValue)
            {
                OrganisationScope scopeForYear = GetScopeForYear(reportingYear.Value);
                if (scopeForYear != null
                    && scopeForYear.SectorStatus != SectorStatuses.Skipped
                    && scopeForYear.Sector != null)
                {
                    return scopeForYear.Sector;
                }
            }

            return OrganisationScopes
                .Where(s => s.Status == ScopeRowStatuses.Active
                            && s.SectorStatus != SectorStatuses.Skipped
                            && s.Sector != null)
                .OrderByDescending(s => s.ReportingYear)
                .FirstOrDefault()
                ?.Sector;
        }

        public void SetScopeForYear(int reportingYear, ScopeStatuses newScope, string statusDetails, string reasonForChange = null, bool? haveReadGuidance = null)
        {
            OrganisationScope newOrganisationScope = CreateNewScopeForYear(reportingYear);
            
            newOrganisationScope.ScopeStatus = newScope;
            newOrganisationScope.StatusDetails = statusDetails;
            newOrganisationScope.Reason = reasonForChange;
            newOrganisationScope.ReadGuidance = haveReadGuidance;
        }

        public OrganisationScope CreateNewScopeForYear(int reportingYear)
        {
            OrganisationScope currentScope = GetScopeForYear(reportingYear);
            
            // Retire old OrganisationScopes
            foreach (OrganisationScope oldOrganisationScope in GetAllScopesForYear(reportingYear))
            {
                oldOrganisationScope.Status = ScopeRowStatuses.Retired;
            }

            // Add new OrganisationScope
            var newOrganisationScope = new OrganisationScope {
                OrganisationId = OrganisationId,
                ReportingYear = reportingYear,
                Status = ScopeRowStatuses.Active,
                
                ScopeStatus = ScopeStatuses.Unknown,
                SectorStatus = SectorStatuses.Presumed,
            };

            if (currentScope != null)
            {
                newOrganisationScope.ScopeStatus = currentScope.ScopeStatus;
                newOrganisationScope.StatusDetails = currentScope.StatusDetails;
                newOrganisationScope.Reason = currentScope.Reason;
                newOrganisationScope.ReadGuidance = currentScope.ReadGuidance;
                
                newOrganisationScope.NumberOfEmployees = currentScope.NumberOfEmployees;
                newOrganisationScope.NumberOfEmployeesSkipped = currentScope.NumberOfEmployeesSkipped;
                
                newOrganisationScope.Sector = currentScope.Sector;
                newOrganisationScope.SectorStatus = currentScope.SectorStatus;
            }
            else
            {
                OrganisationScope previousYearScope = GetScopeForYear(reportingYear - 1);
                if (previousYearScope != null)
                {
                    newOrganisationScope.Sector = previousYearScope.Sector;
                    newOrganisationScope.SectorStatus = SectorStatuses.Presumed;
                }
            }

            OrganisationScopes.Add(newOrganisationScope);

            return newOrganisationScope;
        }

        #endregion

        #region Returns

        public IEnumerable<Return> GetAllReturnsForYear(int reportingYear)
        {
            return Returns
                .Where(r => r.ReportingYear == reportingYear);
        }

        public IEnumerable<Return> GetSubmittedReturnsForYear(int reportingYear)
        {
            return GetAllReturnsForYear(reportingYear)
                .Where(r => r.Status == ReturnStatuses.Submitted);
        }

        public IEnumerable<Return> GetSubmittedReports()
        {
            return Returns
                .Where(r => r.Status == ReturnStatuses.Submitted)
                .OrderByDescending(r => r.ReportingYear);
        }

        public Return GetLatestReturn()
        {
            return Returns
                .Where(r => r.Status == ReturnStatuses.Submitted)
                .OrderByDescending(r => r.ReportingYear)
                .FirstOrDefault();
        }

        public Return GetReturn(int year = 0)
        {
            return GetSubmittedReturnsForYear(year)
                .OrderByDescending(r => r.StatusDate)
                .FirstOrDefault();
        }

        public Return GetReturnForYearAsOfDate(int reportingYear, DateTime asOfDate)
        {
            return GetAllReturnsForYear(reportingYear)
                .Where(r => r.Status == ReturnStatuses.Submitted || r.Status == ReturnStatuses.Retired)
                .Where(r => r.Modified.Date <= asOfDate.Date)  // Use "X.Date <= Y.Date" to make sure we're not comparing times of day
                .OrderByDescending(r => r.Modified)
                .FirstOrDefault();
        }

        public bool HasSubmittedReturn(int reportingYear)
        {
            return GetSubmittedReturnsForYear(reportingYear).Any();
        }

        public bool HadSubmittedReturnAsOfDate(int reportingYear, DateTime asOfDate)
        {
            return GetReturnForYearAsOfDate(reportingYear, asOfDate) != null;
        }

        public DateTime? GetLatestGpgReturnSubmittedDateWithMaterialChanges(int reportingYear)
        {
            List<Return> submittedAndRetiredReturnsForYear =
                Returns
                    .Where(r => r.ReportingYear == reportingYear)
                    .Where(r => r.Status == ReturnStatuses.Submitted || r.Status == ReturnStatuses.Retired)
                    .OrderBy(r => r.Modified)
                    .ToList();

            Return previousReturn = null;
            Return latestReturnWithMaterialChanges = null;

            foreach (Return thisReturn in submittedAndRetiredReturnsForYear)
            {
                if (DoesReturnMakeAMaterialChange(thisReturn, previousReturn))
                {
                    latestReturnWithMaterialChanges = thisReturn;
                }
                
                previousReturn = thisReturn;
            }
            
            return latestReturnWithMaterialChanges?.Modified;
        }

        private bool DoesReturnMakeAMaterialChange(Return thisReturn, Return previousReturn)
        {
            if (previousReturn == null)
            {
                // If this is the first Return of the year, then it must include a material change (figures)
                return true;
            }

            bool isMaterialChange =
                thisReturn.DiffMeanHourlyPayPercent != previousReturn.DiffMeanHourlyPayPercent
                || thisReturn.DiffMedianHourlyPercent != previousReturn.DiffMedianHourlyPercent

                || thisReturn.DiffMeanBonusPercent != previousReturn.DiffMeanBonusPercent
                || thisReturn.DiffMedianBonusPercent != previousReturn.DiffMedianBonusPercent
                || thisReturn.MaleMedianBonusPayPercent != previousReturn.MaleMedianBonusPayPercent
                || thisReturn.FemaleMedianBonusPayPercent != previousReturn.FemaleMedianBonusPayPercent

                || thisReturn.MaleLowerPayBand != previousReturn.MaleLowerPayBand
                || thisReturn.FemaleLowerPayBand != previousReturn.FemaleLowerPayBand
                || thisReturn.MaleMiddlePayBand != previousReturn.MaleMiddlePayBand
                || thisReturn.FemaleMiddlePayBand != previousReturn.FemaleMiddlePayBand
                || thisReturn.MaleUpperPayBand != previousReturn.MaleUpperPayBand
                || thisReturn.FemaleUpperPayBand != previousReturn.FemaleUpperPayBand
                || thisReturn.MaleUpperQuartilePayBand != previousReturn.MaleUpperQuartilePayBand
                || thisReturn.FemaleUpperQuartilePayBand != previousReturn.FemaleUpperQuartilePayBand;

            return isMaterialChange;
        }
        
        #endregion
        
        /// <summary>
        ///     Returns the latest organisation name before specified date/time
        /// </summary>
        /// <param name="maxDate">Ignore name changes after this date/time - if empty returns the latest name</param>
        /// <returns>The name of the organisation</returns>
        public OrganisationName GetName(DateTime? maxDate = null)
        {
            if (maxDate == null || maxDate.Value == DateTime.MinValue)
            {
                maxDate = SectorType.GetAccountingStartDate().AddYears(1);
            }

            return OrganisationNames.Where(n => n.Created < maxDate.Value).OrderByDescending(n => n.Created).FirstOrDefault();
        }

        public OrganisationAddress GetLatestAddress()
        {
            return OrganisationAddresses
                .OrderByDescending(add => add.Created)
                .FirstOrDefault();
        }

        public override bool Equals(object obj)
        {
            // Check for null values and compare run-time types.
            if (obj == null || GetType() != obj.GetType())
            {
                return false;
            }

            var target = (Organisation) obj;
            return OrganisationId == target.OrganisationId;
        }

        public override int GetHashCode()
        {
            return OrganisationId.GetHashCode();
        }

        public bool IsSearchable()
        {
            return Status == Core.OrganisationStatuses.Active || Status == Core.OrganisationStatuses.Retired;
        }

        public override string ToString()
        {
            return $"name:{OrganisationName}";
        }

        public OrganisationStatuses GetStatusAsOfDate(DateTime asOfDate)
        {
            OrganisationStatus mostRecentStatusBeforeDate = OrganisationStatuses
                .Where(os => os.StatusDate <= asOfDate)
                .OrderByDescending(os => os.StatusDate)
                .FirstOrDefault(); // We use FirstOrDefault because this list might be empty (for dates before the organisation was created)

            if (mostRecentStatusBeforeDate != null)
            {
                return mostRecentStatusBeforeDate.Status;
            }

            // If we don't have a status for this date (e.g. a date before the organisation was created) then use Unknown
            return Core.OrganisationStatuses.Unknown;
        }

        public ActionPlan GetLatestDraftActionPlan(int reportingYear) => GetLatestActionPlan(reportingYear, ActionPlanStatus.Draft);

        public ActionPlan GetLatestSubmittedActionPlan(int reportingYear) => GetLatestActionPlan(reportingYear, ActionPlanStatus.Submitted);

        public ActionPlan GetLatestSubmittedOrDraftActionPlan(int reportingYear) => GetLatestActionPlan(reportingYear, ActionPlanStatus.Draft, ActionPlanStatus.Submitted);

        private ActionPlan GetLatestActionPlan(int reportingYear, params ActionPlanStatus[] statuses)
        {
            return ActionPlans
                .Where(ap => ap.ReportingYear == reportingYear)
                .Where(ap => statuses.Contains(ap.Status))
                .OrderByDescending(ap => ap.DraftCreatedDate)
                .FirstOrDefault();
        }

        public bool HasSubmittedAnyActionPlans()
        {
            return ActionPlans.Any(ap => ap.Status == ActionPlanStatus.Submitted);
        }
        
        public ActionPlan GetLatestSubmittedActionPlanForAnyYear()
        {
            return ActionPlans
                .Where(ap => ap.Status == ActionPlanStatus.Submitted)
                .OrderByDescending(ap => ap.ReportingYear)
                .ThenByDescending(ap => ap.DraftCreatedDate)
                .FirstOrDefault();
        }

    }
}
