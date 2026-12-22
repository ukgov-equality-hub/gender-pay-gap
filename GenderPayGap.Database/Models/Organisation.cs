using GenderPayGap.Core;
using GenderPayGap.Extensions;

namespace GenderPayGap.Database
{
    public partial class Organisation
    {

        public Organisation()
        {
            OrganisationAddresses = new HashSet<OrganisationAddress>();
            OrganisationNames = new HashSet<OrganisationName>();
            OrganisationScopes = new HashSet<OrganisationScope>();
            OrganisationSicCodes = new HashSet<OrganisationSicCode>();
            OrganisationStatuses = new HashSet<OrganisationStatus>();
            Returns = new HashSet<Return>();
            ActionPlans = new HashSet<ActionPlan>();
            UserOrganisations = new HashSet<UserOrganisation>();
        }

        public long OrganisationId { get; set; }
        public string CompanyNumber { get; set; }
        public string OrganisationName { get; set; }
        public SectorTypes SectorType { get; set; }
        public OrganisationStatuses Status { get; set; }
        public DateTime StatusDate { get; set; } = VirtualDateTime.Now;
        public string StatusDetails { get; set; }
        public DateTime Created { get; set; } = VirtualDateTime.Now;
        public long? LatestPublicSectorTypeId { get; set; }

        public DateTime? LastCheckedAgainstCompaniesHouse { get; set; }
        public bool OptedOutFromCompaniesHouseUpdate { get; set; } = false;

        public virtual OrganisationPublicSectorType LatestPublicSectorType { get; set; }
        public virtual ICollection<OrganisationAddress> OrganisationAddresses { get; set; }
        public virtual ICollection<OrganisationName> OrganisationNames { get; set; }
        public virtual ICollection<OrganisationScope> OrganisationScopes { get; set; }
        public virtual ICollection<OrganisationSicCode> OrganisationSicCodes { get; set; }
        public virtual ICollection<OrganisationStatus> OrganisationStatuses { get; set; }
        public virtual ICollection<Return> Returns { get; set; }
        public virtual ICollection<ActionPlan> ActionPlans { get; set; }
        public virtual ICollection<UserOrganisation> UserOrganisations { get; set; }

    }
}
