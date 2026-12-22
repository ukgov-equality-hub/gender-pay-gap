using GenderPayGap.Core;

namespace GenderPayGap.Database.Models
{
    public class DraftReturn
    {

        public long DraftReturnId { get; set; }

        public long OrganisationId { get; set; }
        public int SnapshotYear { get; set; }


        public decimal? DiffMeanHourlyPayPercent { get; set; }
        public decimal? DiffMedianHourlyPercent { get; set; }

        public decimal? DiffMeanBonusPercent { get; set; }
        public decimal? DiffMedianBonusPercent { get; set; }
        public decimal? MaleMedianBonusPayPercent { get; set; }
        public decimal? FemaleMedianBonusPayPercent { get; set; }

        public decimal? MaleLowerPayBand { get; set; }
        public decimal? FemaleLowerPayBand { get; set; }
        public decimal? MaleMiddlePayBand { get; set; }
        public decimal? FemaleMiddlePayBand { get; set; }
        public decimal? MaleUpperPayBand { get; set; }
        public decimal? FemaleUpperPayBand { get; set; }
        public decimal? MaleUpperQuartilePayBand { get; set; }
        public decimal? FemaleUpperQuartilePayBand { get; set; }

        public string JobTitle { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }

        public OrganisationSizes? OrganisationSize { get; set; }

        public string CompanyLinkToGPGInfo { get; set; }

        public bool OptedOutOfReportingPayQuarters { get; set; }
        
        public DateTime Modified { get; set; }

        public bool IsEmpty()
        {
            return
                DiffMeanHourlyPayPercent == null
                && DiffMedianHourlyPercent == null

                && MaleMedianBonusPayPercent == null
                && FemaleMedianBonusPayPercent == null
                && DiffMeanBonusPercent == null
                && DiffMedianBonusPercent == null

                && MaleLowerPayBand == null
                && FemaleLowerPayBand == null
                && MaleMiddlePayBand == null
                && FemaleMiddlePayBand == null
                && MaleUpperPayBand == null
                && FemaleUpperPayBand == null
                && MaleUpperQuartilePayBand == null
                && FemaleUpperQuartilePayBand == null

                && string.IsNullOrWhiteSpace(FirstName)
                && string.IsNullOrWhiteSpace(LastName)
                && string.IsNullOrWhiteSpace(JobTitle)

                && OrganisationSize == null

                && string.IsNullOrWhiteSpace(CompanyLinkToGPGInfo)
                ;
        }

        public bool IsSameAsSubmittedReturn(Return submittedReturn)
        {
            return
                submittedReturn != null

                && DiffMeanHourlyPayPercent == submittedReturn.DiffMeanHourlyPayPercent
                && DiffMedianHourlyPercent == submittedReturn.DiffMedianHourlyPercent

                && DiffMeanBonusPercent == submittedReturn.DiffMeanBonusPercent
                && DiffMedianBonusPercent == submittedReturn.DiffMedianBonusPercent
                && MaleMedianBonusPayPercent == submittedReturn.MaleMedianBonusPayPercent
                && FemaleMedianBonusPayPercent == submittedReturn.FemaleMedianBonusPayPercent

                && MaleLowerPayBand == submittedReturn.MaleLowerPayBand
                && FemaleLowerPayBand == submittedReturn.FemaleLowerPayBand
                && MaleMiddlePayBand == submittedReturn.MaleMiddlePayBand
                && FemaleMiddlePayBand == submittedReturn.FemaleMiddlePayBand
                && MaleUpperPayBand == submittedReturn.MaleUpperPayBand
                && FemaleUpperPayBand == submittedReturn.FemaleUpperPayBand
                && MaleUpperQuartilePayBand == submittedReturn.MaleUpperQuartilePayBand
                && FemaleUpperQuartilePayBand == submittedReturn.FemaleUpperQuartilePayBand

                && FirstName == submittedReturn.FirstName
                && LastName == submittedReturn.LastName
                && JobTitle == submittedReturn.JobTitle

                && OrganisationSize == submittedReturn.OrganisationSize

                && CompanyLinkToGPGInfo == submittedReturn.CompanyLinkToGPGInfo

                && OptedOutOfReportingPayQuarters == submittedReturn.OptedOutOfReportingPayQuarters;
        }

    }
}
