using GenderPayGap.Core;
using GenderPayGap.Database;
using GovUkDesignSystemDotNet;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GenderPayGap.WebUI.Models.AddOrganisation
{
    public class AddOrganisationManualViewModel 
    {

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public List<SicSection> SicSections { get; set; }

        [BindNever /* Output Only - only used for sending data from the Controller to the View */]
        public List<SicCode> SelectedSicCodes { get; set; }

        // This is a bool? (nullable) because it makes for better "Back" links
        //   e.g. in Views/AddOrganisation/Search.cshtml, we create a new AddOrganisationChooseSectorViewModel,
        //   but we only want to pass the Sector back to the previous page (we haven't specified a value for Validate)
        public bool? Validate { get; set; }

        // This is a bool? (nullable) because it makes for better "Back" and "edit" links
        //   e.g. in Views/AddOrganisation/Search.cshtml, we create a new AddOrganisationChooseSectorViewModel,
        //   but we only want to pass the Sector back to the previous page (we haven't specified a value for Validate)
        public bool? Editing { get; set; }

        public AddOrganisationSector? Sector { get; set; }

        public string Query { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Employer name", NameWithinSentence = "employer name")]
        public string OrganisationName { get; set; }

        // Only set when the user chose a company from Companies House that doesn't have an address
        //   (in which case, the name and company number come from Companies House and the user can't edit them)
        public string CompanyNumber { get; set; }

        [GovUkValidateCharacterCount(Limit = 30, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "PO Box", NameWithinSentence = "PO Box")]
        public string PoBox { get; set; }
        
        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Address line", NameWithinSentence = "address line")]
        public string Address1 { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Address line", NameWithinSentence = "address line")]
        public string Address2 { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Address line", NameWithinSentence = "address line")]
        public string Address3 { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Town or city", NameWithinSentence = "town or city")]
        public string TownCity { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "County", NameWithinSentence = "county")]
        public string County { get; set; }

        [GovUkValidateCharacterCount(Limit = 100, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Country", NameWithinSentence = "country")]
        public string Country { get; set; }

        [GovUkValidateCharacterCount(Limit = 20, Units = CharacterCountMaxLengthUnit.Characters, NameAtStartOfSentence = "Postcode", NameWithinSentence = "postcode")]
        public string PostCode { get; set; }

        public AddOrganisationIsUkAddress? IsUkAddress { get; set; }

        public List<int> SicCodes { get; set; }

        public SectorTypes GetSectorType()
        {
            switch (Sector)
            {
                case AddOrganisationSector.Public:
                    return SectorTypes.Public;
                case AddOrganisationSector.Private:
                    return SectorTypes.Private;
                case null:
                    return SectorTypes.Unknown;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        public bool? GetIsUkAddressAsBoolean()
        {
            switch (IsUkAddress)
            {
                case AddOrganisationIsUkAddress.Yes:
                    return true;
                case AddOrganisationIsUkAddress.No:
                    return false;
                case null:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

    }
}
