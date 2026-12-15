namespace OTMS.Blazor.Data;

/// <summary>
/// One checklist row of a physical documents verification form.
/// Column is the table column and stored procedure parameter that holds the answer.
/// </summary>
public sealed class ChecklistItem
{
    public string Column { get; init; } = "";
    public string Label { get; init; } = "";
    public bool AllowNa { get; init; } = true;
}

/// <summary>One physical documents verification form (a legacy FillVerificationForm.aspx tab).</summary>
public sealed class ChecklistForm
{
    public string Name { get; init; } = "";
    public string Title { get; init; } = "";
    public string SaveProcedure { get; init; } = "";
    public string DocumentsColumn { get; init; } = "";
    public List<ChecklistItem> Items { get; init; } = new();
}

/// <summary>
/// The seven checklists of the legacy page, with the legacy item text and column order.
/// </summary>
public static class ChecklistForms
{
    public static readonly ChecklistForm RelatedGeneticallyIndian = new()
    {
        Name = "tabRelatedGeneticallyIndian",
        Title = "Check List for Indian Nationals - Related Genetically",
        SaveProcedure = "spSaveCheckListForIndianNationalsRelatedGenetically",
        DocumentsColumn = "DocumentaryEvidenceRelationshipDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "BriefHistoryOfPatient", Label = "4. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryEvidenceRelationship", Label = "5. Documentary evidence of relationship i.e. relevant birth certificates, marriage certificates, other relationship certificate from Tehsildar or Sarpanch of the Panchayat, or similar other identity certificates like Electors Photo Identity Card or Adhar Card between recipient, donor and next of kin of donor; and", AllowNa = true },
            new() { Column = "DocumentaryEvidenceIdentity", Label = "6. Documentary evidence of identity and residence of the recipient, prospective donor, and near relative i.e. Ration Card, or Voters Identity Card or Passport or Driving Licience or PAN Card or Bank Account and family photograpgh depicting the proposed donor and the proposed recipient along with another near relative, similar other identity certificates like Adhar Card (issued by Unique Identification Authority of India)/Family album", AllowNa = true },
            new() { Column = "ConsentAffidavit", Label = "7. Consent affidavit of next of kin (mother/father/son/daughter/brother/sister/husband/guardian) of donor with ID proof along with attested photograph, If the donor is married, aditional consent of spouse required", AllowNa = true },
            new() { Column = "DonorAffidavit", Label = "8. Donor affidavit on stamp paper along with attested photo pasted on the affidavit signed by Notary Public (if unmarried, please mention it in the affidavit)", AllowNa = true },
            new() { Column = "RecipientAffidavit", Label = "9. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public (if unmarried, please mention in the affidavit)", AllowNa = true },
            new() { Column = "PsychiatryClearance", Label = "10. Psychiatry clearance of donor by the Psychiatrist", AllowNa = true },
            new() { Column = "ProofOfIncomeOfRecipient", Label = "11. Proof of income of recipient and donor for 3 years (copy of ITR, salary slip/bank Statements, Income certificate from concerned Tehsildar)", AllowNa = true },
            new() { Column = "DulyCompletedForm1", Label = "12. Duly completed Form-1 by the donor and attested by Notary Public", AllowNa = true },
            new() { Column = "Form4Certification", Label = "13. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form5Certification", Label = "14. Form-5 for certification of genetic relationship of living donor with recipien (HLA/DNA) applicable, signed by the Consultant/Incharge of HLA/DNA laboratory", AllowNa = true },
            new() { Column = "Form11ApplictionApprovalTransplantation", Label = "15. Form-11- Application for approval of transplantation from living donor (to be completed by the proposed recipient and the proposed living donor)", AllowNa = true },
            new() { Column = "FamilyTree", Label = "16. Family tree of recipient and donor i) Age ii) Blood group of immediate family members done at the hospital, if possible duly signed by the informant", AllowNa = true },
            new() { Column = "RecentPassport", Label = "17. Recent passport size photographs of donor and recipient", AllowNa = true },
            new() { Column = "BloodGroupRecipientDonor", Label = "18. Blood Group reports of recipient and donor from the hospital", AllowNa = true },
        }
    };

    public static readonly ChecklistForm SpousalDonorIndian = new()
    {
        Name = "tabSpousalDonorIndian",
        Title = "Check List for Indian Nationals - Spousal Donor",
        SaveProcedure = "spSaveCheckListForIndianNationalsSpousalDonor",
        DocumentsColumn = "DocumentaryEvidenceRelationshipDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "BriefHistoryOfPatient", Label = "4. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryEvidenceRelationship", Label = "5. Documentary evidence of relationship i.e. Passport/relevant birth certificates, marriage certificates, other relationship certificate from Tehsildar or Sub-Divisional Magistrate or Metropolitan Magistrate Or Sarpanch of the Panchayat, or similar other identity certificates lile Electors Photo Identity Card or Adhar Card between recipient, donor and next of kin of donor; and", AllowNa = true },
            new() { Column = "DocumentaryEvidenceIdentity", Label = "6. Documentary evidence of identity and residence of the recipient, prospective donor, and near relative i.e. Ration/Consumer Card, or Voters Identity Card or Passport or Driving Licience or PAN Card or Bank account and family photograph depicting the proposed donor and the proposed recipient along with another near relative, similar identity certificates like Adhar Card(Unique Indentification Authority of India)", AllowNa = true },
            new() { Column = "MarriageCertificate", Label = "7. The following documents are necessary for spousal donor: a. Marriage certificate from Registrar of Marriage OR", AllowNa = true },
            new() { Column = "AffidavitOfNearRelative", Label = "b. An affidavit of \"near relative\" confirming the status of marriage to be sworn before Class-I Magistrate/Notary Public along with photographs, Marriage Album and Family Photographs", AllowNa = true },
            new() { Column = "LetterHeadFactumAndStatusOfMarriage", Label = "c. Letter from head of Gram Panchayat/Tehsildar/Block Development Officeer/' Member of Legislative Assembly/Member of Legislative Counsil(MLC)/Member of Parliament with seal certifying factum and status of marriage", AllowNa = true },
            new() { Column = "OtherCredibleEvidence", Label = "d. Other credible evidence (Information on number and age of children, Birth certificate of children containing the particulars of th parents", AllowNa = true },
            new() { Column = "ConsentAffidavit", Label = "8. Consent affidavit of next of kin (mother/father/brother/sister/son/daugher/guardian/) of donor with ID proof along with attested photographs", AllowNa = true },
            new() { Column = "HLARecipientDonorChild", Label = "9. HLA between recipient, donor and child", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaper", Label = "10. Donor affidavit on stamp paper along with attested photo pasted on the affidavit signed by Notary Public", AllowNa = true },
            new() { Column = "RecipientAffidavitOnStampPaper", Label = "11. Recipient affidavit on stamp paper mentioning the reason of appearance in the authorization committee signed by Notary Public", AllowNa = true },
            new() { Column = "PsychiatryClearanceOfDonor", Label = "12. Psychiatry clearance of donor by the Indraprastha Apollo Hospital (IAH) Psychiatrist", AllowNa = true },
            new() { Column = "ProofOfIncomeOfRecipientAndDonor", Label = "13. Proof of income of recipient and donor for 3 years (copy of ITR, salary slip/bank Statements, Income certificate from concerned Tehsildar)", AllowNa = true },
            new() { Column = "DulyCompletedForm2ByDonor", Label = "14. Duly completed Form-2 by the spousal donor and attested by Notary Public", AllowNa = true },
            new() { Column = "Form4ForCertificationOfMedicalFitness", Label = "15. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form6ForDonor", Label = "16. Form-6 for spousal living donor", AllowNa = true },
            new() { Column = "Form11ApplictionForApprovalForTransplantation", Label = "17. Form-11- Application for approval of transplantation from living donor", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonor", Label = "18. Family tree of recipient and donor i) Age ii) Blood group of immediate family members done at the hospital, iii) Reasons for non suitability of family members as donor iv) Duly signed by informant", AllowNa = true },
            new() { Column = "RecentPassportSizeOfDonorAndRecipient", Label = "19. Recent passport size photographs of donor and recipient", AllowNa = true },
            new() { Column = "BloodGroupReportOfRecipientAndDonor", Label = "20. Blood Group reports of recipient and donor from the hospital", AllowNa = true },
        }
    };

    public static readonly ChecklistForm UnrelatedIndian = new()
    {
        Name = "tabUnrelatedIndian",
        Title = "Check List for Indian Nationals - Unrelated",
        SaveProcedure = "spSaveCheckListForIndianNationalsUnrelated",
        DocumentsColumn = "DocumentaryEvidenceOfIdentityDocument",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "BriefHistoryOfPatient", Label = "4. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryEvidenceOfIdentity", Label = "5. Documentary evidence of identity and residence of the proposed donor and recipient i.e. Ration card/ Consumer card/Voter ID card /Passport/ Driving License / PAN card/Aadhar Card / other proof of identity and address/ Family Photographs/Album", AllowNa = true },
            new() { Column = "ProofOfIncomeOfRecipeint", Label = "6. Proof of income of recipient and donor for 3 years (copy of ITR, salary slip/bank details, Income certificate from concerned Tehsildar)", AllowNa = true },
            new() { Column = "AnExplanationOfTheLinkBetweenDonorRecipient", Label = "a. An explanation of the link between the donor and the recipient and the Circumstances which led to the offer being made", AllowNa = true },
            new() { Column = "DocumentForReasonWhyTheDonorWishedToDonate", Label = "b. Document for reasons why the donor wished to donate", AllowNa = true },
            new() { Column = "DocumentaryEvidenceOfTheLinkLivedTogether", Label = "c. Documentary evidence of the link, e.g. proof that they have lived together etc.", AllowNa = true },
            new() { Column = "OldPhotographShowingTheDonorAndRecipeintTogether", Label = "d. Old photographs showing the donor and recipient together", AllowNa = true },
            new() { Column = "ConsentWithIdProofOfSpouseParentSiblingGuardianNextOfKin", Label = "8. Consent with ID proof of spouse /parents/siblings/guardian/next of kin of donor with photograph", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaperAlongwithAttestedPhoto", Label = "9. Donor affidavit on stamp paper along with attested photo pasted on the affidavit signed By Notary Public (if unmarried, please mention it in the affidavit)", AllowNa = true },
            new() { Column = "RecipientAffidavitMentioningTheReasonOfApperanceInTheAuthorizationComitte", Label = "10. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public (if unmarried, please mention it in the affidavit)", AllowNa = true },
            new() { Column = "PsyClearanceOfDonorByTheIndraprasthaApolloHospital", Label = "11. Psychiatry clearance of donor by the Indraprastha Apollo Hospital Psychiatrist", AllowNa = true },
            new() { Column = "DulyCompletedForm3ByTheDonor", Label = "12. Duly completed Form-3 by the donor other than near relative", AllowNa = true },
            new() { Column = "Form4ForCertifationOfMedicalFitnessOfTheDonor", Label = "13. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form5ForCertificationOfGeneticRelationship", Label = "14. Form-5 for certification of genetic relationship of living donor with recipient (HLA/DNA) applicable, signed by the Consultant/Incharge of HLA/DNA laboratory", AllowNa = true },
            new() { Column = "Form11ApplicationForApprovalOfTransplantation", Label = "15. Form-11- Application for approval of transplantation from living donor (to be completed by the proposed recipient and the proposed living donor)", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonorUnrelated", Label = "16. Family tree of recipient and donor i) Age ii) Blood group of immediate family members (IAH ) iii) Reasons for non suitability as donor iv) Duly signed by the informant", AllowNa = true },
            new() { Column = "VerificationCertificateInRespectOfDomicile", Label = "17. Verification Certificate in respect of domicile status of recipient and/or donor (To be issued by Tehsildar or any other authorized officer for the purpose) as prescribed in Form-20", AllowNa = true },
            new() { Column = "PoliceVerificationOfDonorAndRecipint", Label = "18. Police verification of donor and recipient required if both of them belongs to Delhi or any one of them belong to Delhi", AllowNa = true },
            new() { Column = "RecipientProforma", Label = "19. Recipient proforma (reason for near relatives and spouse not becoming a donor, along with supportive document)", AllowNa = true },
            new() { Column = "DonorProforma", Label = "20. Donor proforma", AllowNa = true },
            new() { Column = "RecentPassportSizePhotograpthOfDonorAndRepient", Label = "21. Recent passport size photographs of donor and recipient", AllowNa = true },
        }
    };

    public static readonly ChecklistForm SwapDonationIndian = new()
    {
        Name = "tabSwapDonationIndian",
        Title = "Check List for Indian Nationals - Swap Donation",
        SaveProcedure = "spSaveCheckListForIndianNationalsSwapDonation",
        DocumentsColumn = "DocumentaryEvidenceOfIdentityDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "BriefHistoryOfPatient", Label = "4. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "LetterHeadBySergeonAndPhysician", Label = "5. A letter by the Surgeon and Physician to the Authorisation Committee stating the reasons for swap donation", AllowNa = true },
            new() { Column = "JointApplicationForSwapDonation", Label = "6. A joint application requesting for swap donation by both the recipients and donors addressed to the Consultant", AllowNa = true },
            new() { Column = "AnAgreementOnStampBetweenRecipientAndDonor", Label = "7. An agreement on stamp paper (Rs.100/-) between both the recipients and donors", AllowNa = true },
            new() { Column = "DocumentaryEvidenceOfIdentity", Label = "8. Documentary evidence of identity and residence of the proposed donors and recipients i.e. Aadhar Card/ Voter ID card / Ration card/ /Passport / Driving License / PAN card/ /Bank Account/ Government identity card or any other acceptable proof of identity and address like certificate along with attested photographs from Superintendent of police/ District magistrate / Deputy Commissioner of their area", AllowNa = true },
            new() { Column = "DocumentaryEvidenceOfRelationship", Label = "9. Documentary evidence of relationship i.e. birth certificate / marriage certificate / Certificate from Sub Divisional Magistrate/Metropolitan Magistrate/Sarpanch or the Panchayat /Family photographs depicting the proposed donor and proposed recipient along with another near relative /Album", AllowNa = true },
            new() { Column = "InCaseOfMarriedCouple", Label = "10. In case of married couple", AllowNa = true },
            new() { Column = "MarriageCertificateNearRelative", Label = "a. Marriage certificate or an affidavit of “near relative” confirming the status of marriage to be sworn before Class –I Magistrate/ Notary Public or any other credible evidence", AllowNa = true },
            new() { Column = "MarriagePhotograph", Label = "b. Marriage photograph", AllowNa = true },
            new() { Column = "InformationOnTheNumberAndAgeOfChildren", Label = "c. Information on the number and age of children", AllowNa = true },
            new() { Column = "BirthCertificateOfChildren", Label = "d. Birth certificate of children containing the particulars of the parents", AllowNa = true },
            new() { Column = "SchollCertificateOfChildren", Label = "e. School Certificate of children", AllowNa = true },
            new() { Column = "FamilyPhotographAlbum", Label = "f. Family photographs in the form of Album depicting the entire immediate Family members", AllowNa = true },
            new() { Column = "RecentPassportSizePhotograph", Label = "g. Recent passport size photograph`s of donor and recipient", AllowNa = true },
            new() { Column = "HLABetweenHusbandWifeAndChild", Label = "h. HLA between husband, wife and child", AllowNa = true },
            new() { Column = "VocationAndIncomeProof", Label = "11. Vocation and income proof for 3 years (i.e.ITR copy /Salary Slips/Pension papers/Bank statement) of the previous three years of recipients and donors", AllowNa = true },
            new() { Column = "ConsentAffidavitWithPhotograph", Label = "12. Consent affidavit with photograph along with ID proof of next of kin of donor / spouse/guardian", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaper", Label = "13. Donor affidavit on stamp paper along with attested photo pasted on the affidavit signed Notary Public (if unmarried, please mention it in the affidavit)", AllowNa = true },
            new() { Column = "RecipientAffidavitMentioningReasonOfApperance", Label = "14. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public (if unmarried, please mention it in the affidavit)", AllowNa = true },
            new() { Column = "PsychiatryClearanceOfDonor", Label = "15. Psychiatry clearance of donor by the Indraprastha Apollo Hospital Psychiatrist", AllowNa = true },
            new() { Column = "DulyCompletedForm3", Label = "16. Duly completed Form-3 by the prospective donor to be attested by Notary Public", AllowNa = true },
            new() { Column = "DulyCompletedForm4", Label = "17. Duly completed form 4 signed by both the processing physician and surgeon", AllowNa = true },
            new() { Column = "DulyCompletedForm5", Label = "18. Duly completed Form 5 (HLA/DNA), wherever applicable, signed (with seal) by the Consultant / Incharge Laboratory", AllowNa = true },
            new() { Column = "DulyCompletedForm11", Label = "19. Duly completed Form 11 counter signed by the processing consultant", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonor", Label = "20. Family tree of recipient and donor i) Age ii) Blood group of immediate family members (IAH ) iii) Reasons for non suitability as donor iv) Duly signed by the informant", AllowNa = true },
            new() { Column = "RecipeintProforma", Label = "21. Recipient proforma (reason for not becoming a donor, alongwith supportive documents)", AllowNa = true },
            new() { Column = "DonorProforma", Label = "22. Donor proforma", AllowNa = true },
            new() { Column = "RecentPassportSizePhotographDonorAndRecipient", Label = "23. Recent passport size photographs of donor and recipient (6 each)", AllowNa = true },
        }
    };

    public static readonly ChecklistForm RelatedGeneticallyForeign = new()
    {
        Name = "tabRelatedGeneticallyForeign",
        Title = "Check List for Foreign Nationals - Related Genetically",
        SaveProcedure = "spSaveCheckListForForeignNationalsRelatedGenetically",
        DocumentsColumn = "DocumentaryProofOfRelationshipDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryProffOfDonorAndRecipient", Label = "4. Documentary proof of donor and recipient i.e Valid Passport and medical Visa", AllowNa = true },
            new() { Column = "DocumentaryProofOfRelationship", Label = "5. Documentary proof of relationship i.e birth certificate /School Certificate/Death Certificate/Family registration cards/national Identity Cards/Family photographs depicting the proposed donor and recipient along with another near relative of donor", AllowNa = true },
            new() { Column = "ConsentAffidavitOfNextOfMotherFatherBrotherSister", Label = "6. Consent affidavit of next of mother/father/brother/sister/son/daughter/husband/guardian of donor along with attested photograph Note: If donor is married, additional consent of spouse required. If donor is female and below 30 years, either parent to be present at the time of interview before the Committee", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaper", Label = "7. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public", AllowNa = true },
            new() { Column = "RecipientAffidavit", Label = "8. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public", AllowNa = true },
            new() { Column = "PsychiatryClearanceOfDonor", Label = "9. Psychiatry clearance of donor by the Indraprastha Apollo Hospital Psychiatrist", AllowNa = true },
            new() { Column = "ProofOfIncodeOfRecipientAndDonor", Label = "10. Proof of income of recipient and donor for 3 years (copy of ITR, salary slip/bank details, source of funding)", AllowNa = true },
            new() { Column = "DulyCompletedForm1", Label = "11. Duly completed Form-1 by the donor and attested by Notary Public", AllowNa = true },
            new() { Column = "Form4CertificationOfMedicalFitness", Label = "12. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form5CertificationOfGeneticRelationship", Label = "13. Form-5 for certification of genetic relationship of living donor with recipient (HLA/DNA) applicable, signed by the Consultant/Incharge of HLA/DNA laboratory", AllowNa = true },
            new() { Column = "Form11ApplicationForApprovalOfTranplantation", Label = "14. Form-11- Application for approval of transplantation from living donor (to be completed by the proposed recipient and the proposed living donor", AllowNa = true },
            new() { Column = "BriefHistoryOfPatientWithIndication", Label = "15. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "CertificateOfRelationshipBetweenDonorAndRecipient", Label = "16. Certificate of relationship between donor and recipient issued by the Embassy/High Commission concerned on prescribed Form No.21", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonor", Label = "17. Family tree of recipient and donor consists of Age Blood group of immediate family members done at Indraprastha Apollo Hospital, if possible Duly signed by the informant", AllowNa = true },
            new() { Column = "RecentPassportSizePhotographOfDonorAndRecipient", Label = "18. Recent passport size photographs of donor and recipient (6 each)", AllowNa = true },
            new() { Column = "BlooldGroupReportOfRecipientAndDonor", Label = "19. Blood Group reports of recipient and donor from the hospital", AllowNa = true },
        }
    };

    public static readonly ChecklistForm SpousalDonorForeign = new()
    {
        Name = "tabSpousalDonorForeign",
        Title = "Check List for Foreign Nationals - Spousal Donor",
        SaveProcedure = "spSaveCheckListForForeignNationalsSpousalDonor",
        DocumentsColumn = "DocumentaryProofOfRelationshipDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryProofOfDonorAndRecipient", Label = "4. Documentary proof of donor and recipient i.e Valid Passport and medical Visa", AllowNa = true },
            new() { Column = "DocumentaryProofOfRelationship", Label = "5. Documentary proof of relationship i.e marriage certificate/ birth certificate /School Certificate/Death Certificate/Family registration cards/national Identity cards/Family photograph depicting the proposed donor and recipient along with another near relative of donor", AllowNa = true },
            new() { Column = "MarriageCertificateFromRegistrar", Label = "6. The following documents are necessary for spouasal donor a) Marriage certificate from registrar of marriage/affidavit of “near relative” confirming the status of marriage", AllowNa = true },
            new() { Column = "MarriageAlbum", Label = "b) Marriage Album", AllowNa = true },
            new() { Column = "InformationOnTheNumbberAndAgeOfChildren", Label = "c) Information on the number and age of children", AllowNa = true },
            new() { Column = "FamilyPhotographsImmidiateMember", Label = "d) Family photographs depicting the entire immediate family members to be submitted in the photo form", AllowNa = true },
            new() { Column = "BirthCertificateOfChildren", Label = "e) Birth certificate of children containing the particulars of the parents", AllowNa = true },
            new() { Column = "OtherCredibleEvidence", Label = "f) Other credible evidence", AllowNa = true },
            new() { Column = "HLABetweenRecipientDonorAndChild", Label = "7. HLA between recipient, donor and their child", AllowNa = true },
            new() { Column = "ConsetAffidavitOfMotherFatherBrotherSister", Label = "8. Consent affidavit of next of mother/father/brother/sister/son/daughter/husband/guardian of donor along with attested photograph", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaper", Label = "9. Donor affidavit on stamp paper along with attested photo pasted on the affidavit signed by Notary Public", AllowNa = true },
            new() { Column = "RecipientAffidavitMentioningTheReason", Label = "10. Recipient affidavit mentioning the reason of appearance in the authorization committee signed by Notary Public", AllowNa = true },
            new() { Column = "PsychiatryClearanceOfDonor", Label = "11. Psychiatry clearance of donor by the Indraprastha Apollo Hospital Psychiatrist", AllowNa = true },
            new() { Column = "ProofOfIncomeOfRecipientAndDonor", Label = "12. Proof of income of recipient and donor for 3 years (copy of ITR, salary slip/bank details, source of funding)", AllowNa = true },
            new() { Column = "DulyCompletedForm2", Label = "13. Duly completed Form-2 by the spousal donor and attested by Notary Public", AllowNa = true },
            new() { Column = "Form4ForCertificationOfMedicalFitness", Label = "14. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form6ForSpousalLivingDonor", Label = "15. Form-6 for spousal living donor", AllowNa = true },
            new() { Column = "Form11ApplicationForApprovalOfTransplantation", Label = "16. Form-11- Application for approval of transplantation from living donor (to be completed by the proposed recipient and the proposed living donor)", AllowNa = true },
            new() { Column = "BriefhistoryOfPatientWithIndicationForTransplant", Label = "17. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "CertificateOfRelationshipBetweenDonorAndRecipient", Label = "18. Certificate of relationship between donor and recipient issued by the Embassy/High Commission concerned on prescribed Form No.21", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonor", Label = "19. Family tree of recipient and donor i) Age ii) Blood group of immediate family members from Indraprastha Apollo Hospital, if possible iii) Duly signed by the informant", AllowNa = true },
            new() { Column = "RecentPassportSizePhotographsOfDonorAndRecipient", Label = "20. Recent passport size photographs of donor and recipient (6 each)", AllowNa = true },
            new() { Column = "BloodGroupReportOfRecipientAndDonor", Label = "21. Blood Group reports of recipient and donor from the hospital", AllowNa = true },
        }
    };

    public static readonly ChecklistForm UnrelatedForeign = new()
    {
        Name = "tabUnrelatedForeign",
        Title = "Check List for Foreign Nationals - Unrelated",
        SaveProcedure = "spSaveCheckListForForeignNationalsUnrelated",
        DocumentsColumn = "DocumentaryProofOfRelationshipDocuments",
        Items = new()
        {
            new() { Column = "AllPagesNumbered", Label = "1. All pages in the file are numbered", AllowNa = true },
            new() { Column = "RecipientNameAndId", Label = "2. File indicates a. Name & ID of Recipient", AllowNa = false },
            new() { Column = "DonorNameAndId", Label = "b. Name & ID of Donor", AllowNa = false },
            new() { Column = "ConsultantNameAndId", Label = "c. Name & ID of Consultant", AllowNa = false },
            new() { Column = "ForwardingLetter", Label = "3. Forwarding letter by the processing consultant", AllowNa = true },
            new() { Column = "DocumentaryProofOfDonorAndRecipient", Label = "4. Documentary proof of donor and recipient i.e Valid Passport and medical Visa", AllowNa = true },
            new() { Column = "DocumentaryProofOfRelationship", Label = "5. Documentary proof of relationship i.e birth certificate/marriage certificate/ death certificate/ family registration cards/national identity cards /Family photograph depicting the proposed donor and proposed recipient along with another near relative of donor", AllowNa = true },
            new() { Column = "AnExplationationOfTheLinkBetweenDonorAndRecipient", Label = "a. an explanation of the link between the donor and the recipient and the Circumstances which led to the offer being made", AllowNa = true },
            new() { Column = "DocumentForReasonWhyDonorWishedToDonate", Label = "b. reasons why the donor wished to donate", AllowNa = true },
            new() { Column = "DocumentaryEvidenceOfTheLinkLivedTogether", Label = "c. documentary evidence of the link, e.g. proof that they have lived together etc", AllowNa = true },
            new() { Column = "OldPhotographShowingTheDonorAndRecipientTogether", Label = "d. Old photographs showing the donor and recipient together", AllowNa = true },
            new() { Column = "ConsentAffidavitOfSpuseParentSiblingGuadian", Label = "7. Consent affidavit of spouse /siblings/parents/guardian/next of kin of donor with photograph (if married consent of spouse required)", AllowNa = true },
            new() { Column = "VocationOfIncomeProofRecipientAndDonor", Label = "8. Vocation and income proof for the previous three years of recipient and donor (copy of ITR, salary slip/bank details, source of funding)", AllowNa = true },
            new() { Column = "DonorAffidavitOnStampPaper", Label = "9. Donor affidavit on stamp paper along with attested photo pasted", AllowNa = true },
            new() { Column = "RecipientAffidavitMentioningTheReasonOfAppearance", Label = "10. Recipient affidavit mentioning the reason of appearance in the authorization committee", AllowNa = true },
            new() { Column = "PsyChiatryClearanceByTheIndrapastha", Label = "11. Psychiatry clearance of donor by the Indraprastha Apollo Hospital Psychiatrist", AllowNa = true },
            new() { Column = "DulyCompletedForm3", Label = "12. Duly completed Form-3 to be completed by the donor other than near relative", AllowNa = true },
            new() { Column = "Form4ForCertificationOfMedicalFitness", Label = "13. Form-4 for certification of medical fitness of living donor", AllowNa = true },
            new() { Column = "Form11ForApprovalOfTransplantation", Label = "14. Form-11- Application for approval of transplantation from living donor (to be completed by the proposed recipient and the proposed living donor", AllowNa = true },
            new() { Column = "BriefHistoryOfPatientWithIndicationForTransplant", Label = "15. Brief history of patient with indication for transplant by the processing consultant", AllowNa = true },
            new() { Column = "CertificateOfRelationshipBetweenDonorAndRecipient", Label = "16. Certificate of relationship between donor and recipient issued by the Embassy/High Commission concerned on prescribed Form No.21", AllowNa = true },
            new() { Column = "FamilyTreeOfRecipientAndDonor", Label = "17. Family tree of recipient and donor i) Age ii) Blood group of immediate family members from Indraprastha Apollo Hospital, if possible iii) Duly signed by the informant", AllowNa = true },
            new() { Column = "RecentSizePhotographOfDonorAndRecipient", Label = "18. Recent passport size photographs of donor and recipient (6 each)", AllowNa = true },
            new() { Column = "BloodGroupOfRecipientAndDonor", Label = "19. Blood Group Reports of Recipient & Donor from Indraprastha Apollo Hospital", AllowNa = true },
            new() { Column = "RecipientProforma", Label = "20. Recipient proforma (reason for not becoming a donor, along with Supportive documents).", AllowNa = true },
            new() { Column = "DonorProforma", Label = "21. Donor proforma", AllowNa = true },
        }
    };

    public static readonly ChecklistForm[] All =
    {
        RelatedGeneticallyIndian,
        SpousalDonorIndian,
        UnrelatedIndian,
        SwapDonationIndian,
        RelatedGeneticallyForeign,
        SpousalDonorForeign,
        UnrelatedForeign,
    };

    public static ChecklistForm Find(string name)
        => All.FirstOrDefault(form => string.Equals(form.Name, name, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}
