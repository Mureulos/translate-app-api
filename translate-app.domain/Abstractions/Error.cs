namespace translate_app.Domain.Abstractions
{
    public enum ErrorType
    {
        Failure = 0,
        Validation = 1,
        NotFound = 2,
        Conflict = 3,
        Unauthorized = 4,
        Forbidden = 5,
        TooManyRequests = 6
    }

    public record Error(string Code, string Message, ErrorType Type = ErrorType.Failure)
    {
        public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);
        public static readonly Error NullValue = new("Error.NullValue", "A null value was provided.", ErrorType.Failure);
        public static readonly Error InvalidCredentials = new("Auth.InvalidCredentials", "Invalid credentials.", ErrorType.Unauthorized);
        public static readonly Error InvalidMfaCode = new("Auth.InvalidMfaCode", "Invalid verification code.", ErrorType.Unauthorized);
        public static readonly Error AccountLocked = new("Auth.Locked", "Too many failed attempts. Try again later.", ErrorType.TooManyRequests);
    }
}
