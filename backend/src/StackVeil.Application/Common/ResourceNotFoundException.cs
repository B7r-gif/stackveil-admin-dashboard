namespace StackVeil.Application.Common;

public sealed class ResourceNotFoundException(string resourceName, Guid id)
    : Exception($"{resourceName} '{id}' was not found.")
{
}
