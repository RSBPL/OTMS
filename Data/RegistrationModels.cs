namespace OTMS.Blazor.Data;

public sealed class RegistrationDonorInput
{
    public string Name { get; set; } = "";
    public string Uhid { get; set; } = "";
    public string Gender { get; set; } = "";
    public DateTime? DateOfBirth { get; set; }
    public string BloodGroup { get; set; } = "";
    public string Relationship { get; set; } = "";
    public string RelationshipName { get; set; } = "";
    public int BodyPartId { get; set; }
    public string BodyPart { get; set; } = "";
    public string FatherName { get; set; } = "";
    public string MobileNo { get; set; } = "";
    public string Address { get; set; } = "";
    public string Nationality { get; set; } = "Indian";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
    public string Email { get; set; } = "";
    public string Aadhaar { get; set; } = "";
    public string Pan { get; set; } = "";
    public string Passport { get; set; } = "";
    public string DrivingLicence { get; set; } = "";
    public string ElectionCard { get; set; } = "";
    public string ResidentialPhone { get; set; } = "";
    public string CorrespondenceAddress { get; set; } = "";
    public string CorrespondenceCountry { get; set; } = "";
    public string CorrespondenceState { get; set; } = "";
    public string CorrespondencePincode { get; set; } = "";
    public string Company { get; set; } = "";
    public string Designation { get; set; } = "";
    public string FirstYear { get; set; } = "";
    public string IncomeFirstYear { get; set; } = "";
    public string SecondYear { get; set; } = "";
    public string IncomeSecondYear { get; set; } = "";
    public string ThirdYear { get; set; } = "";
    public string IncomeThirdYear { get; set; } = "";
    public string LanguageKnown { get; set; } = "";
    public string ReasonToDonate { get; set; } = "";
}

public sealed class RegistrationKinInput
{
    public string Uhid { get; set; } = "";
    public string Name { get; set; } = "";
    public string Relationship { get; set; } = "";
    public string MobileNo { get; set; } = "";
    public string ResidentialPhone { get; set; } = "";
    public string Aadhaar { get; set; } = "";
    public string Pan { get; set; } = "";
    public string DrivingLicence { get; set; } = "";
    public string ElectionCard { get; set; } = "";
    public string Passport { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string Nationality { get; set; } = "Indian";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
}
