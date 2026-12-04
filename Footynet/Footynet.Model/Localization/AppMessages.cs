namespace Footynet.Localization;

// Catalogue of every user-facing text the backend produces. Code only ever references these keys;
// the actual wording lives in Resources/SharedResource.resx (English) and SharedResource.hr.resx (Croatian).
// The key is also returned to the frontend as the error "code", so it can react to specific errors
// without comparing message text. Keys are stable: rename the text in the .resx files, not the key.
public static class AppMessages
{
    public static class General
    {
        public const string Unexpected = "General.Unexpected";
        public const string ValidationFailed = "General.ValidationFailed";
        public const string NotAuthorized = "General.NotAuthorized";
        public const string UnknownUser = "General.UnknownUser";
        public const string LocationNotConfigured = "General.LocationNotConfigured";
        public const string TooManyRequests = "General.TooManyRequests";
    }

    public static class Auth
    {
        public const string EmailTaken = "Auth.EmailTaken";
        public const string AdminRegistrationNotAllowed = "Auth.AdminRegistrationNotAllowed";
        public const string InvalidRole = "Auth.InvalidRole";
        // Same message for an unknown email and a wrong password, so login can't be used to find accounts
        public const string InvalidCredentials = "Auth.InvalidCredentials";
        public const string AccountDeactivated = "Auth.AccountDeactivated";
        public const string EmailNotConfirmed = "Auth.EmailNotConfirmed";
        public const string InvalidConfirmationLink = "Auth.InvalidConfirmationLink";
        public const string InvalidResetLink = "Auth.InvalidResetLink";
        public const string SessionExpired = "Auth.SessionExpired";
    }

    public static class Club
    {
        public const string NotFound = "Club.NotFound";
        public const string ProfileNotFound = "Club.ProfileNotFound";
        public const string AlreadyApproved = "Club.AlreadyApproved";
        public const string NotPending = "Club.NotPending";
        public const string PendingApproval = "Club.PendingApproval";
    }

    public static class Player
    {
        public const string NotFound = "Player.NotFound";
        public const string ProfileNotFound = "Player.ProfileNotFound";
    }

    public static class JobAd
    {
        public const string NotFound = "JobAd.NotFound";
        public const string NotFoundOrUnauthorized = "JobAd.NotFoundOrUnauthorized";
        public const string NotOpen = "JobAd.NotOpen";
    }

    public static class Application
    {
        public const string NotFound = "Application.NotFound";
        public const string AlreadyApplied = "Application.AlreadyApplied";
    }

    public static class User
    {
        public const string NotFound = "User.NotFound";
        public const string AlreadyActive = "User.AlreadyActive";
        public const string AlreadyDeactivated = "User.AlreadyDeactivated";
        public const string CannotDeactivateSelf = "User.CannotDeactivateSelf";
    }

    public static class Messaging
    {
        public const string NotConnected = "Messaging.NotConnected";
        // Automatic message to the player when a club accepts the application; {0} = job ad title
        public const string ApplicationAccepted = "Messaging.ApplicationAccepted";
    }

    public static class ClubDocument
    {
        public const string Required = "ClubDocument.Required";
        public const string TooMany = "ClubDocument.TooMany";
        public const string Empty = "ClubDocument.Empty";
        public const string TooLarge = "ClubDocument.TooLarge";
        public const string InvalidType = "ClubDocument.InvalidType";
        public const string NotFound = "ClubDocument.NotFound";
    }

    public static class Photo
    {
        public const string Missing = "Photo.Missing";
        public const string TooLarge = "Photo.TooLarge";
        public const string InvalidType = "Photo.InvalidType";
    }

    public static class Report
    {
        public const string NotFound = "Report.NotFound";
        public const string Self = "Report.Self";
        public const string AlreadyReported = "Report.AlreadyReported";
        // Reason labels for emails: "Report.Reason." + the ReportReason name
        public static string Reason(Footynet.Models.ReportReason reason) => $"Report.Reason.{reason}";
    }

