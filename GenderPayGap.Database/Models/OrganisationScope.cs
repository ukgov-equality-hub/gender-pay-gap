using GenderPayGap.Core;
using GenderPayGap.Extensions;

namespace GenderPayGap.Database;

public class OrganisationScope
{

    #region IDs (to identify the row in the database)
    public long OrganisationScopeId { get; set; }
    public long OrganisationId { get; set; }
    public int ReportingYear;
    #endregion

    #region The status of this row in the database (and when it was created)
    public ScopeRowStatuses Status { get; set; }
    public DateTime ScopeStatusDate { get; set; } = VirtualDateTime.Now;
    #endregion

    #region Scope information (Scope Status, Read Guidance, Reason, Details)
    public ScopeStatuses ScopeStatus { get; set; }
    public bool? ReadGuidance { get; set; }
    public string Reason { get; set; }
    public string StatusDetails { get; set; }
    #endregion

    #region Sector information
    public Sectors? Sector { get; set; }
    public SectorStatuses SectorStatus { get; set; }
    #endregion

    #region Number of employees
    public int? NumberOfEmployees { get; set; }
    public bool NumberOfEmployeesSkipped { get; set; }
    #endregion
    
    public virtual Organisation Organisation { get; set; }

    public bool IsInScopeVariant()
    {
        return ScopeStatus.IsInScopeVariant();
    }

    public bool IsScopePresumed()
    {
        return ScopeStatus.IsScopePresumed();
    }
    public bool IsScopeDeclared()
    {
        return ScopeStatus.IsScopeDeclared();
    }
        
}