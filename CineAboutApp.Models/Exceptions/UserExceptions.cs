namespace CineAboutApp.Model
{
    public class UserException : Exception
    {
        public UserException(string message) : base(message) { }
        public UserException(string message, Exception inner) : base(message, inner) { }
    }

    public class FieldValidationException : UserException
    {
        public FieldValidationException(string field, string message) : base(message)
        {
            Errors = new Dictionary<string, string[]> { [field] = new[] { message } };
        }

        public FieldValidationException(IReadOnlyDictionary<string, string[]> errors)
            : base(string.Join(" ", errors.Values.SelectMany(messages => messages)))
        {
            Errors = errors;
        }

        public IReadOnlyDictionary<string, string[]> Errors { get; }
    }

    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message) { }
        public NotFoundException(string entityName, int id) : base($"{entityName} with ID {id} was not found.") { }
    }

    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }
}