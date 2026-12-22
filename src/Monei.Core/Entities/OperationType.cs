namespace Monei.Core.Entities;

// Values match RegistryEntry.OperationType in the database.
public enum OperationType
{
    Outcome = -1,
    Transfer = 0,
    Income = 1
}
