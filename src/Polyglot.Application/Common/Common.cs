namespace Polyglot.Application.Common;

public class AppException : Exception
{
    public AppException(string message) : base(message) { }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message) { }
}

public class ValidationFailedException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationFailedException(string message) : base(message)
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationFailedException(string field, string message) : base(message)
    {
        Errors = new Dictionary<string, string[]> { [field] = new[] { message } };
    }
}

/// <summary>Операцията е блокирана, за да се предпази учебното съдържание от случайна загуба.</summary>
public class ConflictException : AppException
{
    public object? Details { get; }
    public ConflictException(string message, object? details = null) : base(message) { Details = details; }
}

public interface IClock
{
    DateTime UtcNow { get; }
    /// <summary>Край на текущия локален ден (в UTC) – всичко с NextReview преди това е „за днес“.</summary>
    DateTime EndOfTodayUtc { get; }
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class ImportErrorDto
{
    public int Line { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ImportResultDto
{
    public bool DryRun { get; set; }
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int ImportedRows { get; set; }
    public List<ImportErrorDto> Errors { get; set; } = new();
    /// <summary>Първите няколко валидни реда за визуален преглед преди записване.</summary>
    public List<Dictionary<string, string>> Preview { get; set; } = new();
}
