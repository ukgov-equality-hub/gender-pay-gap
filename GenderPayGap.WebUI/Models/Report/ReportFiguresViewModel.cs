using System.ComponentModel.DataAnnotations;
using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.Report
{
    public class ReportFiguresViewModel
    {

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public Organisation Organisation { get; set; }
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public int ReportingYear { get; set; }
        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public bool IsEditingSubmittedReturn { get; set; }
        public bool IsEditingForTheFirstTime { get; set; }
        
        public DateTime SnapshotDate { get; set; }
        
        public bool OptedOutOfReportingPayQuarters { get; set; }
        public bool PayQuartilesRequired => !OptedOutOfReportingPayQuarters;

        #region Bonus Pay

        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Females who received bonus pay")]
        [GovUkValidateRequired(ErrorMessageIfMissing = "Females who received bonus pay is required")]
        [GovUkValidateDecimal("Females who received bonus pay", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? FemaleBonusPayPercent { get; set; }

        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Males who received bonus pay")]
        [GovUkValidateRequired(ErrorMessageIfMissing = "Males who received bonus pay is required")]
        [GovUkValidateDecimal("Males who received bonus pay", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? MaleBonusPayPercent { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Difference in bonus pay (mean)")]
        [GovUkValidateDecimal("Difference in bonus pay (mean)", MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? DiffMeanBonusPercent { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Difference in bonus pay (median)")]
        [GovUkValidateDecimal("Difference in bonus pay (median)", MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? DiffMedianBonusPercent { get; set; }

        #endregion

        #region Pay Quartile

        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Male employees in upper quarter")]
        [GovUkValidateDecimal("Male employees in upper quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Male employees in upper quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? MaleUpperPayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Female employees in upper quarter")]
        [GovUkValidateDecimal("Female employees in upper quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Female employees in upper quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? FemaleUpperPayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Male employees in upper-middle quarter")]
        [GovUkValidateDecimal("Male employees in upper-middle quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Male employees in upper-middle quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? MaleUpperMiddlePayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Female employees in upper-middle quarter")]
        [GovUkValidateDecimal("Female employees in upper-middle quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Female employees in upper-middle quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? FemaleUpperMiddlePayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Male employees in lower-middle quarter")]
        [GovUkValidateDecimal("Male employees in lower-middle quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Male employees in lower-middle quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? MaleLowerMiddlePayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Female employees in lower-middle quarter")]
        [GovUkValidateDecimal("Female employees in lower-middle quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Female employees in lower-middle quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? FemaleLowerMiddlePayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Male employees in lower quarter")]
        [GovUkValidateDecimal("Male employees in lower quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Male employees in lower quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? MaleLowerPayBand { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Female employees in lower quarter")]
        [GovUkValidateDecimal("Female employees in lower quarter", MinimumValue = 0, MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [GovUkValidateRequiredIf(IsRequiredPropertyName = nameof(PayQuartilesRequired), ErrorMessageIfMissing = "Female employees in lower quarter is required")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? FemaleLowerPayBand { get; set; }

        #endregion

        #region Hourly Pay

        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Difference in hourly pay (mean)")]
        [GovUkValidateRequired(ErrorMessageIfMissing = "Difference in hourly pay (mean) is required")]
        [GovUkValidateDecimal("Difference in hourly pay (mean)", MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? DiffMeanHourlyPayPercent { get; set; }
        
        [ModelBinder<GovUkOptionalDecimalBinder>]
        [GovUkOptionalDecimalErrorText(nameAtStartOfSentence: "Difference in hourly pay (median)")]
        [GovUkValidateRequired(ErrorMessageIfMissing = "Difference in hourly pay (median) is required")]
        [GovUkValidateDecimal("Difference in hourly pay (median)", MaximumValue = 100, MaximumDecimalPlaces = 1)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:0.#}")]
        public decimal? DiffMedianHourlyPercent { get; set; }

        #endregion
        
    }
}