    public static class Validation
    {
        public const string EmailRequired = "Validation.EmailRequired";
        public const string InvalidHnsProfileUrl = "Validation.InvalidHnsProfileUrl";
        public const string InvalidNationality = "Validation.InvalidNationality";
        public const string InvalidEmail = "Validation.InvalidEmail";
        public const string PasswordRequired = "Validation.PasswordRequired";
        public const string PasswordTooShort = "Validation.PasswordTooShort";
        public const string PasswordNeedsUppercase = "Validation.PasswordNeedsUppercase";
        public const string PasswordNeedsDigit = "Validation.PasswordNeedsDigit";
        public const string PasswordsDoNotMatch = "Validation.PasswordsDoNotMatch";
        public const string TermsNotAccepted = "Validation.TermsNotAccepted";
        public const string ReportUserRequired = "Validation.ReportUserRequired";
        public const string ReportReasonInvalid = "Validation.ReportReasonInvalid";
        public const string ReportDetailsRequired = "Validation.ReportDetailsRequired";
        public const string ReportDetailsTooLong = "Validation.ReportDetailsTooLong";
        public const string InvalidRole = "Validation.InvalidRole";
        public const string FirstNameRequired = "Validation.FirstNameRequired";
        public const string FirstNameTooLong = "Validation.FirstNameTooLong";
        public const string LastNameRequired = "Validation.LastNameRequired";
        public const string LastNameTooLong = "Validation.LastNameTooLong";
        public const string DateOfBirthRequired = "Validation.DateOfBirthRequired";
        public const string AgeOutOfRange = "Validation.AgeOutOfRange";
        public const string CityRequired = "Validation.CityRequired";
        public const string CityTooLong = "Validation.CityTooLong";
        public const string ClubNameRequired = "Validation.ClubNameRequired";
        public const string ClubNameTooLong = "Validation.ClubNameTooLong";
        public const string LeagueRequired = "Validation.LeagueRequired";
        public const string InvalidPhone = "Validation.InvalidPhone";
        public const string TitleRequired = "Validation.TitleRequired";
        public const string TitleTooLong = "Validation.TitleTooLong";
        public const string DescriptionRequired = "Validation.DescriptionRequired";
        public const string DescriptionTooLong = "Validation.DescriptionTooLong";
        public const string CoverLetterTooLong = "Validation.CoverLetterTooLong";
        public const string InvalidPosition = "Validation.InvalidPosition";
        public const string TooManyPositions = "Validation.TooManyPositions";
        public const string DuplicatePositions = "Validation.DuplicatePositions";
        public const string InvalidFootType = "Validation.InvalidFootType";
        public const string InvalidAvailability = "Validation.InvalidAvailability";
        public const string TooManyClubs = "Validation.TooManyClubs";
        public const string YearOutOfRange = "Validation.YearOutOfRange";
        public const string EndYearBeforeStart = "Validation.EndYearBeforeStart";
        public const string JobAdRequired = "Validation.JobAdRequired";
        public const string ReceiverRequired = "Validation.ReceiverRequired";
        public const string MessageRequired = "Validation.MessageRequired";
        public const string MessageTooLong = "Validation.MessageTooLong";
    }

    public static class Email
    {
        // {0} = recipient's first name / club name
        public const string Greeting = "Email.Greeting";
        public const string VerificationSubject = "Email.Verification.Subject";
        public const string VerificationIntro = "Email.Verification.Intro";
        public const string VerificationButton = "Email.Verification.Button";
        public const string VerificationFooter = "Email.Verification.Footer";
        public const string PasswordResetSubject = "Email.PasswordReset.Subject";
        public const string PasswordResetIntro = "Email.PasswordReset.Intro";
        public const string PasswordResetButton = "Email.PasswordReset.Button";
        public const string PasswordResetFooter = "Email.PasswordReset.Footer";
        // {0} = sender name
        public const string NewMessageSubject = "Email.NewMessage.Subject";
        public const string NewMessageIntro = "Email.NewMessage.Intro";
        public const string NewMessageButton = "Email.NewMessage.Button";
        public const string NewMessageFooter = "Email.NewMessage.Footer";
        // {0} = number of unread messages
        public const string UnreadSubject = "Email.Unread.Subject";
        public const string UnreadIntro = "Email.Unread.Intro";
        public const string UnreadButton = "Email.Unread.Button";
        // {0} = club name, {1} = club email
        public const string AdminNewClubSubject = "Email.AdminNewClub.Subject";
        public const string AdminNewClubIntro = "Email.AdminNewClub.Intro";
        public const string AdminNewClubButton = "Email.AdminNewClub.Button";
        public const string AdminNewClubFooter = "Email.AdminNewClub.Footer";
        // {0} = club name
        public const string ClubApprovedSubject = "Email.ClubApproved.Subject";
        public const string ClubApprovedIntro = "Email.ClubApproved.Intro";
        public const string ClubApprovedButton = "Email.ClubApproved.Button";
        public const string ClubRejectedSubject = "Email.ClubRejected.Subject";
        public const string ClubRejectedIntro = "Email.ClubRejected.Intro";
        public const string ClubDecisionFooter = "Email.ClubDecision.Footer";
        // {0} = reported user's name
        public const string ReportSubject = "Email.Report.Subject";
        public const string ReportIntro = "Email.Report.Intro";
        public const string ReportReported = "Email.Report.Reported";
        public const string ReportReason = "Email.Report.Reason";
        public const string ReportReporter = "Email.Report.Reporter";
        public const string ReportDetails = "Email.Report.Details";
        public const string ReportButton = "Email.Report.Button";
    }
}
